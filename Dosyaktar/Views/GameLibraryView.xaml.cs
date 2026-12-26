using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Dosyaktar.Helpers;
using Dosyaktar.Localization;
using Dosyaktar.Services;

namespace Dosyaktar.Views
{
    /// <summary>
    /// Oyun kütüphanesi sayfası: sağlayıcıları tarar, filtreler, seçilen oyunu
    /// gönderilmek üzere MainWindow'a bildirir.
    /// </summary>
    public partial class GameLibraryView : UserControl
    {
        private readonly GameLibraryService _library = new();
        private readonly List<GameEntry> _all = new();

        private CancellationTokenSource? _scanCts;
        private bool _ready;
        private bool _canSend;
        private bool _sending;
        private bool _refreshPending;
        private int _filteredCount;

        /// <summary>Gönder butonuna basıldığında seçili oyunları taşır.</summary>
        public event EventHandler<IReadOnlyList<GameEntry>>? SendRequested;

        /// <summary>Gelen oyun kartındaki "Kur" düğmesi; kurulumu MainWindow yürütür.</summary>
        public event EventHandler<PendingGame>? InstallRequested;

        public GameLibraryView()
        {
            InitializeComponent();

            _library.Status += OnLibraryStatus;

            Loc.LanguageChanged += (_, _) => Dispatcher.InvokeAsync(() =>
            {
                UpdateSummary();
                UpdateSendEnabled();
                UpdateDetailForSelection();
            });

            TxtSummary.Text = "—";
            TxtWarn.Visibility = Visibility.Collapsed;
            SizeProgress.Visibility = Visibility.Collapsed;
            TxtSizeProgress.Visibility = Visibility.Collapsed;

            _ready = true;
            UpdateDetailForSelection();
            RefreshIncoming();
        }

