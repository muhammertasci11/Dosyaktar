using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using Dosyaktar.Localization;

namespace Dosyaktar.Services
{
    public sealed record FlashFileDict(int Id, string RelativePath, long Size);
    public sealed record FlashChunk(int FileId, long Offset, int Length);

    public class FlashProgressEventArgs : EventArgs
    {
        public double OverallPercentage { get; }
        public long TotalBytesReceived { get; }
        public long TotalBytes { get; }
        public double SpeedMBps { get; }
        public TimeSpan RemainingTime { get; }
        public int ActiveConnections { get; }
        /// <summary>İlk dosyanın adı; kart başlığı bunu kullanır.</summary>
        public string FileName { get; }
        /// <summary>Tamamlanan dosya sayısı — "12/70" göstergesi.</summary>
        public int CompletedFiles { get; }
        public int FileCount { get; }
        // Bağlantı başına anlık durumlar: ThreadId -> Yüzde (0-100)
        public Dictionary<int, double> ThreadProgress { get; }

        public FlashProgressEventArgs(
            double percentage, long bytes, long totalBytes, double speed, TimeSpan rem,
            int conns, Dictionary<int, double> threadProgress,
            string fileName = "", int completedFiles = 0, int fileCount = 0)
        {
            OverallPercentage = percentage;
            TotalBytesReceived = bytes;
            TotalBytes = totalBytes;
            SpeedMBps = speed;
            RemainingTime = rem;
            ActiveConnections = conns;
            ThreadProgress = threadProgress;
            FileName = fileName;
            CompletedFiles = completedFiles;
            FileCount = fileCount;
        }
    }

    public class FlashTransferService
    {
        public event EventHandler<string>? StatusChanged;
        public event EventHandler<string>? Error;
        public event EventHandler<FlashProgressEventArgs>? ProgressChanged;

        // Gönderen ve alıcı aynı iptal kaynağını paylaşır: arayüzdeki
        // "İptal" düğmesi Flash modunda da çalışır.
        private readonly CancellationTokenSource _cts;

        public FlashTransferService(CancellationToken linked = default)
        {
            _cts = linked.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(linked)
                : new CancellationTokenSource();
        }

        public void Cancel() => _cts.Cancel();

        private void OnStatus(string msg) => StatusChanged?.Invoke(this, msg);
        private void OnError(string msg) => Error?.Invoke(this, msg);

        // Maksimum parça boyutu. 4 MB: 32 kanalda 128 MB kullanıcı belleği,
        // Wi-Fi'de kanallar arasında daha iyi örtüşme.
        private const int ChunkSize = 4 * 1024 * 1024;

        // Sessiz bekleme yerine sınırlı süre: 21 saniyelik TCP zaman aşımı
        // kullanıcıya "takıldı" gibi görünüyordu.
        private const int ConnectTimeoutMs = 8000;
        private const int AckTimeoutMs = 120_000;

