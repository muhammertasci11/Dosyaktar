using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace Dosyaktar.Services
{
    /// <summary>Klasörden tanınan sağlayıcısız oyun.</summary>
    public sealed record DetectedGame(string Name, string InstallPath, string? ExecutablePath, string Kind);

    /// <summary>
    /// Sağlayıcısı olmayan (klasöre indirilmiş) oyunları işaretçi dosyalarından
    /// bulur: Unity, Unreal, Godot, Java (game.jar + bat) ve UWP paketleri.
    /// </summary>
    public static class GameDiscovery
    {
        private const int VisitBudget = 6000;
        private const int MaxDepth = 3;

        // Yalnızca dosya adına bakılır; kurulum/crash yardımcıları oyun exe'si sayılmaz.
        private static readonly Regex JunkExe = new(
            @"^(?:unins|uninstall|crash|crashpad|crashreport|report|setup|install|vcredist|vc_redist|dxsetup|dxwebsetup|directx|dotnet|oalinst|ue4prereq|ueprereq|ue4prereqsetup|unitycrashhandler|easyanticheat|eac|battleye|beservice|start_protected_game|notification_helper|createdump|ffmpeg|7z|winrar|chrome|msedge|redist|launcher_)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Sürücü kökü ve kullanıcı klasörlerinin üst seviyesindeki sistem/medya klasörleri.
        private static readonly HashSet<string> TopExclude = new(StringComparer.OrdinalIgnoreCase)
        {
            "$recycle.bin", "system volume information", "lost.dir", "windows", "windows.old",
            "windowsapps", "wpsystem", "program files", "program files (x86)", "programdata",
            "users", "recovery", "config.msi", "perflogs", "documents and settings",
            "onedrivetemp", "intel", "amd", "swsetup", "solidworks corp", "solidworks data",
            "solidworks_flexnet_server", "ruby33-x64", "telemetrylogs", "tv_sdk", "opencode",
            "tmp", "inetpub", "boot", ".cache", "cpy_saves", "android", "audiobooks", "dcim",
            "documents", "download", "movies", "music", "pictures", "podcasts", "recordings",
            "ringtones", "notifications", "steamlibrary", "epic games", "unity", "kilpayi",
            "xboxgames", "xerox_gpd_pcl6_x64", "$windows.~bt", "$windows.~ws"
        };

        // Oyun kökü bulunmayan klasörlerde gereksiz derinleşmeyi önleyen adlar.
        private static readonly HashSet<string> SkipSubtree = new(StringComparer.OrdinalIgnoreCase)
        {
            "windows", "winsxs", "jre", "node_modules", ".git", "screenshots", "screenshot",
            "_commonredist", "engine", "directx", "redist", "dotnet", "binaries", "content",
            "audio", "gfx", "map", "mods", "modsexamples", "saves", "settings", "statistics",
            "ui", "locales", "resources", "appxmetadata", "telemetry", "logs", "cache", "packs",
            "fix repair", "redistributable", "crashreports", "temp"
        };

        /// <summary>Sürücülerdeki ve kullanıcı klasörlerindeki sağlayıcısız oyunları tarar.</summary>
        public static List<DetectedGame> ScanDrives(CancellationToken ct = default)
        {
            var results = new List<DetectedGame>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int visitedCount = 0;
            bool stop = false;

            void ScanTree(string dir, int depth)
            {
                ct.ThrowIfCancellationRequested();
                if (stop || depth > MaxDepth) return;

                DirectoryInfo info;
                try
                {
                    info = new DirectoryInfo(dir);
                    if (!info.Exists || IsReparse(info)) return;
                }
                catch { return; }

                if (!visited.Add(Normalize(dir))) return;
                visitedCount++;
                if (visitedCount > VisitBudget) { stop = true; return; }

                FileSystemInfo[] entries;
                try { entries = info.EnumerateFileSystemInfos().ToArray(); }
                catch { return; }

                var hit = Detect(dir, entries);
                if (hit != null)
                {
                    results.Add(hit);
                    return; // oyun kökünün içine inilmez
                }

                if (depth >= MaxDepth) return;

                foreach (var child in entries.OfType<DirectoryInfo>())
                {
                    if (stop) return;
                    if (IsReparse(child)) continue;
                    string low = child.Name.ToLowerInvariant();
                    if (low.StartsWith(".") || low.StartsWith("$") || SkipSubtree.Contains(low)) continue;
                    ScanTree(child.FullName, depth + 1);
                }
            }

            void ScanChildren(string anchor, bool topExclude, params string[] extraSkip)
            {
                if (stop) return;

                DirectoryInfo info;
                try
                {
                    info = new DirectoryInfo(anchor);
                    if (!info.Exists) return;
                }
                catch { return; }

                FileSystemInfo[] items;
                try { items = info.EnumerateFileSystemInfos().ToArray(); }
                catch { return; }

                foreach (var child in items.OfType<DirectoryInfo>())
                {
                    ct.ThrowIfCancellationRequested();
                    if (stop) return;
                    if (IsReparse(child)) continue;

                    string low = child.Name.ToLowerInvariant();
                    if (low.StartsWith("$") || low.StartsWith(".")) continue;
                    if (topExclude && TopExclude.Contains(low)) continue;
                    if (extraSkip.Any(x => x.Equals(low, StringComparison.OrdinalIgnoreCase))) continue;

                    ScanTree(child.FullName, 0);
                }
            }

            try
            {
                foreach (var driveRoot in FixedDriveRoots())
                {
                    ct.ThrowIfCancellationRequested();
                    ScanChildren(driveRoot, topExclude: true);
                }

                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (!string.IsNullOrWhiteSpace(home))
                {
                    ScanChildren(Path.Combine(home, "Downloads"), true,
                                 "dosyaktar", "programs", "mobile devices");
                    ScanChildren(Path.Combine(home, "Desktop"), true);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Erişilemeyen bir kök taramayı bitirmez; bulunanlar döner.
            }

            return results;
        }

        /// <summary>Seçilen klasörün kendisi oyun kökü mü?</summary>
        public static DetectedGame? DetectRoot(string folder)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return null;

                var info = new DirectoryInfo(folder);
                if (!info.Exists || IsReparse(info)) return null;

                var entries = info.EnumerateFileSystemInfos().ToArray();
                return Detect(folder, entries);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Seçilen klasörün altındaki oyun köklerini bulur ("Klasör ekle").
        /// Klasörün kendisi değerlendirilmez; çağıran önce DetectRoot'a bakar.
        /// </summary>
        public static List<DetectedGame> FindGamesUnder(string folder, int maxDepth = MaxDepth,
                                                        CancellationToken ct = default)
        {
            var results = new List<DetectedGame>();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return results;

            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool topExclude = IsScanAnchor(folder);

            void Visit(string dir, int depth)
            {
                ct.ThrowIfCancellationRequested();

                DirectoryInfo info;
                try
                {
                    info = new DirectoryInfo(dir);
                    if (!info.Exists || IsReparse(info)) return;
                }
                catch { return; }

                if (!visited.Add(Normalize(dir))) return;

                FileSystemInfo[] entries;
                try { entries = info.EnumerateFileSystemInfos().ToArray(); }
                catch { return; }

                var hit = Detect(dir, entries);
                if (hit != null)
                {
                    results.Add(hit);
                    return;
                }

                if (depth >= maxDepth) return;

                foreach (var child in entries.OfType<DirectoryInfo>())
                {
                    if (IsReparse(child)) continue;
                    string low = child.Name.ToLowerInvariant();
                    if (low.StartsWith(".") || low.StartsWith("$") || SkipSubtree.Contains(low)) continue;
                    Visit(child.FullName, depth + 1);
                }
            }

            try
            {
                var info = new DirectoryInfo(folder);
                if (!info.Exists || IsReparse(info)) return results;

                foreach (var child in info.EnumerateFileSystemInfos().OfType<DirectoryInfo>())
                {
                    ct.ThrowIfCancellationRequested();
                    if (IsReparse(child)) continue;

                    string low = child.Name.ToLowerInvariant();
                    if (low.StartsWith(".") || low.StartsWith("$")) continue;
                    if (topExclude && TopExclude.Contains(low)) continue;
                    if (SkipSubtree.Contains(low)) continue;

                    Visit(child.FullName, 0);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch { }

            return results;
        }

        /// <summary>Klasördeki en büyük kullanılabilir .exe'yi döndürür.</summary>
        public static string? FindBestExe(string folder)
        {
            try
            {
                var info = new DirectoryInfo(folder);
                if (!info.Exists || IsReparse(info)) return null;
                return BestExe(info.EnumerateFileSystemInfos().ToArray());
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Klasör/exe adını okunur oyun adına çevirir: sürüm etiketleri ve
        /// dağıtım son ekleri atılır, alt çizgiler boşluğa döner.
        /// </summary>
        public static string CleanName(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";

            string s = raw.Trim().Replace('_', ' ');

            // .v1.2.3 / Build.123 / -OFME / -P2P gibi sürüm ve dağıtım etiketleri
            s = Regex.Replace(s,
                @"(?:[\s.\-]+(?:v\d[\d.]*|Build[.\s_-]?\d[\w.-]*|OFME|P2P))+.*$",
                "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Trim();

            // "... Windows" / "-Windows" / "_Windows" son eki
            s = Regex.Replace(s, @"(?<=\S)[\s.\-]+Windows$", "",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            s = s.Trim(' ', '.', '-', '_');
            if (s.Length == 0) return "";

            // Noktalı adlar: "Age.of.History.3" → "Age of History 3";
            // "R.E.P.O" gibi tek harfli kısaltmalar korunur.
            if (s.Contains('.') && !Regex.IsMatch(s, @"^(?:[A-Za-z]\.)+[A-Za-z]?$"))
                s = s.Replace('.', ' ');

            s = Regex.Replace(s, @"\s+", " ").Trim();
            if (s.Length == 0) return "";

            if (s.Any(char.IsLetter) && s == s.ToLowerInvariant())
                s = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s);

            // Boşluksuz CamelCase: StickFightTheGame → Stick Fight The Game
            if (!s.Contains(' '))
            {
                s = Regex.Replace(s, @"(?<=[a-z0-9])(?=[A-Z])", " ");
                s = Regex.Replace(s, @"(?<=[A-Z])(?=[A-Z][a-z])", " ");
                s = Regex.Replace(s, @"\s+", " ").Trim();
            }

            return s;
        }

        // ── algılama ─────────────────────────────────────────────────────

        private static DetectedGame? Detect(string dir, FileSystemInfo[] entries)
        {
            var files = entries.OfType<FileInfo>().Where(f => !IsReparse(f)).ToList();
            var dirs  = entries.OfType<DirectoryInfo>().Where(d => !IsReparse(d)).ToList();

            bool HasFile(string name) =>
                files.Any(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

            // Unity: UnityPlayer.dll + exe, ya da *_Data klasörü + exe
            if (HasFile("UnityPlayer.dll"))
            {
                string? exe = BestExe(entries);
                if (exe != null) return Make(dir, exe, "unity");
            }
            if (dirs.Any(d => d.Name.EndsWith("_Data", StringComparison.OrdinalIgnoreCase)))
            {
                string? exe = BestExe(entries);
                if (exe != null) return Make(dir, exe, "unity-data");
            }

            // Godot: *.pck + exe
            if (files.Any(f => f.Name.EndsWith(".pck", StringComparison.OrdinalIgnoreCase)))
            {
                string? exe = BestExe(entries);
                if (exe != null) return Make(dir, exe, "godot");
            }

            // Java: game.jar (kök ya da game\game.jar) + bat başlatıcı
            bool hasJar = HasFile("game.jar");
            if (!hasJar)
            {
                var gameDir = dirs.FirstOrDefault(d =>
                    d.Name.Equals("game", StringComparison.OrdinalIgnoreCase));
                if (gameDir != null && SafeFileExists(Path.Combine(gameDir.FullName, "game.jar")))
                    hasJar = true;
            }
            if (hasJar)
            {
                var bats = files.Where(f => f.Name.EndsWith(".bat", StringComparison.OrdinalIgnoreCase))
                                .ToList();
                if (bats.Count > 0)
                {
                    var bat = bats.FirstOrDefault(b => b.Name.Contains("launcher", StringComparison.OrdinalIgnoreCase))
                              ?? bats.FirstOrDefault(b => b.Name.Contains("start", StringComparison.OrdinalIgnoreCase))
                              ?? bats[0];
                    return Make(dir, bat.FullName, "java");
                }
            }

            // UWP / paketlenmiş uygulama: AppxManifest.xml + exe
            if (HasFile("AppxManifest.xml"))
            {
                string? exe = BestExe(entries);
                if (exe != null) return Make(dir, exe, "uwp");
            }

            // Unreal: Binaries\Win64\*-Win64-Shipping.exe
            string? shipping = ShipExe(Path.Combine(dir, "Binaries", "Win64"));
            if (shipping != null)
            {
                string exe = BestExe(entries) ?? shipping;
                return Make(dir, exe, "ue");
            }

            // Unreal: Engine + <Oyun>\Binaries\Win64\*-Win64-Shipping.exe
            if (dirs.Any(d => d.Name.Equals("Engine", StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var child in dirs)
                {
                    if (child.Name.Equals("Engine", StringComparison.OrdinalIgnoreCase)
                        || child.Name.Equals("Content", StringComparison.OrdinalIgnoreCase)) continue;

                    string? ship = ShipExe(Path.Combine(child.FullName, "Binaries", "Win64"));
                    if (ship == null) continue;

                    string exe = BestExe(entries) ?? ship;
                    return Make(dir, exe, "ue");
                }
            }

            return null;
        }

        private static DetectedGame Make(string dir, string? exe, string kind)
        {
            string folder = Path.GetFileName(dir.TrimEnd('\\', '/'));
            string name = CleanName(folder);
            if (string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(exe))
                name = CleanName(Path.GetFileNameWithoutExtension(exe));
            if (string.IsNullOrWhiteSpace(name)) name = folder;
            return new DetectedGame(name, dir, exe, kind);
        }

        private static string? BestExe(FileSystemInfo[] entries)
        {
            FileInfo? best = null;
            long bestLength = -1;

            foreach (var file in entries.OfType<FileInfo>())
            {
                if (IsReparse(file) || !IsUsableExeName(file.Name)) continue;

                long length = 0;
                try { length = file.Length; } catch { }

                if (length > bestLength)
                {
                    best = file;
                    bestLength = length;
                }
            }

            return best?.FullName;
        }

        private static bool IsUsableExeName(string fileName)
        {
            return fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                && !fileName.EndsWith(".console.exe", StringComparison.OrdinalIgnoreCase)
                && !JunkExe.IsMatch(fileName);
        }

        private static string? ShipExe(string win64Dir)
        {
            try
            {
                var info = new DirectoryInfo(win64Dir);
                if (!info.Exists || IsReparse(info)) return null;

                foreach (var file in info.EnumerateFiles("*-Win64-Shipping.exe"))
                {
                    if (!IsReparse(file)) return file.FullName;
                }
            }
            catch { }

            return null;
        }

        private static bool SafeFileExists(string path)
        {
            try { return File.Exists(path); }
            catch { return false; }
        }

        private static bool IsReparse(FileSystemInfo info)
        {
            try { return (info.Attributes & FileAttributes.ReparsePoint) != 0; }
            catch { return true; }
        }

        private static bool IsScanAnchor(string folder)
        {
            try
            {
                string full = Path.GetFullPath(folder).TrimEnd('\\', '/');
                string root = Path.GetPathRoot(full)?.TrimEnd('\\', '/') ?? "";
                if (full.Equals(root, StringComparison.OrdinalIgnoreCase)) return true;

                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (!string.IsNullOrWhiteSpace(home))
                {
                    string downloads = Path.Combine(home, "Downloads");
                    string desktop   = Path.Combine(home, "Desktop");
                    if (full.Equals(downloads, StringComparison.OrdinalIgnoreCase)
                        || full.Equals(desktop, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch { }

            return false;
        }

        private static string Normalize(string path)
        {
            try { return Path.GetFullPath(path).TrimEnd('\\', '/'); }
            catch { return path; }
        }

        private static IEnumerable<string> FixedDriveRoots()
        {
            DriveInfo[] drives;
            try { drives = DriveInfo.GetDrives(); }
            catch { yield break; }

            foreach (var drive in drives)
            {
                bool fixedType = false, ready = false;
                try
                {
                    fixedType = drive.DriveType == DriveType.Fixed;
                    if (fixedType) ready = drive.IsReady;
                }
                catch { }

                if (fixedType && ready) yield return drive.RootDirectory.FullName;
            }
        }
    }
}
