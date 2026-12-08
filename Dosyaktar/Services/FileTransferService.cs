using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dosyaktar.Localization;

namespace Dosyaktar.Services
{
    // ─── Transfer İlerleme DTO ────────────────────────────────────────────────
    public sealed record TransferProgress(
        long     BytesSent,
        long     TotalBytes,
        double   SpeedMBps,
        TimeSpan RemainingTime,
        string   FileName,
        int      CurrentFileIndex = 1,
        int      TotalFiles       = 1
    )
    {
        public double Percentage => TotalBytes > 0 ? BytesSent / (double)TotalBytes * 100 : 0;
    }

    // ─── Transfer Sonuç DTO ───────────────────────────────────────────────────
    public sealed record TransferResult(bool Success, string Message)
    {
        /// <summary>Alıcı tarafta diske yazılan dosyaların tam yolları.</summary>
        public List<string> SavedPaths { get; init; } = new();

        /// <summary>
        /// Sonucun nedeni. Arayüz "iptal mi, bağlantı mı" sorusunu çevrilmiş
        /// metni tarayarak değil, bu alandan okur.
        /// </summary>
        public TransferOutcome Outcome { get; init; }

        public static TransferResult FromException(Exception ex) =>
            new(false, ex.Message)
            {
                Outcome = ex is SocketException or TimeoutException
                          || ex.InnerException is SocketException
                    ? TransferOutcome.Connection
                    : TransferOutcome.None
            };
    }

    /// <summary>Başarısız bir aktarımın nedeni.</summary>
    public enum TransferOutcome { None, Cancelled, Connection }

    // ─── Protokol Modları ─────────────────────────────────────────────────────
    //  3/4: toplam boyut başlıkta taşınır — alıcı oyunun tamamını yüzde olarak
    //  gösterir (parça değil). Eski 0/1 modları yalnızca geriye dönük okunur.
    internal enum TransferMode
    {
        Files          = 0,
        Folder         = 1,
        Flash          = 2,
        FilesWithTotal = 3,
        FolderWithTotal = 4
    }

    /// <summary>
    /// TCP tabanlı çoklu dosya / klasör transferi.
    /// Protokol:
    ///   [int: mod (0=dosyalar, 1=klasör)]
    ///   [int: dosya_sayısı]
    ///   foreach dosya:
    ///     [int: göreceliYolUzunluğu][bytes: göreceliYol (UTF-8)]
    ///     [long: boyut]
    ///     [bytes: veri]
    /// </summary>
    public class FileTransferService
    {
        // ── Sabitler ──────────────────────────────────────────────────────────
        public const int DefaultPort = 5001;
        public const int BufferSize  = 65536;   // 64 KB
        private const int SpeedWindow = 10;

        // ── Olaylar ───────────────────────────────────────────────────────────
        public event EventHandler<TransferProgress>? ProgressChanged;
        public event EventHandler<string>?           StatusChanged;
        public event EventHandler<string>?           Error;
        public event EventHandler<FlashProgressEventArgs>? FlashProgressChanged;

        private void OnProgress(TransferProgress p) => ProgressChanged?.Invoke(this, p);
        private void OnStatus(string msg)            => StatusChanged?.Invoke(this, msg);
        private void OnError(string msg)             => Error?.Invoke(this, msg);

        // ── İptal ─────────────────────────────────────────────────────────────
        private CancellationTokenSource? _cts;
        public void Cancel() => _cts?.Cancel();

        // ══════════════════════════════════════════════════════════════════════
        //  GÖNDERME — Dosyalar
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>Tek dosya gönderim sarmalayıcısı (geriye dönük uyumluluk).</summary>
        public Task<TransferResult> SendFileAsync(string filePath, string receiverIP,
                                                  int port = DefaultPort)
            => SendFilesAsync(new[] { filePath }, receiverIP, port);

