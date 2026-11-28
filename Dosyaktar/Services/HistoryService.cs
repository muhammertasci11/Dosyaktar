using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Dosyaktar.Localization;

namespace Dosyaktar.Services
{
    public enum HistoryDirection { Sent, Received }

    public sealed class HistoryEntry
    {
        public string          Title     { get; set; } = "";
        public string          Detail    { get; set; } = "";
        public string          Path      { get; set; } = "";
        public HistoryDirection Direction { get; set; } = HistoryDirection.Sent;
        public DateTime        When      { get; set; } = DateTime.Now;
        public bool            Success   { get; set; } = true;

        /// <summary>Number of files when <see cref="Title"/> is the "{0} dosya" key; 0 otherwise.</summary>
        public int TitleCount { get; set; }

        public string Icon => Direction == HistoryDirection.Sent ? "\uE898" : "\uE896";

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
