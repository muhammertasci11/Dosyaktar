using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dosyaktar.Localization;

namespace Dosyaktar.Services
{
    // ═══════════════════════════════════════════════════════════════════════
    //  Oyun paketi — alıcı tarafın oyunu tanıması için gereken her şey
    // ═══════════════════════════════════════════════════════════════════════
    public sealed class GameTransferMeta
    {
        public string Format      { get; set; } = "dosyaktar.game/1";
        public string Name        { get; set; } = "";
        public string Provider    { get; set; } = "folder";
        public string? AppId      { get; set; }
        public string InstallDir  { get; set; } = "";
        public long   TotalBytes  { get; set; }
        public DateTime SentUtc   { get; set; } = DateTime.UtcNow;

        public SteamPart? Steam   { get; set; }
        public EpicPart?  Epic    { get; set; }

        public sealed class SteamPart
        {
            public string AcfName { get; set; } = "";
            public string Acf     { get; set; } = "";
        }

        public sealed class EpicPart
        {
            public string ManifestName { get; set; } = "";
            public string Json         { get; set; } = "";
        }
    }

    public sealed record GameInstallResult(
        bool   Registered,
        string Message,
        string? TargetPath = null);

    // ═══════════════════════════════════════════════════════════════════════
    //  Gönderim + alıcı taraf kurulum
    // ═══════════════════════════════════════════════════════════════════════
    public static class GameTransferService
    {
        /// <summary>Paket içinde taşınan meta dosyasının göreli yolu.</summary>
        public const string MetaRelPath = "__dosyaktar/game.json";

        // ── gönderim ──────────────────────────────────────────────────────
        public static async Task<TransferResult> SendAsync(
            FileTransferService sender,
            GameEntry game,
            string receiverIp,
            int port,
            long sizeHint = 0)
        {
            if (!Directory.Exists(game.InstallPath))
                return new TransferResult(false, Loc.S("Oyun klasörü bulunamadı."));

            var meta = BuildMeta(game, sizeHint);
            string tempDir = Path.Combine(Path.GetTempPath(), "dosyaktar");
            Directory.CreateDirectory(tempDir);
            string tempFile = Path.Combine(tempDir, $"game-{Guid.NewGuid():N}.json");

            try
            {
                File.WriteAllText(tempFile, JsonSerializer.Serialize(meta,
                    new JsonSerializerOptions { WriteIndented = false }));

                long metaSize = new FileInfo(tempFile).Length;
                var extra = new List<(string path, string relName, long size)>
                {
                    (tempFile, MetaRelPath, metaSize)
                };

                return await sender.SendPackageAsync(
                    game.InstallPath, extra, receiverIp, port);
            }
            finally
            {
                try { File.Delete(tempFile); } catch { }
            }
        }

        public static GameTransferMeta BuildMeta(GameEntry game, long sizeHint = 0)
        {
            var meta = new GameTransferMeta
            {
                Name       = game.Name,
                Provider   = game.ProviderId,
                AppId      = game.AppId,
                InstallDir = game.FolderName,
                TotalBytes = sizeHint > 0 ? sizeHint : game.SizeBytes
            };

            if (game.Provider == GameProvider.Steam && game.ManifestPath != null
                && File.Exists(game.ManifestPath))
            {
                meta.Steam = new GameTransferMeta.SteamPart
                {
                    AcfName = Path.GetFileName(game.ManifestPath),
                    Acf     = File.ReadAllText(game.ManifestPath)
                };
            }

            if (game.Provider == GameProvider.Epic && game.ManifestPath != null
                && File.Exists(game.ManifestPath))
            {
                meta.Epic = new GameTransferMeta.EpicPart
                {
                    ManifestName = Path.GetFileName(game.ManifestPath),
                    Json         = File.ReadAllText(game.ManifestPath)
                };
            }

            return meta;
        }

        // ── alıcı taraf ───────────────────────────────────────────────────
        /// <summary>
        /// İndirme klasöründe bir oyun paketi varsa onu işler: Steam oyununu
        /// kütüphaneye yerleştirip manifestini yazar, Epic manifestini günceller.
        /// Paket yoksa null döner (normal dosya aktarımı).
        /// </summary>
        public static GameInstallResult? TryFinalize(string receivedDir)
        {
            var meta = ReadMeta(receivedDir);
            if (meta == null) return null;

            return Install(receivedDir, keepMetaOnFailure: false);
        }