        /// <summary>
        /// İndirilmiş ama kurulmamış oyunları üst şeritte gösterir. Kayıtlar
        /// kalıcıdır: uygulama kapansa da "Kur" düğmesi burada kalır.
        /// </summary>
        public void RefreshIncoming()
        {
            if (!_ready || IncomingHost == null) return;

            var pending = ReceivedGameService.Load();

            IncomingList.ItemsSource = null;
            IncomingList.ItemsSource = pending;

            IncomingHost.Visibility = pending.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            TxtIncomingCount.Text   = pending.Count.ToString(Loc.Culture);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Dışarıya açık yüzey
        // ═════════════════════════════════════════════════════════════════

        /// <summary>Bağlantı durumuna göre "Gönder" butonunu açar/kapatır.</summary>
        public void SetSendAvailable(bool canSend)
        {
            _canSend = canSend;
            UpdateSendEnabled();
        }

        /// <summary>
        /// Aktarım sürerken Gönder düğmesini kilitler ve ne olduğunu yazar;
        /// basıldığında sessiz kalan bir düğme bırakmaz.
        /// </summary>
        public void SetSending(bool sending)
        {
            _sending = sending;
            UpdateSendEnabled();
        }

        /// <summary>Gönderim hatasını oyun sayfasındaki uyarı şeridinde gösterir.</summary>
        public void ShowSendFailure(string message) => ShowWarn(message);

        /// <summary>
        /// Seçili oyunlar. Modal kapanırken fare bırakması alttaki karta geçerse
        /// seçim bununla geri yüklenir.
        /// </summary>
        public IReadOnlyList<GameEntry> SelectedGames =>
            GameList.SelectedItems.Cast<GameEntry>().ToList();

        /// <summary>Verilen oyunları seçer; listede olmayanlar sessizce atlanır.</summary>
        public void SelectGames(IEnumerable<GameEntry> games)
        {
            var wanted = new HashSet<GameEntry>(games);
            GameList.SelectedItems.Clear();

            foreach (var game in GameList.Items.Cast<GameEntry>().Where(wanted.Contains))
                GameList.SelectedItems.Add(game);

            if (GameList.SelectedItems.Count > 0)
                GameList.ScrollIntoView(GameList.SelectedItems[0]);
        }

        /// <summary>Arama kutusuna odaklanır (Ctrl+F).</summary>
        public void FocusSearch()
        {
            TxtSearch.Focus();
            TxtSearch.SelectAll();
        }

        /// <summary>Kütüphaneleri yeniden tarar.</summary>
        public async Task RefreshAsync()
        {
            if (!_ready) return;

            // Kurulum az önce bitmiş olabilir; süren tarama eski listeyi
            // döndürecekse isteği düşürme, tarama bitince yinele.
            if (_library.IsScanning)
            {
                _refreshPending = true;
                return;
            }

            _refreshPending = false;

            _scanCts?.Dispose();
            _scanCts = new CancellationTokenSource();
            var ct = _scanCts.Token;

            TxtWarn.Visibility = Visibility.Collapsed;
            BtnRefresh.IsEnabled = false;
            TxtScanStatus.Text = Loc.S("Oyun kütüphaneleri taranıyor…");
            TxtSummary.Text = Loc.S("Taranıyor…");
            UpdateViewState();

            try
            {
                var games = await _library.ScanAsync(ct);
                if (ct.IsCancellationRequested) return;

                _all.Clear();
                _all.AddRange(games);

                // Yerel kapaklar ilk boyamada hazır olsun; ağdan gelenler sonra akar.
                var snapshot = _all.ToList();
                try
                {
                    await LoadLocalCoversAsync(snapshot, ct);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                ApplyFilter(keepSelection: false);
                _ = HydrateCoversAsync(snapshot, ct);
                _ = MeasureMissingAsync(ct);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                ShowWarn(Loc.S("Tarama tamamlanamadı: ") + ex.Message);
            }
            finally
            {
                BtnRefresh.IsEnabled = true;
                UpdateViewState();

                if (_refreshPending)
                {
                    _refreshPending = false;
                    _ = RefreshAsync();
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Kapaklar — sağlayıcıdan bağımsız, önbellekli
        // ═════════════════════════════════════════════════════════════════

        /// <summary>Yerelde hazır kapakları (Steam önbelleği, klasör ikonu) çözer.</summary>
        private static Task LoadLocalCoversAsync(IReadOnlyList<GameEntry> games, CancellationToken ct)
            => Task.Run(() =>
            {
                foreach (var game in games)
                {
                    if (ct.IsCancellationRequested) return;

                    game.LoadCover();
                    if (game.Cover != null) continue;

                    // Daha önce indirilmiş kapak varsa ağa çıkmadan ilk boyamaya kat.
                    string? cached = GameCoverService.TryGetCachedCover(game);
                    if (cached == null) continue;

                    var image = GameEntry.DecodeCover(cached);
                    if (image == null) continue;

                    game.CoverPath = cached;
                    game.Cover = image;
                }
            }, ct);

        /// <summary>Eksikler için herkese açık vitrin görselini kart başına akıtır.</summary>
        private async Task HydrateCoversAsync(IReadOnlyList<GameEntry> games, CancellationToken ct)
        {
            foreach (var game in games)
            {
                if (ct.IsCancellationRequested) return;
                if (game.Cover != null) continue;

                try
                {
                    string? path = await GameCoverService.EnsureCoverAsync(game, ct);
                    if (path == null) continue;

                    var image = await Task.Run(() => GameEntry.DecodeCover(path), ct);
                    if (image == null) continue;

                    game.CoverPath = path;
                    game.Cover = image;
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch
                {
                    // Kapak süsüdür; eşleşmeyen oyun rozetle kalır.
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Yaşam döngüsü
        // ═════════════════════════════════════════════════════════════════

        private void OnLibraryStatus(object? sender, string message)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => OnLibraryStatus(sender, message)));
                return;
            }

            TxtScanStatus.Text = message;
        }

        // ═════════════════════════════════════════════════════════════════
        //  Tarama / boyut ölçümü
        // ═════════════════════════════════════════════════════════════════

        private async Task MeasureMissingAsync(CancellationToken ct)
        {
            int missing = _all.Count(g => g.SizeBytes <= 0 && Directory.Exists(g.InstallPath));
            if (missing == 0) return;

            SizeProgress.Visibility = Visibility.Visible;
            TxtSizeProgress.Visibility = Visibility.Visible;
            SizeProgress.Minimum = 0;
            SizeProgress.Maximum = missing;
            SizeProgress.Value = 0;

            int done = 0;
            var progress = new Progress<GameEntry>(_ =>
            {
                done++;
                SizeProgress.Value = Math.Min(done, missing);
                TxtSizeProgress.Text = Loc.F("Boyutlar hesaplanıyor… {0}/{1}", done, missing);
                UpdateSummary();
            });

            try
            {
                await _library.SizeMissingAsync(_all, progress, ct);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!ct.IsCancellationRequested)
                {
                    SizeProgress.Visibility = Visibility.Collapsed;
                    TxtSizeProgress.Visibility = Visibility.Collapsed;
                    UpdateSummary();
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Filtre / görünüm durumu
        // ═════════════════════════════════════════════════════════════════

        private void ApplyFilter(bool keepSelection = true)
        {
            if (!_ready) return;

            string query = TxtSearch.Text.Trim();
            string provider = SelectedProviderKey();

            IEnumerable<GameEntry> queryable = _all;
            if (provider != "all")
                queryable = queryable.Where(g => g.ProviderId == provider);
            if (query.Length > 0)
                queryable = queryable.Where(g =>
                    g.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                    g.FolderName.Contains(query, StringComparison.CurrentCultureIgnoreCase));

            var filtered = queryable.ToList();
            _filteredCount = filtered.Count;

            var previous = keepSelection ? SelectedGames : Array.Empty<GameEntry>();
            GameList.ItemsSource = filtered;

            foreach (var game in filtered.Where(previous.Contains))
                GameList.SelectedItems.Add(game);

            UpdateDetailForSelection();
            UpdateSummary();
            UpdateViewState();
        }

        private void UpdateViewState()
        {
            if (!_ready) return;

            if (_library.IsScanning)
            {
                ScanState.Visibility = Visibility.Visible;
                GameList.Visibility = Visibility.Collapsed;
                EmptyState.Visibility = Visibility.Collapsed;
                NoResults.Visibility = Visibility.Collapsed;
                return;
            }

            ScanState.Visibility = Visibility.Collapsed;

            if (_all.Count == 0)
            {
                EmptyState.Visibility = Visibility.Visible;
                NoResults.Visibility = Visibility.Collapsed;
                GameList.Visibility = Visibility.Collapsed;
            }
            else if (_filteredCount == 0)
            {
                EmptyState.Visibility = Visibility.Collapsed;
                NoResults.Visibility = Visibility.Visible;
                GameList.Visibility = Visibility.Collapsed;
            }
            else
            {
                EmptyState.Visibility = Visibility.Collapsed;
                NoResults.Visibility = Visibility.Collapsed;
                GameList.Visibility = Visibility.Visible;
            }
        }

        private void UpdateSummary()
        {
            if (_all.Count == 0)
            {
                TxtSummary.Text = "—";
                return;
            }

            int providers = _all.Select(g => g.ProviderId).Distinct().Count();
            long total = _all.Sum(g => g.SizeBytes);

            TxtSummary.Text = total > 0
                ? Loc.F("{0} oyun · {1} sağlayıcı · {2}", _all.Count, providers, FileTransferService.FormatSize(total))
                : Loc.F("{0} oyun · {1} sağlayıcı", _all.Count, providers);
        }

        private string SelectedProviderKey()
        {
            var chips = new[]
            {
                ChipAll, ChipSteam, ChipEpic, ChipGog, ChipBattleNet,
                ChipUbisoft, ChipEa, ChipRiot, ChipFolder
            };

            foreach (var chip in chips)
            {
                if (chip != null && chip.IsChecked == true)
                    return chip.Tag as string ?? "all";
            }

            return "all";
        }

        // ═════════════════════════════════════════════════════════════════
        //  Detay paneli
        // ═════════════════════════════════════════════════════════════════

        private void UpdateDetailForSelection()
        {
            if (!_ready) return;

            var selected = SelectedGames;

            if (selected.Count == 0)
            {
                DetailMulti.Visibility = Visibility.Collapsed;
                DetailEmpty.Visibility = Visibility.Visible;
                DetailFilled.Visibility = Visibility.Collapsed;
                DetailFilled.DataContext = null;
                DetailProviderDot.Visibility = Visibility.Collapsed;
                UpdateSendEnabled();
                return;
            }

            if (selected.Count > 1)
            {
                ShowMultiDetail(selected);
                UpdateSendEnabled();
                return;
            }

            ShowSingleDetail(selected[0]);
            UpdateSendEnabled();
        }

        private void ShowSingleDetail(GameEntry game)
        {
            game.LoadCover();

            DetailMulti.Visibility = Visibility.Collapsed;
            DetailFilled.DataContext = game;
            DetailEmpty.Visibility = Visibility.Collapsed;
            DetailFilled.Visibility = Visibility.Visible;

            DetailProviderDot.Visibility = Visibility.Visible;
            DetailProviderDot.SetResourceReference(Border.BackgroundProperty, game.ProviderDotKey);

            DetailCoverFallback.SetResourceReference(Border.BackgroundProperty, game.ProviderTintKey);
            TxtDetailInitial.Text = game.Initial;

            TxtDetailProvider.Text = $"{game.ProviderName} · {game.FolderName}";

            TxtDetailNote.Text = game.Provider switch
            {
                GameProvider.Steam => Loc.S("Gönderilen oyun, alıcıda steamapps/common içine yerleştirilir ve manifesti Steam kütüphanesine yazılır."),
                GameProvider.Epic => Loc.S("Oyun klasörü kopyalanır; Epic Launcher'da 'Doğrula' ile kayıt tamamlanabilir."),
                GameProvider.Folder => Loc.S("Klasör olduğu gibi gönderilir; alıcı taraf onu indirme klasöründe bulur."),
                _ => Loc.S("Oyun klasörü olduğu gibi gönderilir; alıcıda başlatıcıya manuel eklenmesi gerekebilir.")
            };
            TxtDetailNote.Visibility = Visibility.Visible;

            BtnLaunchGame.IsEnabled = true;
            BtnOpenGameFolder.IsEnabled = Directory.Exists(game.InstallPath);
        }

        private void ShowMultiDetail(IReadOnlyList<GameEntry> games)
        {
            DetailEmpty.Visibility = Visibility.Collapsed;
            DetailFilled.Visibility = Visibility.Collapsed;
            DetailFilled.DataContext = null;
            DetailProviderDot.Visibility = Visibility.Collapsed;
            DetailMulti.Visibility = Visibility.Visible;

            TxtMultiCount.Text = games.Count.ToString(Loc.Culture);

            int providers = games.Select(g => g.ProviderId).Distinct().Count();
            long total = games.Sum(g => g.SizeBytes);
            string size = FileTransferService.FormatSize(total);

            // Tek sağlayıcıdaysa sayı yerine adı yazılır: "1 sağlayıcı" değil "Klasör".
            if (providers == 1)
                TxtMultiSummary.Text = total > 0
                    ? $"{games[0].ProviderName} · {size}"
                    : games[0].ProviderName;
            else
                TxtMultiSummary.Text = total > 0
                    ? Loc.F("{0} sağlayıcı · {1}", providers, size)
                    : Loc.F("{0} sağlayıcı", providers);

            const int maxRows = 6;
            MultiGameList.ItemsSource = games.Take(maxRows).ToList();

            int extra = games.Count - maxRows;
            TxtMultiMore.Visibility = extra > 0 ? Visibility.Visible : Visibility.Collapsed;
            TxtMultiMore.Text = extra > 0 ? Loc.F("… +{0} oyun daha", extra) : "";
        }

        private void UpdateSendEnabled()
        {
            int count = GameList.SelectedItems.Count;
            bool canSend = _ready && _canSend && !_sending && count > 0;

            BtnSendGame.IsEnabled = canSend;
            BtnSendMulti.IsEnabled = canSend;

            BtnSendGame.Content = _sending ? Loc.S("Gönderiliyor…") : Loc.S("Gönder");

            TxtSendMultiLabel.Text = _sending
                ? Loc.S("Gönderiliyor…")
                : (count > 0 ? Loc.F("{0} oyunu gönder", count) : Loc.S("Seçilenleri gönder"));
        }

        private void ShowWarn(string message)
        {
            if (TxtWarn.Child is TextBlock text) text.Text = message;
            TxtWarn.Visibility = Visibility.Visible;
        }

        // ═════════════════════════════════════════════════════════════════
        //  Olay işleyicileri (XAML)
        // ═════════════════════════════════════════════════════════════════

        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            TxtWarn.Visibility = Visibility.Collapsed;
            await RefreshAsync();
        }

        private async void BtnAddFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var owner = Window.GetWindow(this);
                string? path = FolderPicker.ShowDialog(owner, Loc.S("Oyun klasörü seç"));
                if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return;

                var found = new List<(string Name, string Path)>();

                var root = GameDiscovery.DetectRoot(path);
                if (root != null)
                {
                    found.Add((root.Name, root.InstallPath));
                }
                else
                {
                    foreach (var game in GameDiscovery.FindGamesUnder(path))
                        found.Add((game.Name, game.InstallPath));

                    // Klasörün içinde tanınan oyun yoksa seçilen klasörün kendisi eklenir.
                    if (found.Count == 0)
                    {
                        string trimmed = path.TrimEnd('\\', '/');
                        string name = Path.GetFileName(trimmed);
                        found.Add((string.IsNullOrWhiteSpace(name) ? path : name, path));
                    }
                }

                var rows = CustomGameStore.Load();
                bool changed = false;
                foreach (var (name, gamePath) in found)
                {
                    if (rows.Any(r => string.Equals(r.Path, gamePath, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    rows.Add((name, gamePath));
                    changed = true;
                }

                if (changed) CustomGameStore.Save(rows);

                await RefreshAsync();
            }
            catch (Exception ex)
            {
                ShowWarn(Loc.S("Klasör eklenemedi: ") + ex.Message);
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
            => ApplyFilter();

        private void TxtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;

            if (GameList.Items.Count > 0)
            {
                GameList.SelectedIndex = 0;
                GameList.ScrollIntoView(GameList.SelectedItem);
                GameList.Focus();
            }

            e.Handled = true;
        }

        private void Provider_Checked(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            ApplyFilter(keepSelection: false);
        }

        private void BtnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            TxtSearch.Text = string.Empty;
            ChipAll.IsChecked = true;
            ApplyFilter(keepSelection: false);
            TxtSearch.Focus();
        }

        private void GameList_SelectionChanged(object sender, SelectionChangedEventArgs e)
            => UpdateDetailForSelection();

        private void BtnSendGame_Click(object sender, RoutedEventArgs e) => RequestSend();

        private void BtnSendMulti_Click(object sender, RoutedEventArgs e) => RequestSend();

        private void BtnClearSelection_Click(object sender, RoutedEventArgs e)
        {
            GameList.UnselectAll();

            // Odak listede kalır: ilk kart halkayla işaretlenir, böylece
            // seçim temizlense de klavye kullanıcısı nerede olduğunu görür.
            if (GameList.Items.Count == 0)
            {
                TxtSearch.Focus();
                return;
            }

            GameList.ScrollIntoView(GameList.Items[0]);
            GameList.UpdateLayout();

            if (GameList.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem first)
                first.Focus();
            else
                GameList.Focus();
        }

        private void RequestSend()
        {
            var games = SelectedGames;
            if (games.Count == 0) return;

            if (!_canSend)
            {
                ShowWarn(Loc.S("Göndermek için önce bir cihaza bağlan."));
                return;
            }

            TxtWarn.Visibility = Visibility.Collapsed;
            SendRequested?.Invoke(this, games);
        }

        private void BtnInstallPending_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not PendingGame game) return;
            InstallRequested?.Invoke(this, game);
        }

        private void BtnLaunchGame_Click(object sender, RoutedEventArgs e)
        {
            var selected = SelectedGames;
            if (selected.Count != 1) return;

            if (!GameLauncher.Launch(selected[0], out string? error))
                ShowWarn(error ?? Loc.S("Oyun başlatılamadı."));
        }

        private void BtnOpenGameFolder_Click(object sender, RoutedEventArgs e)
        {
            var selected = SelectedGames;
            if (selected.Count == 1)
                GameLauncher.OpenFolder(selected[0]);
        }
    }
}