        /// <summary>Birden fazla dosyayı tek bağlantıda gönderir.</summary>
        public async Task<TransferResult> SendFilesAsync(
            IReadOnlyList<string> filePaths,
            string receiverIP,
            int port = DefaultPort)
        {
            if (filePaths.Count == 0)
                return new TransferResult(false, Loc.S("Gönderilecek dosya seçilmedi."));

            // Tüm dosyaları ve boyutlarını topla
            var entries = new List<(string path, string relName, long size)>();
            foreach (var p in filePaths)
            {
                if (!File.Exists(p)) continue;
                var fi = new FileInfo(p);
                entries.Add((p, fi.Name, fi.Length));
            }
            if (entries.Count == 0)
                return new TransferResult(false, Loc.S("Seçilen dosyalar bulunamadı."));

            long totalBytes = 0;
            foreach (var e in entries) totalBytes += e.size;

            return await SendEntriesAsync(entries, TransferMode.Files, receiverIP, port, totalBytes);
        }

        // ══════════════════════════════════════════════════════════════════════
        //  GÖNDERME — Klasör
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Tüm klasörü içindeki dosyalarla birlikte gönderir.
        /// Alıcı tarafta göreceli yol korunur.
        /// </summary>
        public async Task<TransferResult> SendFolderAsync(
            string folderPath,
            string receiverIP,
            int port = DefaultPort)
        {
            if (!Directory.Exists(folderPath))
                return new TransferResult(false, Loc.S("Klasör bulunamadı."));

            OnStatus(Loc.F("Klasör taranıyor: {0}...", Path.GetFileName(folderPath)));

            // Klasörün kendisini kök olarak baz alarak içeriğin dağılmasını engelle (Steam common/OyunAdı vb.)
            string baseDir = Path.GetDirectoryName(folderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)) ?? folderPath;

            var entries = await Task.Run(() => EnumerateFolder(folderPath, baseDir));

            if (entries.Count == 0)
                return new TransferResult(false, Loc.S("Klasör boş."));

            long totalBytes = 0;
            foreach (var e in entries) totalBytes += e.size;

            OnStatus(Loc.F("{0} dosya bulundu ({1}), gönderiliyor...", entries.Count, FormatSize(totalBytes)));
            return await SendEntriesAsync(entries, TransferMode.Folder, receiverIP, port, totalBytes);
        }

