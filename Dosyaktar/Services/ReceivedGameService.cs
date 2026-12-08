using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dosyaktar.Localization;

namespace Dosyaktar.Services
{
    // ═══════════════════════════════════════════════════════════════════════
    //  Gelen oyun — indirildi ama henüz platforma kurulmadı
    // ═══════════════════════════════════════════════════════════════════════
    public sealed class PendingGame
    {
        public string   Name       { get; set; } = "";
        public string   Provider   { get; set; } = "folder";
        public string?  AppId      { get; set; }
        public string   Dir        { get; set; } = "";   // paketin indirildiği klasör
        public string   InstallDir { get; set; } = "";   // paket içindeki oyun klasörü
        public string   MetaJson   { get; set; } = "";   // paketin game.json içeriği
        public long     Bytes      { get; set; }
        public string   Peer       { get; set; } = "";
        public DateTime When       { get; set; } = DateTime.Now;
        public string   CoverPath  { get; set; } = "";

        public string ProviderName => GameProviderInfo.Name(GameProviderInfo.Parse(Provider));

        public string SizeText => Bytes > 0 ? FileTransferService.FormatSize(Bytes) : "";

        public string StagingPath => string.IsNullOrWhiteSpace(InstallDir)
            ? Dir
            : Path.Combine(Dir, InstallDir);

        /// <summary>Kartın alt satırı: sağlayıcı · boyut · gönderen.</summary>
        public string InfoText => string.Join(" · ",
            new[] { ProviderName, SizeText, Peer }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

        private System.Windows.Media.ImageSource? _cover;
        private bool _coverLoaded;

        [JsonIgnore]
        public System.Windows.Media.ImageSource? Cover
        {
            get
            {
                if (!_coverLoaded)
                {
                    _coverLoaded = true;
                    _cover = HistoryEntry.DecodeCover(CoverPath);
                }
                return _cover;
            }
        }
    }

    /// <summary>
    /// Gelen oyunlar kalıcıdır: uygulama kapansa da oyunlar sekmesindeki
    /// "Kur" düğmesi kaybolmaz. Kayıt yalnızca kurulum başarılı olunca silinir.
    /// </summary>
    public static class ReceivedGameService
    {
        private static readonly string _dir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Dosyaktar");

        private static readonly string _path = Path.Combine(_dir, "incoming.json");
        private static readonly JsonSerializerOptions _opts = new() { WriteIndented = true };

        private static List<PendingGame>? _cache;

        public static IReadOnlyList<PendingGame> Load()
        {
            if (_cache != null) return _cache;

            try
            {
                if (!File.Exists(_path))
                {
                    _cache = new List<PendingGame>();
                    return _cache;
                }

                _cache = JsonSerializer.Deserialize<List<PendingGame>>(File.ReadAllText(_path), _opts)
                         ?? new List<PendingGame>();
            }
            catch
            {
                _cache = new List<PendingGame>();
            }

            // Klasörü silinmiş kayıtlar kendiliğinden düşer.
            _cache = _cache
                .Where(p => !string.IsNullOrWhiteSpace(p.Dir) && Directory.Exists(p.Dir))
                .ToList();

            return _cache;
        }

        public static PendingGame Add(PendingGame game)
        {
            string key = game.StagingPath;

            var list = Load()
                .Where(p => !string.Equals(p.StagingPath, key, StringComparison.OrdinalIgnoreCase))
                .ToList();

            list.Insert(0, game);
            _cache = list;
            Save();
            return game;
        }

        public static PendingGame? Find(string stagingPath)
            => Load().FirstOrDefault(p =>
                string.Equals(p.StagingPath, stagingPath, StringComparison.OrdinalIgnoreCase));

        public static void Remove(string stagingPath)
        {
            var list = Load()
                .Where(p => !string.Equals(p.StagingPath, stagingPath, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (list.Count == Load().Count) return;

            _cache = list;
            Save();
        }

        public static void Clear()
        {
            _cache = new List<PendingGame>();
            Save();
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(_dir);
                File.WriteAllText(_path, JsonSerializer.Serialize(_cache ?? new List<PendingGame>(), _opts));
            }
            catch { }
        }
    }
}
