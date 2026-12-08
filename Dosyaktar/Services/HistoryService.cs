using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Dosyaktar.Localization;

namespace Dosyaktar.Services
{
    public enum HistoryDirection { Sent, Received }

    public enum HistoryKind { File, Folder, Game, Video, Pdf, Image, Audio, Archive }

    public sealed class HistoryEntry : INotifyPropertyChanged
    {
        public string          Title     { get; set; } = "";
        public string          Detail    { get; set; } = "";
        public string          Path      { get; set; } = "";
        public HistoryDirection Direction { get; set; } = HistoryDirection.Sent;
        public DateTime        When      { get; set; } = DateTime.Now;
        public bool            Success   { get; set; } = true;

        /// <summary>Number of files when <see cref="Title"/> is the "{0} dosya" key; 0 otherwise.</summary>
        public int TitleCount { get; set; }

        /// <summary>Other side of the transfer (hostname). Empty on records written before 2.5.</summary>
        public string Peer { get; set; } = "";

        /// <summary>What travelled: file, folder, game, video… Old records default to file.</summary>
        public HistoryKind Kind { get; set; } = HistoryKind.File;

        /// <summary>Absolute cover image path for games; empty for everything else.</summary>
        public string CoverPath { get; set; } = "";

        [JsonIgnore] public string KindIcon => Kind switch
        {
            HistoryKind.Game    => "\uE7FC",
            HistoryKind.Folder  => "\uE8B7",
            HistoryKind.Video   => "\uE714",
            HistoryKind.Pdf     => "\uEA90",
            HistoryKind.Image   => "\uEB9F",
            HistoryKind.Audio   => "\uE8D6",
            HistoryKind.Archive => "\uF012",
            _                   => "\uE8A5"
        };

        [JsonIgnore] public string PeerText => Peer ?? "";
        [JsonIgnore] public bool   HasPeer  => !string.IsNullOrWhiteSpace(Peer);

        private ImageSource? _cover;
        private bool _coverLoaded;

        [JsonIgnore]
        public ImageSource? Cover
        {
            get
            {
                if (!_coverLoaded)
                {
                    _coverLoaded = true;
                    _cover = DecodeCover(CoverPath);
                }
                return _cover;
            }
        }

        [JsonIgnore] public bool HasCover => Cover != null;

        /// <summary>
        /// The title is stored as the Turkish source text, so a record written in one
        /// language reads correctly in every other. Names of files and games pass
        /// through unchanged because they have no translation entry.
        /// </summary>
        public string TitleText => TitleCount > 0 ? Loc.F(Title, TitleCount) : Loc.S(Title);

        /// <summary>Detail is usually a path, which passes through untouched; legacy
        /// error strings written before localization still get translated.</summary>
        public string DetailText => Loc.S(Detail);

        public string WhenText => When.Date == DateTime.Today
            ? When.ToString("HH:mm", Loc.Culture)
            : When.ToString("dd MMM · HH:mm", Loc.Culture);

        public event PropertyChangedEventHandler? PropertyChanged;

        private void Raise([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // ── kapak çözümü ──────────────────────────────────────────────────
        private static readonly Dictionary<string, ImageSource?> CoverCache =
            new(StringComparer.OrdinalIgnoreCase);
        private static readonly object CoverGate = new();

        internal static ImageSource? DecodeCover(string? path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;

            lock (CoverGate)
            {
                if (CoverCache.TryGetValue(path, out var cached)) return cached;
            }

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                bmp.DecodePixelWidth = 96;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();

                lock (CoverGate) CoverCache[path] = bmp;
                return bmp;
            }
            catch
            {
                lock (CoverGate) CoverCache[path] = null;
                return null;
            }
        }

        // ── tür sınıflandırma ─────────────────────────────────────────────
        public static HistoryKind Classify(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return HistoryKind.File;
            if (Directory.Exists(path)) return HistoryKind.Folder;

            string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
            return ext switch
            {
                ".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" or ".webm" or ".m4v"
                    => HistoryKind.Video,
                ".pdf" => HistoryKind.Pdf,
                ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp" or ".tif" or ".tiff"
                    => HistoryKind.Image,
                ".mp3" or ".wav" or ".flac" or ".ogg" or ".m4a" or ".aac" or ".wma"
                    => HistoryKind.Audio,
                ".zip" or ".rar" or ".7z" or ".tar" or ".gz" or ".bz2" or ".xz" or ".iso"
                    => HistoryKind.Archive,
                _ => HistoryKind.File
            };
        }
    }

    public static class HistoryService
    {
        private const int MaxEntries = 250;

        private static readonly string _dir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Dosyaktar");

        private static readonly string _path = Path.Combine(_dir, "history.json");

        private static readonly JsonSerializerOptions _opts = new() { WriteIndented = true };

        private static List<HistoryEntry>? _cache;

        public static IReadOnlyList<HistoryEntry> Load()
        {
            if (_cache != null) return _cache;

            try
            {
                if (!File.Exists(_path))
                {
                    _cache = new List<HistoryEntry>();
                    return _cache;
                }

                _cache = JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(_path), _opts)
                         ?? new List<HistoryEntry>();
            }
            catch
            {
                _cache = new List<HistoryEntry>();
            }

            return _cache;
        }

        public static void Add(HistoryEntry entry)
        {
            var list = Load().ToList();
            list.Insert(0, entry);

            if (list.Count > MaxEntries) list.RemoveRange(MaxEntries, list.Count - MaxEntries);

            _cache = list;
            Save();
        }

        public static void Clear()
        {
            _cache = new List<HistoryEntry>();
            Save();
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(_dir);
                File.WriteAllText(_path, JsonSerializer.Serialize(_cache ?? new List<HistoryEntry>(), _opts));
            }
            catch { }
        }
    }
}
