using Dosyaktar.Localization;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Dosyaktar.Services
{
    // ─────────────────────────────────────────────────────────────────────────
    //  Güncelleme konfigürasyonu
    //  ⚠ SADECE BU İKİ SATIRI DEĞİŞTİRİN:
    // ─────────────────────────────────────────────────────────────────────────
    internal static class UpdateConfig
    {
        public const string GitHubOwner = "muhammertasci11";
        public const string GitHubRepo  = "Dosyaktar";
        public const string AssetName   = "Dosyaktar.exe";
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Güncelleme bilgisi DTO
    // ─────────────────────────────────────────────────────────────────────────
    public sealed record UpdateInfo(
        Version LatestVersion,
        string  DownloadUrl,
        string  ReleaseNotes,
        string  TagName
    );

    // ─────────────────────────────────────────────────────────────────────────
    //  Güncelleme Servisi
    //
    //  Akış:
    //    1. CheckForUpdateAsync()  → GitHub Releases API'ye bakar
    //    2. DownloadUpdateAsync()  → %TEMP%'e indirir, ilerleme bildirir
    //    3. ApplyUpdate()          → .bat script ile eski EXE'yi yenisiyle
    //                                değiştirir ve uygulamayı yeniden başlatır
    //
    //  Otomatik mod (AutoUpdate = true):
    //    MainWindow açılışında CheckAndAutoUpdateAsync() çağrılır;
    //    arka planda indirir, biter bitmez uygular (kullanıcı onayı gerekmez).
    // ─────────────────────────────────────────────────────────────────────────
    public sealed class UpdateService
    {
        private static readonly HttpClient _http = CreateHttpClient();
        // API kotasına takılmamak için HTML yönlendirmesi ve atom akışı bu istemciyle okunur.
        private static readonly HttpClient _web  = CreateWebClient();

        public event EventHandler<string>? StatusChanged;
        public event EventHandler<int>?    ProgressChanged; // 0-100
        /// <summary>Son kontrol ağ/API/yanıt hatası yüzünden tamamlanamadıysa true.</summary>
        public bool LastCheckFailed { get; private set; }

        private void OnStatus(string s) => StatusChanged?.Invoke(this, s);
        private void OnProgress(int p)  => ProgressChanged?.Invoke(this, p);

        // ── HTTP Client ───────────────────────────────────────────────────────
        private static HttpClient CreateHttpClient()
        {
            // Ensure modern TLS for GitHub API
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12 | System.Net.SecurityProtocolType.Tls13;

            var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            client.DefaultRequestHeaders.UserAgent.Add(
                new ProductInfoHeaderValue("Dosyaktar", GetCurrentVersion().ToString()));
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            return client;
        }

        private static HttpClient CreateWebClient()
        {
            var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
            var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.UserAgent.Add(
                new ProductInfoHeaderValue("Dosyaktar", GetCurrentVersion().ToString()));
            return client;
        }

        // ── Mevcut sürüm ──────────────────────────────────────────────────────
        public static Version GetCurrentVersion()
        {
            var v = Assembly.GetEntryAssembly()?.GetName().Version
                    ?? new Version(1, 0, 0, 0);
            return new Version(v.Major, v.Minor, v.Build);
        }

        // ── Güncelleme kontrolü ───────────────────────────────────────────────
        /// <summary>
        /// GitHub'daki en son release'i kontrol eder.
        /// Yeni sürüm varsa <see cref="UpdateInfo"/> döner, yoksa/hata varsa null.
        /// </summary>
        public async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
        {
            LastCheckFailed = false;
            try
            {
                OnStatus(Loc.S("GitHub'da güncel sürüm aranıyor..."));

                // Önce kotasız yollar: releases/latest → 302 → /releases/tag/vX.Y.Z, sonra atom akışı.
                var (handled, pageInfo) = await TryCheckViaReleasePageAsync(ct);
                if (handled) return pageInfo;

                var (atomHandled, atomInfo) = await TryCheckViaAtomAsync(ct);
                if (atomHandled) return atomInfo;

                // Yedek: GitHub Releases API (anonim 60 istek/saat/IP)
                string url = $"https://api.github.com/repos/{UpdateConfig.GitHubOwner}" +
                             $"/{UpdateConfig.GitHubRepo}/releases/latest";

                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeoutCts.CancelAfter(TimeSpan.FromSeconds(20));
                using var resp = await _http.GetAsync(url, timeoutCts.Token);

                if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    // Repo henüz yok, sessizce geç. (Kullanıcı manuel güncelleme yapmak istemiyor/kurulum yapmamış)
                    return null;
                }
                if (!resp.IsSuccessStatusCode)
                {
                    LastCheckFailed = true;
                    OnStatus(resp.StatusCode == System.Net.HttpStatusCode.Forbidden
                        ? Loc.S("Güncelleme kontrolü şu an yapılamıyor — daha sonra tekrar deneyin.")
                        : Loc.S("Güncelleme sunucusuna ulaşılamadı — daha sonra tekrar deneyin."));
                    return null;
                }

                string json = await resp.Content.ReadAsStringAsync(ct);
                using var doc  = JsonDocument.Parse(json);
                var root = doc.RootElement;

                string tag = root.GetProperty("tag_name").GetString() ?? "";
                if (!TryParseVersion(tag, out var latest))
                {
                    LastCheckFailed = true;
                    OnStatus(Loc.F("⚠ Geçersiz sürüm etiketi: {0}", tag));
                    return null;
                }

                var current = GetCurrentVersion();
                if (latest <= current)
                {
                    OnStatus(Loc.F("✓ Güncelsiniz (v{0})", current));
                    return null;
                }

                string? downloadUrl = FindAssetUrl(root);
                if (downloadUrl == null)
                {
                    LastCheckFailed = true;
                    OnStatus(Loc.F("⚠ Release'de '{0}' bulunamadı — release'e Dosyaktar.exe ekleyin.", UpdateConfig.AssetName));
                    return null;
                }

                string notes = root.TryGetProperty("body", out var body) ? (body.GetString() ?? "") : "";
                OnStatus(Loc.F("🎉 Yeni sürüm bulundu: {0} (şu an: v{1})", tag, current));
                return new UpdateInfo(latest, downloadUrl, notes, tag);
            }
            catch (HttpRequestException)
            {
                LastCheckFailed = true;
                OnStatus(Loc.S("⚠ İnternet bağlantısı yok — güncelleme kontrol edilemedi."));
                return null;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return null;
            }
            catch (OperationCanceledException)
            {
                LastCheckFailed = true;
                OnStatus(Loc.S("Güncelleme kontrolü şu an yapılamıyor — daha sonra tekrar deneyin."));
                return null;
            }
            catch (Exception ex)
            {
                LastCheckFailed = true;
                OnStatus(Loc.F("⚠ Güncelleme hatası: {0}", ex.Message));
                return null;
            }
        }

        // 1) github.com/.../releases/latest → 302 Location: .../releases/tag/vX.Y.Z (API kotası yok)
        private async Task<(bool Handled, UpdateInfo? Info)> TryCheckViaReleasePageAsync(CancellationToken ct)
        {
            string tag;
            try
            {
                string latestPage = $"https://github.com/{UpdateConfig.GitHubOwner}/{UpdateConfig.GitHubRepo}/releases/latest";
                using var resp = await _web.GetAsync(latestPage, HttpCompletionOption.ResponseHeadersRead, ct);
                var location = resp.Headers.Location;
                if (location == null) return (false, null);

                string href = location.IsAbsoluteUri ? location.AbsoluteUri : location.OriginalString;
                tag = ExtractTagFromUrl(href);
                if (tag.Length == 0) return (false, null);
            }
            catch (HttpRequestException) { return (false, null); }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return (false, null); }
            catch (Exception) { return (false, null); }

            string notes = await TryFetchReleaseNotesAsync(tag, ct);
            return await BuildUpdateInfoAsync(tag, notes, ct);
        }

        // 2) releases.atom akışı: API kotasına takılmadan en son release etiketi ve notları
        private async Task<(bool Handled, UpdateInfo? Info)> TryCheckViaAtomAsync(CancellationToken ct)
        {
            try
            {
                string atomUrl = $"https://github.com/{UpdateConfig.GitHubOwner}/{UpdateConfig.GitHubRepo}/releases.atom";
                using var resp = await _web.GetAsync(atomUrl, ct);
                if (!resp.IsSuccessStatusCode) return (false, null);

                string xml = await resp.Content.ReadAsStringAsync(ct);
                var doc = XDocument.Parse(xml);
                XNamespace ns = "http://www.w3.org/2005/Atom";
                var entry = doc.Root?.Elements(ns + "entry").FirstOrDefault();
                if (entry == null) return (false, null);

                string href = entry.Elements(ns + "link")
                    .Select(l => l.Attribute("href")?.Value ?? "")
                    .FirstOrDefault(h => h.Contains("/releases/tag/", StringComparison.OrdinalIgnoreCase)) ?? "";
                string tag = ExtractTagFromUrl(href);
                if (tag.Length == 0) return (false, null);

                string notes = HtmlToText(entry.Element(ns + "content")?.Value ?? "");
                return await BuildUpdateInfoAsync(tag, notes, ct);
            }
            catch (HttpRequestException) { return (false, null); }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return (false, null); }
            catch (Exception) { return (false, null); }
        }

        private async Task<(bool Handled, UpdateInfo? Info)> BuildUpdateInfoAsync(
            string tag, string notes, CancellationToken ct)
        {
            if (!TryParseVersion(tag, out var latest))
            {
                LastCheckFailed = true;
                OnStatus(Loc.F("⚠ Geçersiz sürüm etiketi: {0}", tag));
                return (true, null);
            }

            var current = GetCurrentVersion();
            if (latest <= current)
            {
                OnStatus(Loc.F("✓ Güncelsiniz (v{0})", current));
                return (true, null);
            }

            string downloadUrl = $"https://github.com/{UpdateConfig.GitHubOwner}/{UpdateConfig.GitHubRepo}" +
                                 $"/releases/download/{Uri.EscapeDataString(tag)}/{UpdateConfig.AssetName}";
            try
            {
                using var req  = new HttpRequestMessage(HttpMethod.Head, downloadUrl);
                using var head = await _web.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
                if (head.StatusCode == HttpStatusCode.NotFound)
                {
                    LastCheckFailed = true;
                    OnStatus(Loc.F("⚠ Release'de '{0}' bulunamadı — release'e Dosyaktar.exe ekleyin.", UpdateConfig.AssetName));
                    return (true, null);
                }
            }
            catch (HttpRequestException) { /* ağ hatası indirme sırasında tekrar denenir */ }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested) { }

            OnStatus(Loc.F("🎉 Yeni sürüm bulundu: {0} (şu an: v{1})", tag, current));
            return (true, new UpdateInfo(latest, downloadUrl, notes, tag));
        }

        private static string ExtractTagFromUrl(string href)
        {
            const string marker = "/releases/tag/";
            int idx = href.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return "";
            return Uri.UnescapeDataString(href[(idx + marker.Length)..]).Split('?', '#')[0].Trim('/');
        }

        private async Task<string> TryFetchReleaseNotesAsync(string tag, CancellationToken ct)
        {
            try
            {
                string atomUrl = $"https://github.com/{UpdateConfig.GitHubOwner}/{UpdateConfig.GitHubRepo}/releases.atom";
                using var resp = await _web.GetAsync(atomUrl, ct);
                if (!resp.IsSuccessStatusCode) return "";

                string xml = await resp.Content.ReadAsStringAsync(ct);
                var doc = XDocument.Parse(xml);
                XNamespace ns = "http://www.w3.org/2005/Atom";
                foreach (var entry in doc.Root?.Elements(ns + "entry") ?? Enumerable.Empty<XElement>())
                {
                    string href = entry.Elements(ns + "link")
                        .Select(l => l.Attribute("href")?.Value ?? "")
                        .FirstOrDefault(h => h.EndsWith("/" + tag, StringComparison.OrdinalIgnoreCase)) ?? "";
                    if (href.Length == 0) continue;
                    return HtmlToText(entry.Element(ns + "content")?.Value ?? "");
                }
            }
            catch { }
            return "";
        }

        private static string HtmlToText(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return "";
            string s = html;
            s = Regex.Replace(s, @"<\s*li[^>]*>", "• ", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<\s*br\s*/?\s*>", "\n", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<\s*/\s*(?:p|li|h[1-6]|ul|ol)\s*>", "\n", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<[^>]+>", "");
            s = WebUtility.HtmlDecode(s);
            s = s.Replace("\r\n", "\n").Replace('\r', '\n');
            s = Regex.Replace(s, @"[ \t]+\n", "\n");
            s = Regex.Replace(s, @"\n[ \t]+", "\n");
            s = Regex.Replace(s, @"\n{3,}", "\n\n");
            return s.Trim();
        }

        private static string? FindAssetUrl(JsonElement root)
        {
            if (!root.TryGetProperty("assets", out var assets)) return null;
            foreach (var asset in assets.EnumerateArray())
            {
                string? name = asset.GetProperty("name").GetString();
                if (name != null && name.StartsWith("Dosyaktar", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    return asset.GetProperty("browser_download_url").GetString();
            }
            return null;
        }

        // ── İndirme ───────────────────────────────────────────────────────────
        /// <summary>
        /// Yeni exe'yi %TEMP%'e indirir. İlerleme 0-100 arası <see cref="ProgressChanged"/> ile bildirilir.
        /// </summary>
        public async Task<string> DownloadUpdateAsync(
            UpdateInfo info,
            IProgress<int>? progress = null,
            CancellationToken ct = default)
        {
            OnStatus(Loc.S("Güncelleme indiriliyor..."));
            string dest = Path.Combine(Path.GetTempPath(), "Dosyaktar_update.exe");

            using var resp = await _http.GetAsync(
                info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();

            long total = resp.Content.Headers.ContentLength ?? -1;

            await using var src   = await resp.Content.ReadAsStreamAsync(ct);
            await using var outFs = new FileStream(dest, FileMode.Create, FileAccess.Write,
                                                   FileShare.None, 81920, true);

            var  buf        = new byte[81920];
            long downloaded = 0;
            int  read;

            while ((read = await src.ReadAsync(buf, ct)) > 0)
            {
                await outFs.WriteAsync(buf.AsMemory(0, read), ct);
                downloaded += read;

                if (total > 0)
                {
                    int pct = (int)(downloaded * 100 / total);
                    progress?.Report(pct);
                    OnProgress(pct);
                }
            }

            progress?.Report(100);
            OnProgress(100);
            OnStatus(Loc.F("İndirme tamamlandı. ({0})", FormatBytes(downloaded)));
            return dest;
        }

        // ── Uygula (Tüm PC'lerde geçerli) ───────────────────────────────────
        /// <summary>
        /// Geçici bir .bat dosyası oluşturur:
        ///   1. Bu process kapanana kadar bekler.
        ///   2. İndirilen EXE'yi mevcut EXE'nin üzerine kopyalar.
        ///   3. Uygulamayı yeniden başlatır.
        ///
        /// Bu mekanizma sayesinde hem gönderici hem alıcı PC'deki uygulama
        /// bir sonraki açılışta güncellenmiş olur — ayrı kurulum gerekmez.
        /// </summary>
        public static void ApplyUpdate(string newExePath)
        {
            string currentExe = Process.GetCurrentProcess().MainModule!.FileName;
            int    currentPid = Process.GetCurrentProcess().Id;
            string batPath    = Path.Combine(Path.GetTempPath(), "dosyaktar_updater.bat");

            string bat = $"""
@echo off
chcp 65001 >nul
title Dosyaktar Guncelleyici

:WAIT
tasklist /FI "PID eq {currentPid}" 2>NUL | find /I "{currentPid}" >NUL
if not errorlevel 1 (
    timeout /t 1 /nobreak >nul
    goto WAIT
)

echo Guncelleniyor...
copy /Y "{newExePath}" "{currentExe}"
if errorlevel 1 (
    echo HATA: Dosya kopyalanamadi. Yonetici hakki gerekebilir.
    pause
    goto END
)

echo Baslatiliyor...
explorer.exe "{currentExe}"

:END
del "{newExePath}" 2>nul
del "%~f0" 2>nul
""";

            File.WriteAllText(batPath, bat, System.Text.Encoding.UTF8);

            Process.Start(new ProcessStartInfo
            {
                FileName        = batPath,
                UseShellExecute = true,
                WindowStyle     = ProcessWindowStyle.Hidden,
                Verb            = "runas" // yönetici olarak çalıştır
            });

            System.Windows.Application.Current.Dispatcher.Invoke(
                System.Windows.Application.Current.Shutdown);
        }

        // ── Tam otomatik güncelleme (sessiz mod) ──────────────────────────────
        /// <summary>
        /// <para>Uygulama açılışında çağrılır.</para>
        /// <para>
        /// Eğer <paramref name="silent"/> = true ise kullanıcıya sormadan
        /// indirir ve uygular (tam otomatik).
        /// </para>
        /// <para>
        /// Eğer <paramref name="silent"/> = false ise sadece kontrol eder,
        /// yeni sürüm varsa UpdateInfo döner → UI güncelleştirme penceresini açar.
        /// </para>
        /// </summary>
        public async Task<UpdateInfo?> CheckAndMaybeAutoUpdateAsync(
            bool silent,
            CancellationToken ct = default)
        {
            var info = await CheckForUpdateAsync(ct);
            if (info == null) return null;

            if (!silent) return info; // UI penceresi açılsın

            // Sessiz mod: indir ve uygula
            try
            {
                OnStatus(Loc.F("Yeni sürüm bulundu: {0} — arka planda indiriliyor...", info.TagName));
                string exe = await DownloadUpdateAsync(info, ct: ct);
                OnStatus(Loc.S("Güncelleme hazır, uygulama yeniden başlatılıyor..."));
                await Task.Delay(500, ct);
                ApplyUpdate(exe);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                OnStatus(Loc.F("Otomatik güncelleme başarısız: {0}", ex.Message));
                return info; // başarısızsa UI penceresi açılsın
            }
            return null;
        }

        // ── Yardımcılar ───────────────────────────────────────────────────────
        private static bool TryParseVersion(string tag, out Version version)
        {
            version = new Version(0, 0, 0);
            string clean = tag.TrimStart('v', 'V').Trim();
            return Version.TryParse(clean, out version!);
        }

        private static string FormatBytes(long bytes) =>
            bytes >= 1_048_576
                ? (bytes / 1_048_576.0).ToString("F1", Dosyaktar.Localization.Loc.Culture) + " MB"
                : (bytes / 1024.0).ToString("F0", Dosyaktar.Localization.Loc.Culture) + " KB";
    }
}