        // ═════════════════════════════════════════════════════════════════════
        //  GÖNDERİCİ (SENDER)
        // ═════════════════════════════════════════════════════════════════════
        public async Task<TransferResult> SendFlashAsync(
            List<(string path, string relName, long size)> entries,
            string targetIP,
            int port,
            int maxConnections)
        {
            var token = _cts.Token;

            OnStatus(Loc.F("Flash Modu: Master bağlantı kuruluyor ({0}:{1})…", targetIP, port));
            TcpClient? masterClient = null;
            try
            {
                masterClient = new TcpClient { NoDelay = true };
                await NetworkManager.ConnectTcpAsync(masterClient, targetIP, port, token, ConnectTimeoutMs);

                using var stream = masterClient.GetStream();
                using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

                // 1. Master Protokol Başlığı
                writer.Write((int)TransferMode.Flash);

                var fileDict = new List<FlashFileDict>();
                long totalBytes = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    fileDict.Add(new FlashFileDict(i, entries[i].relName, entries[i].size));
                    totalBytes += entries[i].size;
                }

                string jsonDict = JsonSerializer.Serialize(fileDict);

                writer.Write(maxConnections);
                writer.Write(totalBytes);
                writer.Write(jsonDict);
                await stream.FlushAsync(token);

                // 2. Alıcıdan yeni port numarasını bekle (ephemeral port)
                OnStatus(Loc.S("Alıcıdan çoklu bağlantı portu bekleniyor…"));
                var portBuf = new byte[4];
                int portRead = await NetworkManager.ReadWithTimeoutAsync(
                    stream, portBuf, token, 10_000,
                    Loc.S("Alıcı veri portunu bildirmedi. Karşı bilgisayarda aynı Dosyaktar sürümü çalışmalı."));
                if (portRead != 4)
                    throw new IOException(Loc.S("Alıcı veri portunu eksik gönderdi."));

                int dataPort = BitConverter.ToInt32(portBuf, 0);
                if (dataPort == 0)
                    throw new IOException(Loc.S("Alıcı Flash modunu desteklemiyor veya port reddedildi."));

                // 3. Dosyaları Chunk'lara böl
                var chunkQueue = new ConcurrentQueue<FlashChunk>();
                for (int i = 0; i < entries.Count; i++)
                {
                    long size = entries[i].size;
                    long offset = 0;
                    while (offset < size)
                    {
                        int length = (int)Math.Min(ChunkSize, size - offset);
                        chunkQueue.Enqueue(new FlashChunk(i, offset, length));
                        offset += length;
                    }
                    if (size == 0) // Boş klasör / dosya durumu
                    {
                        chunkQueue.Enqueue(new FlashChunk(i, 0, 0));
                    }
                }

                int totalChunks = chunkQueue.Count;
                OnStatus(Loc.F("Flash: {0} parça {1} bağlantı üzerinden gönderilecek.", totalChunks, maxConnections));

                var tasks = new List<Task>();
                int activeConns = 0;
                long totalSent = 0;
                int failedWorkers = 0;
                string? firstWorkerError = null;

                // Dosya başına ilerleme: "5/70" göstergesi ve biten dosya sayısı.
                var fileBytes = new long[entries.Count];
                var fileDone  = new int[entries.Count];
                int completedFiles = 0;
                int lastFileId = 0;
                string firstName = entries.Count > 0 ? entries[0].relName : "";

                // Büyük dosyaların tanıtıcısı parçalar arasında açık kalır: oyun
                // aktarımında baytların neredeyse tamamı bu dosyalarda. Küçük
                // dosyalar parça başına açılır; 70 bin dosyalık oyunda 70 bin
                // tanıtıcı açık tutmak yerine yalnızca büyükler önbellekte.
                const long HandleCacheThreshold = 16L * 1024 * 1024;
                var readHandles = new System.Collections.Concurrent.ConcurrentDictionary<int, Microsoft.Win32.SafeHandles.SafeFileHandle>();

                // UI Reporter
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var lastTime = DateTime.UtcNow;
                        long lastSent = 0;
                        while (!token.IsCancellationRequested && Interlocked.Read(ref totalSent) < totalBytes)
                        {
                            await Task.Delay(500, token);
                            var now = DateTime.UtcNow;
                            var deltaSec = (now - lastTime).TotalSeconds;
                            long currentSent = Interlocked.Read(ref totalSent);
                            double mbps = deltaSec > 0 ? ((currentSent - lastSent) / deltaSec) / 1048576.0 : 0;

                            lastTime = now;
                            lastSent = currentSent;

                            double pct = totalBytes > 0 ? (currentSent * 100.0) / totalBytes : 100;
                            var remTime = mbps > 0 ? TimeSpan.FromSeconds((totalBytes - currentSent) / (mbps * 1048576.0)) : TimeSpan.Zero;

                            int nameId = Volatile.Read(ref lastFileId);
                            string currentName = nameId >= 0 && nameId < entries.Count
                                ? entries[nameId].relName
                                : firstName;

                            ProgressChanged?.Invoke(this, new FlashProgressEventArgs(
                                pct, currentSent, totalBytes, mbps, remTime, activeConns,
                                new Dictionary<int, double>(),
                                currentName, Volatile.Read(ref completedFiles), entries.Count));
                        }
                    }
                    catch (OperationCanceledException) { }
                });

                // Worker'ları başlat
                for (int t = 0; t < maxConnections; t++)
                {
                    tasks.Add(Task.Run(async () =>
                    {
                        using var worker = new TcpClient { NoDelay = true };
                        bool counted = false;
                        FlashChunk? current = null;
                        bool chunkSent = false;
                        try
                        {
                            await NetworkManager.ConnectTcpAsync(worker, targetIP, dataPort, token, ConnectTimeoutMs);
                            Interlocked.Increment(ref activeConns);
                            counted = true;

                            using var wStream = worker.GetStream();

                            // Worker kendini tanıtıyor (1 = hello)
                            await wStream.WriteAsync(new byte[] { 1 }, token);

                            byte[] buffer = new byte[ChunkSize];
                            byte[] header = new byte[17];

                            while (chunkQueue.TryDequeue(out var chunk))
                            {
                                token.ThrowIfCancellationRequested();
                                current  = chunk;
                                chunkSent = false;
                                Volatile.Write(ref lastFileId, chunk.FileId);

                                // 2 = Data chunk: 17 baytlık tek paket, tek syscall.
                                header[0] = 2;
                                BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(1),  chunk.FileId);
                                BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(5),  chunk.Offset);
                                BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(13), chunk.Length);

                                if (chunk.Length > 0)
                                {
                                    var entry = entries[chunk.FileId];
                                    bool cached = entry.size >= HandleCacheThreshold;

                                    Microsoft.Win32.SafeHandles.SafeFileHandle handle = cached
                                        ? readHandles.GetOrAdd(chunk.FileId, id => File.OpenHandle(
                                            entries[id].path, FileMode.Open, FileAccess.Read,
                                            FileShare.Read, FileOptions.Asynchronous | FileOptions.SequentialScan))
                                        : File.OpenHandle(entry.path, FileMode.Open, FileAccess.Read,
                                            FileShare.Read, FileOptions.Asynchronous | FileOptions.SequentialScan);

                                    try
                                    {
                                        var mem = buffer.AsMemory(0, chunk.Length);
                                        int read = await RandomAccess.ReadAsync(handle, mem, chunk.Offset, token);
                                        if (read != chunk.Length) throw new IOException(Loc.S("Dosya okunurken boyutta tutarsızlık."));
                                    }
                                    finally
                                    {
                                        if (!cached) handle.Dispose();
                                    }
                                }

                                await wStream.WriteAsync(header.AsMemory(0, 17), token);
                                if (chunk.Length > 0)
                                    await wStream.WriteAsync(buffer.AsMemory(0, chunk.Length), token);

                                Interlocked.Add(ref totalSent, chunk.Length);

                                long fileTotal = Interlocked.Add(ref fileBytes[chunk.FileId], chunk.Length);
                                if (fileTotal >= entries[chunk.FileId].size &&
                                    Interlocked.Exchange(ref fileDone[chunk.FileId], 1) == 0)
                                {
                                    Interlocked.Increment(ref completedFiles);
                                }

                                chunkSent = true;
                                current   = null;
                            }

                            // 3 = Bitti
                            await wStream.WriteAsync(new byte[] { 3 }, token);
                        }
                        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                        catch (Exception ex)
                        {
                            // Kanal koptu. O anda taşınan parça gönderilmediyse kuyruğa
                            // geri konur: kalan kanallar onu tamamlar, tüm aktarım
                            // tek bir kopan bağlantı yüzünden eksik kalmaz.
                            if (!chunkSent && current is not null && !token.IsCancellationRequested)
                            {
                                chunkQueue.Enqueue(current);
                                Volatile.Write(ref lastFileId, current.FileId);
                            }

                            Interlocked.Increment(ref failedWorkers);
                            Interlocked.CompareExchange(ref firstWorkerError, ex.Message, null);
                        }
                        finally
                        {
                            if (counted) Interlocked.Decrement(ref activeConns);
                        }
                    }));
                }

                await Task.WhenAll(tasks);

                foreach (var h in readHandles.Values)
                {
                    try { h.Dispose(); } catch { }
                }
                readHandles.Clear();

                // Son olay: kalan %1-2 arayüzde "takıldı" görünmesin.
                if (!token.IsCancellationRequested)
                {
                    ProgressChanged?.Invoke(this, new FlashProgressEventArgs(
                        100.0, totalBytes, totalBytes, 0, TimeSpan.Zero, 0,
                        new Dictionary<int, double>(),
                        entries.Count > 0 ? entries[^1].relName : "",
                        entries.Count, entries.Count));
                }

                if (token.IsCancellationRequested)
                {
                    OnStatus(Loc.S("Flash aktarımı iptal edildi."));
                    return new TransferResult(false, Loc.S("Kullanıcı tarafından iptal edildi."))
                { Outcome = TransferOutcome.Cancelled };
                }

                long sentFinal = Interlocked.Read(ref totalSent);
                if (sentFinal < totalBytes)
                {
                    string reason = Volatile.Read(ref firstWorkerError) ?? Loc.S("veri kanalı kapandı");
                    OnError(Loc.F("Flash Gönderim Hatası: {0} / {1} gönderildi — {2}",
                        FileTransferService.FormatSize(sentFinal),
                        FileTransferService.FormatSize(totalBytes), reason));
                    return new TransferResult(false,
                        Loc.F("Eksik gönderim: {0} / {1}. {2}",
                            FileTransferService.FormatSize(sentFinal),
                            FileTransferService.FormatSize(totalBytes), reason))
                    { Outcome = TransferOutcome.Connection };
                }

                int failed = Volatile.Read(ref failedWorkers);
                if (failed > 0)
                    OnStatus(Loc.F("{0} veri kanalı kapandı; kalan kanallar tüm dosyaları iletti.", failed));

                // Master üzerinden ACK bekle (Alıcı diske yazmayı bitirdi mi?)
                OnStatus(Loc.S("Alıcının dosyaları birleştirmesi bekleniyor…"));
                await stream.WriteAsync(new byte[] { 99 }, token); // Gönderim bitti sinyali
                await stream.FlushAsync(token);

                var ackBuf = new byte[1];
                int ackRead = await NetworkManager.ReadWithTimeoutAsync(
                    stream, ackBuf, token, AckTimeoutMs,
                    Loc.S("Alıcı 120 sn içinde birleştirmeyi onaylamadı. Karşı cihazın diski yavaş veya bağlantı koptu."));
                if (ackRead == 0) throw new IOException(Loc.S("Alıcı onaylamadan bağlantıyı kesti."));
                if (ackBuf[0] != 1) throw new IOException(Loc.S("Alıcıdan geçersiz ACK."));

                OnStatus(Loc.S("✓ Flash Aktarım Başarılı."));
                return new TransferResult(true, Loc.S("Flash aktarım başarılı."));
            }
            catch (OperationCanceledException)
            {
                OnStatus(Loc.S("Flash aktarımı iptal edildi."));
                return new TransferResult(false, Loc.S("Kullanıcı tarafından iptal edildi."))
                { Outcome = TransferOutcome.Cancelled };
            }
            catch (Exception ex)
            {
                OnError(Loc.F("Flash Gönderim Hatası: {0}", ex.Message));
                return TransferResult.FromException(ex);
            }
            finally
            {
                masterClient?.Close();
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  ALICI (RECEIVER)
        // ═════════════════════════════════════════════════════════════════════
        public async Task<TransferResult> ReceiveFlashAsync(
            TcpClient masterClient,
            BinaryReader masterReader,
            BinaryWriter masterWriter,
            string saveDirectory)
        {
            var token = _cts.Token;

            TcpListener? workerListener = null;
            ConcurrentDictionary<int, SafeFileHandle>? openedHandles = null;

            try
            {
                int maxConns = masterReader.ReadInt32();
                long totalBytes = masterReader.ReadInt64();
                string jsonDict = masterReader.ReadString();

                var fileDict = JsonSerializer.Deserialize<List<FlashFileDict>>(jsonDict) ?? new();

                // Worker'lar için rastgele (ephemeral) port aç
                workerListener = new TcpListener(IPAddress.Any, 0);
                workerListener.Start();
                int dataPort = ((IPEndPoint)workerListener.LocalEndpoint).Port;

                // Göndericiye dataPort'u bildir
                masterWriter.Write(dataPort);
                await masterClient.GetStream().FlushAsync(token);

                OnStatus(Loc.F("Flash Modu: {0} dosya hazırlanıyor…", fileDict.Count));

                // Dosya yollarını doğrula; disk işlemi yapma. Büyük bir oyun
                // klasöründe on binlerce dosyayı aktarımdan önce açmak dakikalar
                // sürüyordu ve gönderen 0%'da bekliyordu. Artık her dosya ilk
                // parçası geldiğinde açılır; 32 kanal aynı anda açabilir.
                string saveRoot = Path.GetFullPath(saveDirectory);
                string saveRootWithSep = saveRoot.EndsWith(Path.DirectorySeparatorChar)
                    ? saveRoot
                    : saveRoot + Path.DirectorySeparatorChar;

                var filePaths = new Dictionary<int, string>(fileDict.Count);
                var savedPaths = new List<string>(fileDict.Count);

                foreach (var fd in fileDict)
                {
                    string safePath = Path.GetFullPath(Path.Combine(saveDirectory, fd.RelativePath));
                    if (!safePath.StartsWith(saveRootWithSep, StringComparison.OrdinalIgnoreCase))
                        throw new IOException(Loc.S("Geçersiz dosya yolu: ") + fd.RelativePath);

                    filePaths[fd.Id] = safePath;
                    savedPaths.Add(safePath);
                }

                var fileById = fileDict.ToDictionary(f => f.Id);
                var fileHandleTasks = new ConcurrentDictionary<int, Lazy<Task<SafeFileHandle>>>();
                openedHandles = new ConcurrentDictionary<int, SafeFileHandle>();

                Task<SafeFileHandle> OpenFile(int id)
                {
                    var fd = fileById[id];
                    string path = filePaths[id];
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);

                    var handle = File.OpenHandle(path, FileMode.Create, FileAccess.Write,
                        FileShare.ReadWrite, FileOptions.Asynchronous);
                    try
                    {
                        RandomAccess.SetLength(handle, fd.Size); // SSD fragmantasyonunu engeller
                        openedHandles[id] = handle;
                        return Task.FromResult(handle);
                    }
                    catch
                    {
                        handle.Dispose();
                        throw;
                    }
                }

                Lazy<Task<SafeFileHandle>> HandleFor(int id) =>
                    fileHandleTasks.GetOrAdd(id, i => new Lazy<Task<SafeFileHandle>>(
                        () => Task.Run(() => OpenFile(i)),
                        LazyThreadSafetyMode.ExecutionAndPublication));

                OnStatus(Loc.F("Flash Modu: Dinleniyor (Port {0})…", dataPort));

                long totalReceived = 0;
                int activeConns = 0;
                var threadProgressDict = new ConcurrentDictionary<int, double>();

                int maxFileId = fileDict.Count > 0 ? fileDict.Max(f => f.Id) : -1;
                var fileSizes = new long[maxFileId + 1];
                foreach (var fd in fileDict) fileSizes[fd.Id] = fd.Size;

                var fileBytes = new long[maxFileId + 1];
                var fileDone  = new int[maxFileId + 1];
                int completedFiles = 0;
                int lastFileId = 0;
                string firstName = fileDict.Count > 0 ? fileDict[0].RelativePath : "";

                // UI Reporter Task
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var lastTime = DateTime.UtcNow;
                        long lastRecv = 0;
                        while (!token.IsCancellationRequested && Interlocked.Read(ref totalReceived) < totalBytes)
                        {
                            await Task.Delay(200, token); // Daha akıcı bir UI için 200ms
                            var now = DateTime.UtcNow;
                            var deltaSec = (now - lastTime).TotalSeconds;
                            long currentRecv = Interlocked.Read(ref totalReceived);
                            double mbps = deltaSec > 0 ? ((currentRecv - lastRecv) / deltaSec) / 1048576.0 : 0;

                            lastTime = now;
                            lastRecv = currentRecv;

                            double pct = totalBytes > 0 ? (currentRecv * 100.0) / totalBytes : 100;
                            var remTime = mbps > 0 ? TimeSpan.FromSeconds((totalBytes - currentRecv) / (mbps * 1048576.0)) : TimeSpan.Zero;

                            var tp = new Dictionary<int, double>(threadProgressDict);
                            int nameId = Volatile.Read(ref lastFileId);
                            string currentName = nameId >= 0 && nameId < fileDict.Count
                                ? fileDict[nameId].RelativePath
                                : firstName;

                            ProgressChanged?.Invoke(this, new FlashProgressEventArgs(
                                pct, currentRecv, totalBytes, mbps, remTime, activeConns, tp,
                                currentName, Volatile.Read(ref completedFiles), fileDict.Count));
                        }
                    }
                    catch (OperationCanceledException) { }
                });

                var workerTasks = new List<Task>();

                // Dinleme döngüsü (Bağlantılar geldikçe kabul et)
                _ = Task.Run(async () =>
                {
                    int accepted = 0;
                    while (accepted < maxConns && !token.IsCancellationRequested)
                    {
                        TcpClient worker;
                        try
                        {
                            worker = await workerListener.AcceptTcpClientAsync(token);
                        }
                        catch (OperationCanceledException) { break; }
                        catch (ObjectDisposedException) { break; }
                        catch (SocketException) { break; }

                        accepted++;
                        Interlocked.Increment(ref activeConns);
                        int threadId = accepted;
                        threadProgressDict[threadId] = 0.0;

                        workerTasks.Add(Task.Run(async () =>
                        {
                            try
                            {
                                using (worker)
                                {
                                    worker.NoDelay = true;

                                    using var wStream = worker.GetStream();

                                    var hello = new byte[1];
                                    if (!await ReadExactAsync(wStream, hello, 1, token)) return;
                                    if (hello[0] != 1) return; // Yanlış protokol

                                    byte[] buffer = new byte[ChunkSize];
                                    byte[] header = new byte[17];

                                    while (!token.IsCancellationRequested)
                                    {
                                        if (!await ReadExactAsync(wStream, header, 17, token)) break;

                                        byte cmd = header[0];
                                        if (cmd == 3) break; // Bitti
                                        if (cmd != 2) throw new IOException(Loc.S("Bilinmeyen komut."));

                                        int fileId = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(1));
                                        long offset = BinaryPrimitives.ReadInt64LittleEndian(header.AsSpan(5));
                                        int length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(13));
                                        Volatile.Write(ref lastFileId, fileId);

                                        // Eski bir gönderen daha büyük parça yollayabilir;
                                        // tampon parça boyuna göre büyür, sabit boyuta takılmaz.
                                        const int MaxChunkLength = 64 * 1024 * 1024;
                                        if (fileId < 0 || fileId >= fileSizes.Length ||
                                            offset < 0 || length < 0 || length > MaxChunkLength)
                                            throw new IOException(Loc.S("Geçersiz parça başlığı."));
                                        if (length > buffer.Length)
                                            buffer = new byte[length];

                                        if (length > 0)
                                        {
                                            // Parçayı belleğe oku
                                            var mem = buffer.AsMemory(0, length);
                                            int readTotal = 0;
                                            while (readTotal < length)
                                            {
                                                int r = await wStream.ReadAsync(buffer.AsMemory(readTotal, length - readTotal), token);
                                                if (r == 0) throw new IOException(Loc.S("Bağlantı koptu."));
                                                readTotal += r;

                                                // UI Anlık ilerleme (ör. 8MB'ın yüzdesi)
                                                threadProgressDict[threadId] = (readTotal * 100.0) / length;
                                            }

                                            // Diske yaz — dosya ilk parçada açılır, 32 kanal
                                            // birbirini beklemeden farklı dosyalara yazabilir.
                                            var handle = await HandleFor(fileId).Value;
                                            await RandomAccess.WriteAsync(handle, mem, offset, token);
                                        }
                                        else
                                        {
                                            // Boş dosya: hiç veri gelmese de diskte oluşmalı.
                                            _ = await HandleFor(fileId).Value;
                                        }

                                        Interlocked.Add(ref totalReceived, length);

                                        long fileTotal = Interlocked.Add(ref fileBytes[fileId], length);
                                        if (fileId < fileSizes.Length && fileTotal >= fileSizes[fileId] &&
                                            Interlocked.Exchange(ref fileDone[fileId], 1) == 0)
                                        {
                                            Interlocked.Increment(ref completedFiles);
                                        }
                                    }
                                }
                                threadProgressDict[threadId] = 100.0; // Bittiğinde dolu kalsın
                            }
                            catch (Exception) { /* Kanal koptu; eksik veri aşağıda doğrulanır */ }
                            finally { Interlocked.Decrement(ref activeConns); }
                        }));
                    }
                });

                // Master'dan bitiş sinyali bekle
                byte masterSig = masterReader.ReadByte();
                if (masterSig != 99) throw new IOException(Loc.S("Master bağlantı beklenmedik bir şekilde koptu."));

                // Tüm worker görevleri bitti mi bekle
                await Task.WhenAll(workerTasks.ToArray());

                long received = Interlocked.Read(ref totalReceived);
                if (received != totalBytes)
                    throw new IOException(
                        $"Eksik veri: {FileTransferService.FormatSize(received)} / " +
                        Loc.F("{0}. Dosyalar eksik, yeniden gönderin.", FileTransferService.FormatSize(totalBytes)));

                // Dosyaları kapat (ACK'ten önce: alıcı "hazır" dediğinde diskte tam olsun)
                foreach (var h in openedHandles.Values) h.Dispose();
                openedHandles.Clear();

                // Master'a ACK dön
                masterWriter.Write((byte)1);
                await masterClient.GetStream().FlushAsync(token);

                ProgressChanged?.Invoke(this, new FlashProgressEventArgs(
                    100.0, totalBytes, totalBytes, 0, TimeSpan.Zero, 0, new Dictionary<int, double>(),
                    firstName, fileDict.Count, fileDict.Count));
                OnStatus(Loc.S("✓ Dosyalar başarıyla birleştirildi."));

                return new TransferResult(true, Loc.S("Flash transfer başarılı."))
                {
                    SavedPaths = savedPaths
                };
            }
            catch (Exception ex)
            {
                OnError(Loc.F("Flash Alım Hatası: {0}", ex.Message));
                return new TransferResult(false, ex.Message);
            }
            finally
            {
                workerListener?.Stop();
                masterClient?.Close();

                if (openedHandles != null)
                {
                    foreach (var h in openedHandles.Values)
                    {
                        try { h.Dispose(); } catch { }
                    }
                }
            }
        }

        /// <summary>
        /// Sockette tam olarak <paramref name="count"/> bayt okuyana kadar bekler.
        /// Bağlantı kapanırsa false döner; yarım başlıkla ilerlenmez.
        /// </summary>
        private static async Task<bool> ReadExactAsync(
            NetworkStream stream, byte[] buffer, int count, CancellationToken token)
        {
            int read = 0;
            while (read < count)
            {
                int r = await stream.ReadAsync(buffer.AsMemory(read, count - read), token);
                if (r == 0) return false;
                read += r;
            }
            return true;
        }
    }
}