        /// <summary>Paketi tanır; kurmaz, meta dosyasını silmez.</summary>
        public static GameTransferMeta? ReadMeta(string receivedDir)
        {
            string metaPath = Path.Combine(receivedDir, MetaRelPath.Replace('/', '\\'));
            if (!File.Exists(metaPath)) return null;

            try
            {
                return JsonSerializer.Deserialize<GameTransferMeta>(File.ReadAllText(metaPath));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Gelen paketin metasını kalıcı kayda taşımak için metne çevirir.</summary>
        public static string SerializeMeta(GameTransferMeta meta)
            => JsonSerializer.Serialize(meta);

        /// <summary>
        /// Gelen oyun paketini platforma kurar. <paramref name="keepMetaOnFailure"/>
        /// true iken başarısız kurulum paketi tanınır bırakır: kullanıcı "Kur"a
        /// yeniden basabilir.
        /// </summary>
        public static GameInstallResult Install(string receivedDir, bool keepMetaOnFailure = false)
            => Install(receivedDir, null, keepMetaOnFailure);

        /// <summary>
        /// Gelen oyun paketini platforma kurar. <paramref name="metaJson"/>, paket
        /// alındığı anda yakalanan metadır: aynı indirme klasörüne sırayla gelen
        /// oyunlarda kök game.json sonraki paketle ezilse bile kurulum doğru
        /// oyunu tanır.
        /// </summary>
        public static GameInstallResult Install(string receivedDir, string? metaJson, bool keepMetaOnFailure = false)
        {
            var meta = ParseMeta(metaJson) ?? ReadMeta(receivedDir);

            if (meta == null)
            {
                if (!keepMetaOnFailure) CleanupMeta(receivedDir);
                return new GameInstallResult(false, Loc.S("Oyun bilgisi okunamadı; dosyalar klasörde kaldı."));
            }

            string staging = Path.Combine(receivedDir, meta.InstallDir);
            if (!Directory.Exists(staging))
            {
                if (!keepMetaOnFailure) CleanupMeta(receivedDir, meta);
                return new GameInstallResult(false,
                    Loc.F("Oyun klasörü beklenen yerde değil: {0}. Dosyalar indirme klasöründe: {1}",
                           staging, receivedDir));
            }

            // Boş paket "kuruldu" sayılmaz: hedefte içi boş bir klasör bırakıp
            // oyunu kütüphaneye eklemek, kullanıcıya kayıp bir kurulum gösterir.
            if (!HasFiles(staging))
            {
                if (!keepMetaOnFailure) CleanupMeta(receivedDir, meta);
                return new GameInstallResult(false,
                    Loc.F("{0} klasörü boş geldi: {1}. Dosyalar indirme klasöründe: {2}",
                           meta.Name, staging, receivedDir));
            }

            try
            {
                var result = meta.Provider switch
                {
                    "steam" => FinalizeSteam(meta, staging, receivedDir),
                    "epic"  => FinalizeEpic(meta, staging),
                    _       => RegisterFolder(meta, staging)
                };

                if (result.Registered || !keepMetaOnFailure)
                    CleanupMeta(receivedDir, meta);

                return result;
            }
            catch (Exception ex)
            {
                if (!keepMetaOnFailure) CleanupMeta(receivedDir, meta);

                return new GameInstallResult(false,
                    Loc.F("{0} taşınamadı: {1}. Dosyalar: {2}", meta.Name, ex.Message, staging));
            }
        }

        private static GameTransferMeta? ParseMeta(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            try
            {
                return JsonSerializer.Deserialize<GameTransferMeta>(json);
            }
            catch
            {
                return null;
            }
        }

        // ── Steam ─────────────────────────────────────────────────────────
        private static GameInstallResult FinalizeSteam(
            GameTransferMeta meta, string staging, string receivedDir)
        {
            if (meta.Steam == null || string.IsNullOrWhiteSpace(meta.Steam.Acf))
                return new GameInstallResult(false,
                    Loc.F("{0} Steam manifesti olmadan geldi; klasör olarak kaldı: {1}", meta.Name, staging));

            string? steamRoot = PlatformScanner.GetSteamPath();
            if (steamRoot == null || !Directory.Exists(steamRoot))
                return new GameInstallResult(false,
                    Loc.S("Bu bilgisayarda Steam bulunamadı. Oyun klasörü indirme klasöründe: ") + staging);

            var libraries = PlatformScanner.GetSteamLibraryPaths(steamRoot)
                .Where(Directory.Exists)
                .ToList();
            if (libraries.Count == 0) libraries.Add(steamRoot);

            // 1) Oyun başka bir kütüphanede kurulu mu? Dosyası olan klasör
            //    kurulu sayılır: paket yeniden yazılmaz, kayıt temizlenir.
            //    Dosyası olmayan (boş) klasör ise Steam'ın yarım bıraktığı
            //    bir kalıntıdır; indirilen paket oraya tamamlanır.
            string? repairLibrary = null;
            foreach (string lib in libraries)
            {
                string libApps = Path.Combine(lib, "steamapps");
                string libAcf = Path.Combine(libApps, meta.Steam.AcfName);
                if (!File.Exists(libAcf)) continue;

                var installed = SteamManifest.Parse(libAcf);
                if (installed == null) continue;

                string existing = Path.Combine(libApps, "common",
                    string.IsNullOrWhiteSpace(installed.InstallDir)
                        ? meta.InstallDir
                        : installed.InstallDir);

                if (HasFiles(existing))
                    return new GameInstallResult(true,
                        Loc.F("{0} zaten kurulu: {1}. İndirilen kopya silinmedi: {2}",
                               meta.Name, existing, staging), existing);

                repairLibrary ??= lib;
            }

            string stagingDrive = Path.GetPathRoot(Path.GetFullPath(staging)) ?? "C:\\";

            string library = repairLibrary ?? libraries
                .OrderByDescending(lib => string.Equals(
                    Path.GetPathRoot(lib), stagingDrive, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(FreeSpace)
                .First();

            string common = Path.Combine(library, "steamapps", "common");
            Directory.CreateDirectory(common);

            string target = Path.Combine(common, meta.InstallDir);
            bool merged = Directory.Exists(target);

            if (merged)
            {
                // Hedef klasör var: boş ya da eksik bırakılmış olabilir.
                // Paketten eksik dosyaları ekle, var olan dosyalara dokunma.
                var (copied, skipped) = MergeDirectory(staging, target);

                if (copied == 0 && skipped == 0)
                    return new GameInstallResult(false,
                        Loc.F("{0} klasörü boş: {1}. Dosyalar indirme klasöründe: {2}",
                               meta.Name, target, staging));

                // Her dosya yerine konduysa indirilen kopya gereksizdir;
                // korunan (atlanan) dosya varsa kopya yerinde bırakılır.
                if (skipped == 0)
                {
                    try { Directory.Delete(staging, recursive: true); } catch { }
                }
            }
            else
            {
                MoveDirectory(staging, target);
            }

            // manifesti kütüphaneye yaz
            string apps = Path.Combine(library, "steamapps");
            Directory.CreateDirectory(apps);
            string acfPath = Path.Combine(apps, meta.Steam.AcfName);
            File.WriteAllText(acfPath,
                RewriteAcf(meta.Steam.Acf, library, GameLibraryService.MeasureFolder(target), meta.InstallDir),
                new UTF8Encoding(false));

            if (merged)
            {
                string kept = Directory.Exists(staging)
                    ? " " + Loc.F("Aynı adlı dosyalar korundu; indirilen kopya: {0}", staging)
                    : "";
                return new GameInstallResult(true,
                    Loc.F("{0} mevcut klasörde tamamlandı: {1}.{2}", meta.Name, target, kept), target);
            }

            return new GameInstallResult(true,
                Loc.F("{0} Steam kütüphanesine eklendi: {1}", meta.Name, target), target);
        }

        private static bool HasFiles(string folder)
        {
            try
            {
                return Directory.Exists(folder)
                    && Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Any();
            }
            catch { return false; }
        }

        private static long FreeSpace(string path)
        {
            try { return new DriveInfo(Path.GetPathRoot(path)!).AvailableFreeSpace; }
            catch { return 0; }
        }

        /// <summary>
        /// ACF metnindeki yol, klasör adı, boyut ve durum alanlarını hedef
        /// kütüphaneye göre yeniden yazar. Diğer tüm alanlar (appid, name,
        /// buildid) korunur.
        /// </summary>
        internal static string RewriteAcf(string acf, string libraryPath, long sizeBytes,
                                          string? installDir = null)
        {
            string escaped = libraryPath.Replace("\\", "\\\\");
            var output = new List<string>();

            // SharedDepots bir bloktur: yalnızca anahtar satırını atmak,
            // geride sahipsiz süslü parantezler bırakır ve ACF bozulur.
            int dropDepth = 0;
            bool dropBlock = false;

            foreach (var raw in acf.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = raw.TrimStart();

                if (dropDepth > 0)
                {
                    if (trimmed.StartsWith("{")) dropDepth++;
                    else if (trimmed.StartsWith("}")) dropDepth--;
                    continue;
                }

                if (dropBlock)
                {
                    if (trimmed.StartsWith("{"))
                    {
                        dropDepth = 1;
                        dropBlock = false;
                    }
                    continue;
                }

                int tab = raw.Length - trimmed.Length;
                string indent = raw[..tab];

                if (trimmed.StartsWith("\"SharedDepots\"", StringComparison.OrdinalIgnoreCase))
                {
                    dropBlock = true;
                }
                else if (trimmed.StartsWith("\"Path\"", StringComparison.OrdinalIgnoreCase))
                {
                    output.Add($"{indent}\"Path\"\t\t\"{escaped}\"");
                }
                else if (installDir != null
                      && trimmed.StartsWith("\"installdir\"", StringComparison.OrdinalIgnoreCase))
                {
                    output.Add($"{indent}\"installdir\"\t\t\"{installDir}\"");
                }
                else if (trimmed.StartsWith("\"SizeOnDisk\"", StringComparison.OrdinalIgnoreCase))
                {
                    output.Add($"{indent}\"SizeOnDisk\"\t\t\"{sizeBytes}\"");
                }
                else if (trimmed.StartsWith("\"StateFlags\"", StringComparison.OrdinalIgnoreCase))
                {
                    output.Add($"{indent}\"StateFlags\"\t\t\"4\"");
                }
                else if (trimmed.StartsWith("\"StagingPath\"", StringComparison.OrdinalIgnoreCase)
                      || trimmed.StartsWith("\"ContentStatsPath\"", StringComparison.OrdinalIgnoreCase))
                {
                    // taşınan oyun için geçersiz alanlar
                }
                else
                {
                    output.Add(raw);
                }
            }

            string result = string.Join("\n", output);
            if (!result.EndsWith("\n")) result += "\n";
            return result;
        }

        // ── Steam dışı / Epic dışı ────────────────────────────────────────
        /// <summary>
        /// Launcher'ı olmayan oyunları (GOG, Battle.net, özel klasör) kütüphaneye
        /// kaydeder: oyunlar sekmesinde görünür ve tek tıkla başlatılabilir.
        /// </summary>
        private static GameInstallResult RegisterFolder(GameTransferMeta meta, string staging)
        {
            try
            {
                var rows = CustomGameStore.Load();
                if (!rows.Any(r => string.Equals(r.Path, staging, StringComparison.OrdinalIgnoreCase)))
                {
                    rows.Add((string.IsNullOrWhiteSpace(meta.Name)
                        ? Path.GetFileName(staging)
                        : meta.Name, staging));
                    CustomGameStore.Save(rows);
                }

                return new GameInstallResult(true,
                    Loc.F("{0} oyun kütüphanesine eklendi: {1}", meta.Name, staging), staging);
            }
            catch (Exception ex)
            {
                return new GameInstallResult(false,
                    Loc.F("{0} kütüphaneye eklenemedi: {1}. Klasör: {2}", meta.Name, ex.Message, staging));
            }
        }

        // ── Epic ──────────────────────────────────────────────────────────
        private static GameInstallResult FinalizeEpic(GameTransferMeta meta, string staging)
        {
            if (meta.Epic == null || string.IsNullOrWhiteSpace(meta.Epic.Json))
                return new GameInstallResult(false,
                    Loc.F("{0} Epic manifesti olmadan geldi; klasör olarak kaldı: {1}", meta.Name, staging));

            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Epic", "EpicGamesLauncher", "Data", "Manifests");

            if (!Directory.Exists(dir))
                return new GameInstallResult(false,
                    Loc.S("Epic Games Launcher bu bilgisayarda yok. Oyun klasörü: ") + staging);

            try
            {
                using var doc = JsonDocument.Parse(meta.Epic.Json);
                var root = doc.RootElement;
                var values = new Dictionary<string, object?>();

                foreach (var prop in root.EnumerateObject())
                {
                    values[prop.Name] = prop.Name switch
                    {
                        "InstallLocation"      => staging,
                        "bIsIncompleteInstall" => false,
                        "StagingLocation"      => "",
                        _ => prop.Value.ValueKind switch
                        {
                            JsonValueKind.String => prop.Value.GetString(),
                            JsonValueKind.Number => prop.Value.TryGetInt64(out var l) ? l : prop.Value.GetDouble(),
                            JsonValueKind.True   => true,
                            JsonValueKind.False  => false,
                            _ => null
                        }
                    };
                }

                string outPath = Path.Combine(dir, meta.Epic.ManifestName);
                File.WriteAllText(outPath,
                    JsonSerializer.Serialize(values,
                        new JsonSerializerOptions { WriteIndented = true }),
                    new UTF8Encoding(false));

                return new GameInstallResult(true,
                    Loc.F("{0} Epic kütüphanesine kaydedildi. Launcher'da 'Doğrula' demen gerekebilir.", meta.Name),
                    staging);
            }
            catch (Exception ex)
            {
                return new GameInstallResult(false,
                    Loc.F("{0} Epic'e kaydedilemedi: {1}. Klasör: {2}", meta.Name, ex.Message, staging));
            }
        }

        // ── yardımcılar ───────────────────────────────────────────────────
        private static void CleanupMeta(string receivedDir, GameTransferMeta? meta = null)
        {
            // Aynı indirme klasörüne sırayla gelen oyunlarda kök game.json
            // sonraki pakete ait olabilir; başka oyunun metasını silme.
            if (meta != null)
            {
                var current = ReadMeta(receivedDir);
                if (current != null
                    && !(string.Equals(current.Name, meta.Name, StringComparison.Ordinal)
                         && string.Equals(current.InstallDir, meta.InstallDir, StringComparison.OrdinalIgnoreCase)))
                    return;
            }

            try
            {
                string dir = Path.Combine(receivedDir, "__dosyaktar");
                if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            }
            catch { }
        }

        /// <summary>Aynı sürücüde anında taşır; farklı sürücüde kopyalayıp kaynağı siler.</summary>
        internal static void MoveDirectory(string source, string target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);

            string srcRoot = Path.GetPathRoot(Path.GetFullPath(source)) ?? "";
            string dstRoot = Path.GetPathRoot(Path.GetFullPath(target)) ?? "";

            if (string.Equals(srcRoot, dstRoot, StringComparison.OrdinalIgnoreCase))
            {
                Directory.Move(source, target);
                return;
            }

            CopyDirectory(source, target);
            try { Directory.Delete(source, recursive: true); } catch { }
        }

        private static void CopyDirectory(string source, string target)
        {
            Directory.CreateDirectory(target);

            foreach (var dir in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(source, dir);
                Directory.CreateDirectory(Path.Combine(target, rel));
            }

            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(source, file);
                string dst = Path.Combine(target, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                File.Copy(file, dst, overwrite: false);
            }
        }

        /// <summary>
        /// Paketi var olan bir klasöre tamamlar: eksik dosyaları ekler, aynı
        /// adlı dosyaları korur. Dönen sayaçlar kaç dosyanın eklendiğini ve
        /// kaçının zaten yerinde olduğunu söyler.
        /// </summary>
        internal static (int copied, int skipped) MergeDirectory(string source, string target)
        {
            Directory.CreateDirectory(target);

            int copied = 0, skipped = 0;

            foreach (var dir in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(source, dir);
                Directory.CreateDirectory(Path.Combine(target, rel));
            }

            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                string dst = Path.Combine(target, Path.GetRelativePath(source, file));
                if (File.Exists(dst))
                {
                    skipped++;
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                File.Copy(file, dst, overwrite: false);
                copied++;
            }

            return (copied, skipped);
        }
    }
}