        // ══════════════════════════════════════════════════════════════════════
        //  GÖNDERME — Paket (klasör + baştaki meta dosyaları)
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Bir klasörü, kendi içeriğinden önce gönderilen ek dosyalarla birlikte yollar.
        /// Oyun aktarımı, alıcı tarafın paketi tanıması için gereken manifesti
        /// klasörün dışında tutmak amacıyla bunu kullanır.
        /// </summary>
        public async Task<TransferResult> SendPackageAsync(
            string folderPath,
            IReadOnlyList<(string path, string relName, long size)> extraEntries,
            string receiverIP,
            int port = DefaultPort)
        {
            if (!Directory.Exists(folderPath))
                return new TransferResult(false, Loc.S("Klasör bulunamadı."));

            var entries = new List<(string path, string relName, long size)>(extraEntries);

            string baseDir = Path.GetDirectoryName(
                folderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                ?? folderPath;

            // Enumeration runs off the UI thread: an 80 GB game can hold hundreds of
            // thousands of files, and freezing the window made a send look "stuck".
            var folderEntries = await Task.Run(() => EnumerateFolder(folderPath, baseDir, skipReparse: true));
            entries.AddRange(folderEntries);

            if (entries.Count == 0)
                return new TransferResult(false, Loc.S("Klasör boş."));

            long totalBytes = 0;
            foreach (var e in entries) totalBytes += e.size;

            OnStatus(Loc.F("{0} dosya · {1} hazırlanıyor…", entries.Count, FormatSize(totalBytes)));
            return await SendEntriesAsync(entries, TransferMode.Folder, receiverIP, port, totalBytes);
        }

        /// <summary>
        /// Klasörü arka planda tarar; büyük oyunlarda arayüz donmasın diye
        /// belirli aralıklarla "kaç dosya tarandı" durumu yayınlar.
        /// </summary>
        private List<(string path, string relName, long size)> EnumerateFolder(
            string folderPath, string baseDir, bool skipReparse = false)
        {
            var entries = new List<(string path, string relName, long size)>();
            int scanned = 0;

            foreach (var file in Directory.EnumerateFiles(folderPath, "*", SearchOption.AllDirectories))
            {
                scanned++;

                if ((scanned & 2047) == 0)
                    OnStatus(Loc.F("{0:N0} dosya tarandı…", scanned));

                try
                {
                    var fi = new FileInfo(file);
                    if (skipReparse && (fi.Attributes & FileAttributes.ReparsePoint) != 0) continue;

                    string rel = Path.GetRelativePath(baseDir, file);
                    entries.Add((file, rel, fi.Length));
                }
                catch { /* erişilemeyen dosya → atla */ }
            }

            return entries;
        }

        // ── Ortak gönderim çekirdeği ──────────────────────────────────────────
        private async Task<TransferResult> SendEntriesAsync(
            List<(string path, string relName, long size)> entries,
            TransferMode mode,
            string receiverIP,
            int port,
            long totalBytes)
        {
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            var settings = SettingsService.Load();
            if (settings.UseFlashMode)
            {
                // Flash kendi bağlantılarını kurar; iptal düğmesi bu token'a bağlıdır.
                var flash = new FlashTransferService(token);
                flash.StatusChanged += (s, msg) => OnStatus(msg);
                flash.Error += (s, msg) => OnError(msg);
                flash.ProgressChanged += (s, p) => FlashProgressChanged?.Invoke(this, p);
                
                return await flash.SendFlashAsync(entries, receiverIP, port, settings.FlashConnections);
            }

            OnStatus(Loc.F("Bağlanılıyor: {0}:{1}…", receiverIP, port));
            TcpClient? client = null;
            try
            {
                client = new TcpClient { SendBufferSize = BufferSize * 4, NoDelay = true };
                await NetworkManager.ConnectTcpAsync(client, receiverIP, port, token);
                OnStatus(Loc.S("Bağlantı kuruldu, transfer başlıyor..."));

                await using var stream = client.GetStream();
                using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

                // ── Protokol başlığı ──
                //  Toplam boyut en baştan bildirilir: alıcı da gönderen de aynı
                //  yüzdeyi gösterir, dosya başına yüzde yanılsaması olmaz.
                writer.Write((int)(mode == TransferMode.Folder
                    ? TransferMode.FolderWithTotal
                    : TransferMode.FilesWithTotal));
                writer.Write(entries.Count);    // dosya sayısı
                writer.Write(totalBytes);       // toplam bayt
                writer.Flush();

                long globalSent = 0;
                var speedQueue = new Queue<(long bytes, DateTime time)>();
                DateTime lastUiUpdate = DateTime.MinValue;

                for (int i = 0; i < entries.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    var (path, relName, fileSize) = entries[i];

                    OnStatus(Loc.F("Gönderiliyor ({0}/{1}): {2}", i + 1, entries.Count, Path.GetFileName(relName)));

                    // Dosya başlığı
                    byte[] relBytes = Encoding.UTF8.GetBytes(relName);
                    writer.Write(relBytes.Length);
                    writer.Write(relBytes);
                    writer.Write(fileSize);
                    writer.Flush();

                    // Dosya verisi
                    await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read,
                                                        FileShare.Read, BufferSize, useAsync: true);
                    var buf = new byte[BufferSize];
                    int read;
                    while ((read = await fs.ReadAsync(buf, token)) > 0)
                    {
                        token.ThrowIfCancellationRequested();
                        await stream.WriteAsync(buf.AsMemory(0, read), token);
                        globalSent += read;

                        var now = DateTime.UtcNow;
                        speedQueue.Enqueue((globalSent, now));

                        // 5 saniyeden eski verileri kuyruktan çıkar (Hareketli Ortalama)
                        while (speedQueue.Count > 1 && (now - speedQueue.Peek().time).TotalSeconds > 5)
                        {
                            speedQueue.Dequeue();
                        }

                        // UI Throttling: Arayüzü sadece 500ms'de bir güncelle
                        if ((now - lastUiUpdate).TotalMilliseconds >= 500 || globalSent == totalBytes)
                        {
                            var oldest = speedQueue.Peek();
                            var delta = now - oldest.time;
                            long dBytes = globalSent - oldest.bytes;
                            
                            double speedMBps = delta.TotalSeconds > 0 ? (dBytes / delta.TotalSeconds) / 1048576.0 : 0;
                            long remaining   = totalBytes - globalSent;
                            double seconds = speedMBps > 0 ? remaining / (speedMBps * 1048576.0) : double.MaxValue;
                            
                            var remTime = seconds > TimeSpan.MaxValue.TotalSeconds 
                                ? TimeSpan.MaxValue 
                                : TimeSpan.FromSeconds(seconds);

                            OnProgress(new TransferProgress(globalSent, totalBytes, speedMBps,
                                                            remTime, Path.GetFileName(relName),
                                                            i + 1, entries.Count));
                            lastUiUpdate = now;
                        }
                    }
                }

                await stream.FlushAsync(token);
                
                OnStatus(Loc.S("Alıcının onay (ACK) göndermesi bekleniyor..."));
                var ackBuf = new byte[1];
                int ackRead = await NetworkManager.ReadWithTimeoutAsync(
                    stream, ackBuf, token, 120_000,
                    Loc.F("{0} aktarımı 120 sn içinde onaylamadı. Karşı cihaz yanıt vermiyor.", receiverIP));
                if (ackRead == 0) throw new IOException(Loc.S("Alıcı aktarımı tamamlamadan bağlantıyı kesti."));

                OnStatus(Loc.F("✓ Transfer tamamlandı: {0} dosya, {1}", entries.Count, FormatSize(totalBytes)));
                return new TransferResult(true, Loc.S("Transfer başarılı."));
            }
            catch (OperationCanceledException)
            {
                OnStatus(Loc.S("Transfer iptal edildi."));
                return new TransferResult(false, Loc.S("Kullanıcı tarafından iptal edildi."))
                { Outcome = TransferOutcome.Cancelled };
            }
            catch (TimeoutException ex)
            {
                OnError(ex.Message);
                return TransferResult.FromException(ex);
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
            {
                OnError(Loc.F("{0}:{1} bağlantıyı reddetti. Alıcıda Dosyaktar'ı açıp \"Almaya başla\"ya basın.", receiverIP, port));
                return new TransferResult(false,
                    Loc.F("Bağlantı reddedildi — {0} dinlemiyor. Alıcıda \"Almaya başla\"ya bas.", receiverIP))
                { Outcome = TransferOutcome.Connection };
            }
            catch (SocketException ex)
            {
                OnError(Loc.F("Ağ hatası ({0}): {1}", receiverIP, ex.Message));
                return new TransferResult(false, Loc.F("Ağ hatası: {0}", ex.Message))
                { Outcome = TransferOutcome.Connection };
            }
            catch (IOException ex)
            {
                OnError(Loc.F("Bağlantı kesildi: {0}", ex.Message));
                return new TransferResult(false, Loc.S("Bağlantı kesildi."))
                { Outcome = TransferOutcome.Connection };
            }
            finally { client?.Close(); }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ALMA
        // ══════════════════════════════════════════════════════════════════════

        public async Task<TransferResult> StartReceivingAsync(
            string saveDirectory,
            int    port     = DefaultPort,
            string listenIP = "0.0.0.0")
        {
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            Directory.CreateDirectory(saveDirectory);
            OnStatus(Loc.F("Dinleniyor: {0}:{1}...", listenIP, port));

            TcpListener? listener = null;
            TcpClient?   client   = null;
            try
            {
                listener = new TcpListener(IPAddress.Parse(listenIP), port);
                listener.Server.SetSocketOption(SocketOptionLevel.Socket,
                                                SocketOptionName.ReuseAddress, true);
                listener.Start();
                OnStatus(Loc.S("Bağlantı bekleniyor..."));

                client = await AcceptWithCancellationAsync(listener, token);
                string senderIP = ((IPEndPoint)client.Client.RemoteEndPoint!).Address.ToString();
                OnStatus(Loc.F("Bağlantı alındı: {0}", senderIP));

                client.ReceiveBufferSize = BufferSize * 4;
                client.NoDelay           = true;

                await using var stream = client.GetStream();
                using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
                using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

                var wireMode = (TransferMode)reader.ReadInt32();

                if (wireMode == TransferMode.Flash)
                {
                    var flash = new FlashTransferService(token);
                    flash.StatusChanged += (s, msg) => OnStatus(msg);
                    flash.Error += (s, msg) => OnError(msg);
                    flash.ProgressChanged += (s, p) => FlashProgressChanged?.Invoke(this, p);
                    return await flash.ReceiveFlashAsync(client, reader, writer, saveDirectory);
                }

                bool hasTotal = wireMode is TransferMode.FilesWithTotal or TransferMode.FolderWithTotal;
                var mode = wireMode is TransferMode.Folder or TransferMode.FolderWithTotal
                    ? TransferMode.Folder
                    : TransferMode.Files;

                int fileCount = reader.ReadInt32();

                // Yeni başlıkta toplam bayt hazır; eski gönderende dosya başlarından birikir.
                long totalBytes = hasTotal ? reader.ReadInt64() : 0;
                long totalRecv  = 0;
                var savedPaths  = new List<string>();
                var speedQueue = new Queue<(long bytes, DateTime time)>();
                DateTime lastUiUpdate = DateTime.MinValue;

                for (int i = 0; i < fileCount; i++)
                {
                    token.ThrowIfCancellationRequested();

                    // Dosya başlığı
                    int relLen        = reader.ReadInt32();
                    byte[] relBytes   = reader.ReadBytes(relLen);
                    string relPath    = Encoding.UTF8.GetString(relBytes);
                    long   fileSize   = reader.ReadInt64();
                    if (!hasTotal) totalBytes += fileSize;

                    // Hedef yol belirle
                    string savePath;
                    if (mode == TransferMode.Folder)
                        savePath = Path.Combine(saveDirectory, relPath);
                    else
                        savePath = Path.Combine(saveDirectory, Path.GetFileName(relPath));

                    // Çakışma önleme (sadece tek dosya modunda)
                    if (mode == TransferMode.Files && File.Exists(savePath))
                    {
                        string ext   = Path.GetExtension(relPath);
                        string base_ = Path.GetFileNameWithoutExtension(relPath);
                        savePath = Path.Combine(saveDirectory,
                                                $"{base_}_{DateTime.Now:yyyyMMdd_HHmmss}{ext}");
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);

                    OnStatus(Loc.F("Alınıyor ({0}/{1}): {2} ({3})", i + 1, fileCount, Path.GetFileName(savePath), FormatSize(fileSize)));

                    await using var fs = new FileStream(savePath, FileMode.Create, FileAccess.Write,
                                                        FileShare.None, BufferSize, useAsync: true);
                    var buf       = new byte[BufferSize];
                    long received = 0;

                    while (received < fileSize)
                    {
                        token.ThrowIfCancellationRequested();
                        int toRead  = (int)Math.Min(BufferSize, fileSize - received);
                        int rd      = await stream.ReadAsync(buf.AsMemory(0, toRead), token);
                        if (rd == 0) throw new IOException(Loc.S("Gönderici bağlantıyı kapattı."));

                        await fs.WriteAsync(buf.AsMemory(0, rd), token);
                        received   += rd;
                        totalRecv  += rd;

                        var now = DateTime.UtcNow;
                        speedQueue.Enqueue((totalRecv, now));

                        // 5 saniyeden eski verileri kuyruktan çıkar (Hareketli Ortalama)
                        while (speedQueue.Count > 1 && (now - speedQueue.Peek().time).TotalSeconds > 5)
                        {
                            speedQueue.Dequeue();
                        }

                        // UI Throttling: Arayüzü sadece 500ms'de bir güncelle
                        if ((now - lastUiUpdate).TotalMilliseconds >= 500 || received == fileSize)
                        {
                            var oldest = speedQueue.Peek();
                            var delta = now - oldest.time;
                            long dBytes = totalRecv - oldest.bytes;
                            
                            double speedMBps = delta.TotalSeconds > 0 ? (dBytes / delta.TotalSeconds) / 1048576.0 : 0;
                            long remaining   = hasTotal
                                ? Math.Max(0, totalBytes - totalRecv)
                                : fileSize - received;
                            double seconds = speedMBps > 0 ? remaining / (speedMBps * 1048576.0) : double.MaxValue;
                            
                            var remTime = seconds > TimeSpan.MaxValue.TotalSeconds 
                                ? TimeSpan.MaxValue 
                                : TimeSpan.FromSeconds(seconds);

                            OnProgress(new TransferProgress(totalRecv, totalBytes > 0 ? totalBytes : fileSize,
                                                            speedMBps, remTime, Path.GetFileName(savePath),
                                                            i + 1, fileCount));
                            lastUiUpdate = now;
                        }
                    }

                    savedPaths.Add(savePath);
                }

                OnStatus(Loc.S("Veriler alındı, onay (ACK) gönderiliyor..."));
                await stream.WriteAsync(new byte[] { 1 }, token);
                await stream.FlushAsync(token);

                OnStatus(Loc.F("✓ {0} dosya alındı → {1}", fileCount, saveDirectory));
                return new TransferResult(true, Loc.F("{0} dosya kaydedildi: {1}", fileCount, saveDirectory))
                {
                    SavedPaths = savedPaths
                };
            }
            catch (OperationCanceledException)
            {
                OnStatus(Loc.S("Dinleme iptal edildi."));
                return new TransferResult(false, Loc.S("İptal edildi."))
                { Outcome = TransferOutcome.Cancelled };
            }
            catch (IOException ex)
            {
                OnError(Loc.F("Bağlantı kesildi: {0}", ex.Message));
                return new TransferResult(false, Loc.S("Bağlantı kesildi."))
                { Outcome = TransferOutcome.Connection };
            }
            catch (Exception ex)
            {
                OnError(Loc.F("Hata: {0}", ex.Message));
                return TransferResult.FromException(ex);
            }
            finally
            {
                client?.Close();
                listener?.Stop();
            }
        }

        // ─── Yardımcılar ──────────────────────────────────────────────────────
        private static async Task<TcpClient> AcceptWithCancellationAsync(
            TcpListener listener, CancellationToken token)
        {
            var tcs = new TaskCompletionSource<TcpClient>(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var reg = token.Register(() => tcs.TrySetCanceled(token));
            var acceptTask = listener.AcceptTcpClientAsync();
            var winner = await Task.WhenAny(acceptTask, tcs.Task);
            if (winner == tcs.Task)
            {
                // AcceptTask'in daha sonra hata fırlatması durumunda programı çökertmesini engelle
                _ = acceptTask.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                throw new OperationCanceledException(token);
            }
            return await acceptTask;
        }

        public static string FormatSize(long bytes)
        {
            var c = Loc.Culture;
            if (bytes >= 1_073_741_824) return (bytes / 1_073_741_824.0).ToString("F2", c) + " GB";
            if (bytes >= 1_048_576)     return (bytes / 1_048_576.0).ToString("F2", c) + " MB";
            if (bytes >= 1024)          return (bytes / 1024.0).ToString("F2", c) + " KB";
            return bytes.ToString(c) + " B";
        }
    }
}
