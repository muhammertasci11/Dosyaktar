using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Dosyaktar.Localization;
using Dosyaktar.Services;
using Microsoft.Win32;
using Path = System.IO.Path;
using QRCoder;

namespace Dosyaktar
{
    // ─── Kuyruktaki dosya ─────────────────────────────────────────────────────
    public sealed class FileEntry
    {
        public string Path     { get; }
        public string Name     { get; }
        public long   Size     { get; }
        public string SizeText { get; }

        public FileEntry(string path)
        {
            Path = path;
            var fi = new FileInfo(path);
            Name = fi.Name;
            Size = fi.Length;
            SizeText = FileTransferService.FormatSize(fi.Length);
        }
    }

    // ─── Etkinlik günlüğü satırı ──────────────────────────────────────────────
    public sealed class LogEntry
    {
        public string Time { get; init; } = "";
        public string Text { get; init; } = "";
        public string Kind { get; init; } = "info";
    }

    public partial class MainWindow : Window
    {
        // ── servisler ─────────────────────────────────────────────────────────
        private readonly NetworkManager       _net      = new();
        private readonly FileTransferService  _sender   = new();   // giden
        private readonly FileTransferService  _receiver = new();   // gelen
        private readonly NetworkDiscovery     _discovery = new();
        private readonly PairingService       _pairing  = new();
        private readonly MobileServer         _mobile   = new();

        // ── veri ──────────────────────────────────────────────────────────────
        private readonly ObservableCollection<FileEntry>       _files    = new();
        private readonly ObservableCollection<DiscoveredPeer>  _peers    = new();
        private readonly ObservableCollection<LogEntry>        _logs     = new();
        private readonly ObservableCollection<HistoryEntry>    _history  = new();
        private readonly ObservableCollection<SharedFile>      _shared   = new();
        private readonly ObservableCollection<MobileSession>   _sessions = new();

        // ── durum ─────────────────────────────────────────────────────────────
        private AppSettings    _settings;
        private DiscoveredPeer? _selectedPeer;
        private bool _initialized;
        private bool _suppressSettings;
        private bool _closing;
        private bool _senderBusy;

        // profil / avatarlar
        private readonly List<(AvatarSpec Spec, RadioButton Tile)> _avatarTiles = new();
        private string _avatarFilter = "Tümü";
        private bool   _syncingProfile;

        // oturum
        private bool     _isConnectedSession;
        private bool     _receiving;
        private string   _connectedTargetIP   = "";
        private string   _connectedTargetName = "";
        private int      _connectedTargetPort;
        private DateTime _sessionStarted      = DateTime.Now;

        // eşleşme
        private string _pendingPairIp   = "";
        private string _pendingPairName = "";
        private string _pendingPairPin  = "";
        private int    _pendingPairPort;
        private int    _pendingPairReplyPort = PairingService.PairingPort;
        private bool   _pairOutgoing;

        // mobil köprü
        
        private bool     _gamesLoaded;
        private DateTime _lastMobileUiTick = DateTime.MinValue;

        // transfer kartı
        private int _cardToken;
        private string _flashTitle = "";

        // geçmiş: filtre + arama tek görünüm üzerinden
        private ICollectionView? _historyView;
        private string _historyFilter = "all";
        private string _historyQuery  = "";

        // gelen oyun bildirimi
        private PendingGame? _toastGame;
        private int  _toastToken;
        private bool _installingPending;

        // gönderim töreni
        private int    _ceremonyToken;
        private string _lastCeremonyId = "";

        // ─────────────────────────────────────────────────────────────────────

        public MainWindow(AppSettings settings)
        {
            _settings = settings ?? SettingsService.Load();

            InitializeComponent();

            Fx.WindowCorners.Apply(this);

            PeerList.ItemsSource         = _peers;
            QueueList.ItemsSource        = _files;
            LogList.ItemsSource          = _logs;
            SharedFilesList.ItemsSource  = _shared;
            MobileSessionsList.ItemsSource = _sessions;

            _historyView = CollectionViewSource.GetDefaultView(_history);
            _historyView.Filter = HistoryVisible;
            HistoryList.ItemsSource = _historyView;

            _initialized = true;

            ApplySettingsToServices();
            BuildThemeGallery();
            BuildAvatarGallery();
            WireEvents();
            LoadSettingsToUI();
            UpdateIdentity();
            UpdateNetworkInfo();
            UpdateQueueUi();
            UpdateSharedUi();
            UpdateSessionUi();
            UpdateMobileUi();
            LoadHistoryIntoView();
            ApplyLanguage();

            StateChanged  += OnWindowStateChanged;
            Loaded        += OnLoaded;
            PreviewKeyDown += OnPreviewKeyDown;
            PreviewMouseMove += OnWindowMouseMove;
            MouseLeave       += OnWindowMouseLeave;
            Deactivated      += (_, _) => FadeCursorGlow();

            AttachWindowDragHandlers();

            StartDiscovery();
            try { _pairing.StartListening(EffectivePairPort); }
            catch (Exception ex) { AppendLog(Loc.S("Eşleşme servisi başlatılamadı: ") + ex.Message, "err"); }

            RestoreLastPage();
        }

        // ═════════════════════════════════════════════════════════════════════
        //  BAŞLANGIÇ
        // ═════════════════════════════════════════════════════════════════════

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            StartAmbientMotion();
            StartScanPulse();
            _ = CheckUpdatesOnStartAsync();
            // CLI/QA çalışmaları (--shot, --queue, --offscreen…) sisteme dokunmaz;
            // yönetici izni isteyen güvenlik duvarı denemesi bu oturumlarda atlanır.
            if (!App.Ephemeral) EnsureFirewallPermission();
        }

        /// <summary>
        /// Uygulama yönetici olarak açıldığı için gelen bağlantı iznini sessizce
        /// bırakır. İndirilen yeni EXE'nin yolu eski kurala uymadığında karşı
        /// cihaz "Almaya hazır" görünse bile TCP bağlantısı sessizce düşüyordu.
        /// </summary>
        private void EnsureFirewallPermission()
        {
            _ = Task.Run(() =>
            {
                bool ok = NetworkManager.EnsureFirewallRule(out string message);
                Dispatcher.InvokeAsync(() => AppendLog(Loc.S("[Ağ] ") + message, ok ? "info" : "warn"));
            });
        }

        // ═════════════════════════════════════════════════════════════════════
        //  ATMOSFER — sabit zemin hareketi ve imleç ışığı
        // ═════════════════════════════════════════════════════════════════════

        private Storyboard? _ambient;
        private Point  _glowTarget;
        private double _glowX, _glowY;
        private bool   _glowLive;
        private bool   _glowFrameHooked;

        private void StartAmbientMotion()
        {
            if (!SystemParameters.ClientAreaAnimation) return;

            // Hareket azaltma tercihine saygı: storyboard yalnızca burada başlar.
            _ambient = FindResource("AmbientDrift") as Storyboard;
            _ambient?.Begin(this, true);
        }

        private void OnWindowMouseMove(object sender, MouseEventArgs e)
        {
            if (!SystemParameters.ClientAreaAnimation) return;
            if (CursorGlow == null) return;

            var p = e.GetPosition(CursorGlowLayer);
            _glowTarget = p;

            if (_glowLive)
            {
                _glowX += (p.X - _glowX) * 0.35;   // ilk karede gecikme olmasın
                _glowY += (p.Y - _glowY) * 0.35;
                return;
            }

            _glowLive = true;
            _glowX = p.X;
            _glowY = p.Y;
            ApplyGlowPosition();

            CursorGlow.BeginAnimation(OpacityProperty,
                new DoubleAnimation(CursorGlow.Opacity, 0.9, TimeSpan.FromMilliseconds(320))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                });

            if (!_glowFrameHooked)
            {
                CompositionTarget.Rendering += OnGlowFrame;
                _glowFrameHooked = true;
            }
        }

        private void OnGlowFrame(object? sender, EventArgs e)
        {
            if (!_glowLive) return;

            double dx = _glowTarget.X - _glowX;
            double dy = _glowTarget.Y - _glowY;

            if (Math.Abs(dx) < 0.3 && Math.Abs(dy) < 0.3)
            {
                _glowX = _glowTarget.X;
                _glowY = _glowTarget.Y;
            }
            else
            {
                _glowX += dx * 0.14;
                _glowY += dy * 0.14;
            }

            ApplyGlowPosition();
        }

        private void ApplyGlowPosition()
        {
            if (CursorGlow == null) return;
            CursorGlowOffset.X = _glowX - CursorGlow.Width  / 2;
            CursorGlowOffset.Y = _glowY - CursorGlow.Height / 2;
        }

        private void OnWindowMouseLeave(object sender, MouseEventArgs e) => FadeCursorGlow();

        private void FadeCursorGlow()
        {
            if (!_glowLive && CursorGlow?.Opacity == 0) return;

            _glowLive = false;
            if (_glowFrameHooked)
            {
                CompositionTarget.Rendering -= OnGlowFrame;
                _glowFrameHooked = false;
            }

            if (CursorGlow == null) return;
            CursorGlow.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
        }

        private void ApplySettingsToServices()
        {
            string name = string.IsNullOrWhiteSpace(_settings.Hostname)
                ? Environment.MachineName
                : _settings.Hostname.Trim();

            _settings.Hostname   = name;
            _discovery.DeviceName = name;
            _discovery.AvatarId   = AvatarCatalog.Find(_settings.AvatarId).Id;
            _mobile.DeviceName    = name;
            _mobile.SaveFolder    = EffectiveDownloadDir;

            if (string.IsNullOrWhiteSpace(_settings.SaveDirectory))
                _settings.SaveDirectory = AppSettings.DefaultSaveDir;
        }

        private void WireEvents()
        {
            // ağ
            _net.LogMessage += (_, m) => AppendLog(Loc.S("[Ağ] ") + m);
            _net.Error      += (_, m) => AppendLog(Loc.S("[Ağ] ") + m, "err");

            // gönderim
            _sender.StatusChanged += (_, m) => OnSenderStatus(m);
            _sender.Error         += (_, m) => AppendLog(m, "err");
            _sender.ProgressChanged += (_, p) => Dispatcher.InvokeAsync(() => ShowProgress(p, true));
            _sender.FlashProgressChanged += (_, p) => Dispatcher.InvokeAsync(() => ShowFlash(p));

            // alım
            _receiver.StatusChanged += (_, m) => AppendLog(Loc.S("[Alım] ") + m);
            _receiver.Error         += (_, m) => AppendLog(Loc.S("[Alım] ") + m, "err");
            _receiver.ProgressChanged += (_, p) => Dispatcher.InvokeAsync(() => ShowProgress(p, false));
            _receiver.FlashProgressChanged += (_, p) => Dispatcher.InvokeAsync(() => ShowFlash(p));

            // keşif
            _discovery.PeersChanged += (_, list) => Dispatcher.InvokeAsync(() => UpdatePeerList(list));
            _discovery.LogMessage   += (_, m) => AppendLog(Loc.S("[Keşif] ") + m);
            _discovery.SendIntentReceived += (_, intent) =>
                Dispatcher.InvokeAsync(() => OnRemoteSendIntent(intent));

            // eşleşme
            _pairing.PairingRequested        += Pairing_Requested;
            _pairing.PairingResponseReceived += Pairing_ResponseReceived;
            _pairing.LogMessage              += (_, m) => AppendLog(Loc.S("[Eşleşme] ") + m);

            // mobil köprü
            _mobile.Log += m => AppendLog("[Mobil] " + m);
            _mobile.SessionsChanged += () => Dispatcher.InvokeAsync(() => { RefreshSessions(); RefreshMobileCode(); });
            _mobile.FileReceived += f => Dispatcher.InvokeAsync(() => OnMobileFileReceived(f));
            _mobile.TransferChanged += t => Dispatcher.InvokeAsync(() => OnMobileTransfer(t));

            // oyun kütüphanesi
            GamesView.SendRequested += async (_, games) => await SendGamesAsync(games);
            GamesView.InstallRequested += async (_, game) => await InstallPendingGameAsync(game);
        }

        /// <summary>
        /// Gönderim sırasında servis adımlarını durum çubuğuna taşır:
        /// "dosyalar taranıyor", "bağlanılıyor", "onay bekleniyor"…
        /// Böylece kart 0%'da dururken ekran ölü görünmez.
        /// </summary>
        private void OnSenderStatus(string message)
        {
            AppendLog(message);

            if (!_senderBusy) return;

            Dispatcher.InvokeAsync(() =>
            {
                if (_senderBusy && !_closing) SetStatus(message, "accent");
            });
        }

        // ═════════════════════════════════════════════════════════════════════
        //  NAVİGASYON
        // ═════════════════════════════════════════════════════════════════════

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (!_initialized) return;

            if      (ReferenceEquals(sender, RbSession)) ShowPage("session");
            else if (ReferenceEquals(sender, RbGames))   ShowPage("games");
            else if (ReferenceEquals(sender, RbMobile))  ShowPage("mobile");
            else if (ReferenceEquals(sender, RbHistory)) ShowPage("history");
            else if (ReferenceEquals(sender, RbSettings))ShowPage("settings");
            else                                          ShowPage("send");
        }

        private void RestoreLastPage()
        {
            string page = _settings.LastPage is "session" or "games" or "mobile" or "history" or "settings"
                ? _settings.LastPage
                : "send";

            var tab = NavTabFor(page);
            if (tab.IsChecked == true) ShowPage(page);
            else tab.IsChecked = true;   // Checked → Nav_Checked → ShowPage
        }

        private RadioButton NavTabFor(string page) => page switch
        {
            "session" => RbSession,
            "games"   => RbGames,
            "mobile"  => RbMobile,
            "history" => RbHistory,
            "settings"=> RbSettings,
            _         => RbSend
        };

        private void ClearNavSelection()
        {
            RbSend.IsChecked     = false;
            RbSession.IsChecked  = false;
            RbGames.IsChecked    = false;
            RbMobile.IsChecked   = false;
            RbHistory.IsChecked  = false;
            RbSettings.IsChecked = false;
        }

        // ═════════════════════════════════════════════════════════════════════
        //  PROFİL & AVATARLAR
        // ═════════════════════════════════════════════════════════════════════

        private void BuildAvatarGallery()
        {
            if (AvatarGallery == null) return;

            AvatarGallery.Children.Clear();
            _avatarTiles.Clear();

            var tileStyle = (Style)FindResource("AvatarPickTile");
            var selected  = AvatarCatalog.Find(_settings.AvatarId);

            foreach (var spec in AvatarCatalog.All)
            {
                var avatar = new Controls.AnimatedAvatar
                {
                    Width  = 56,
                    Height = 56,
                    AvatarId = spec.Id
                };

                var tile = new RadioButton
                {
                    Style     = tileStyle,
                    GroupName = "avatarPick",
                    Tag       = spec.Name,
                    Content   = avatar,
                    ToolTip   = Loc.S(spec.Name),
                    IsChecked = string.Equals(spec.Id, selected.Id, StringComparison.Ordinal)
                };

                // Seçim olayı, başlangıç değeri atandıktan sonra bağlanır:
                // açılışta gereksiz kayıt yazılmaz.
                tile.Checked += (_, _) => SelectAvatar(spec.Id);
                System.Windows.Automation.AutomationProperties.SetName(tile, Loc.S(spec.Name));
                System.Windows.Automation.AutomationProperties.SetAutomationId(tile, "avatar_" + spec.Id);

                AvatarGallery.Children.Add(tile);
                _avatarTiles.Add((spec, tile));
            }

            ApplyAvatarFilter(_avatarFilter);
        }

        private void ApplyAvatarFilter(string category)
        {
            _avatarFilter = string.IsNullOrWhiteSpace(category) ? "Tümü" : category;

            int visible = 0;
            foreach (var (spec, tile) in _avatarTiles)
            {
                bool show = _avatarFilter == "Tümü"
                            || string.Equals(spec.Category, _avatarFilter, StringComparison.Ordinal);

                tile.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (show) visible++;
            }

            if (TxtAvatarCount != null)
                TxtAvatarCount.Text = visible.ToString();

            if (EmptyAvatarFilter != null)
                EmptyAvatarFilter.Visibility = visible == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void AvatarFilter_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton chip && chip.Tag is string category)
                ApplyAvatarFilter(category);
        }

        private void SelectAvatar(string id)
        {
            if (_syncingProfile) return;

            var spec = AvatarCatalog.Find(id);
            if (!string.Equals(_settings.AvatarId, spec.Id, StringComparison.Ordinal))
            {
                _settings.AvatarId = spec.Id;
                _discovery.AvatarId = spec.Id;
                SettingsService.Save(_settings);
                SetStatus("Avatar: " + spec.Name, "ok");
            }

            SyncProfileUi();
        }

        /// <summary>Alt köşedeki küçük avatar, profil önizlemesi ve galeri seçimini
        /// tek bir kaynaktan (ayarlar) besler.</summary>
        private void SyncProfileUi()
        {
            if (ProfilePreview == null || AvatarSmall == null) return;

            var spec = AvatarCatalog.Find(_settings.AvatarId);
            string name = string.IsNullOrWhiteSpace(_settings.Hostname)
                ? "Dosyaktar"
                : _settings.Hostname.Trim();

            _syncingProfile = true;
            try
            {
                ProfilePreview.AvatarId = spec.Id;
                AvatarSmall.AvatarId    = spec.Id;

                if (TxtProfileAvatarName != null) TxtProfileAvatarName.Text = Loc.S(spec.Name);
                if (TxtProfilePreviewName != null) TxtProfilePreviewName.Text = name;

                if (TxtProfileName != null && !TxtProfileName.IsKeyboardFocusWithin
                    && !string.Equals(TxtProfileName.Text, _settings.Hostname, StringComparison.Ordinal))
                {
                    TxtProfileName.Text = _settings.Hostname;
                }

                if (AvatarTile != null)
                    AvatarTile.ToolTip = Loc.S("Profil ve avatarlar") + " · " + Loc.S(spec.Name);

                foreach (var (tileSpec, tile) in _avatarTiles)
                {
                    bool isCurrent = string.Equals(tileSpec.Id, spec.Id, StringComparison.Ordinal);
                    if (tile.IsChecked != isCurrent) tile.IsChecked = isCurrent;
                }
            }
            finally
            {
                _syncingProfile = false;
            }
        }

        private void AvatarTile_Click(object sender, RoutedEventArgs e)
        {
            // Alt köşedeki avatar, kişiselleştirme sayfasının kapısıdır:
            // tek tıkla avatar galerisi açılır ve odak seçili avatarın üstünde olur.
            ShowPage("profile");

            var current = _avatarTiles.FirstOrDefault(t =>
                string.Equals(t.Spec.Id, _settings.AvatarId, StringComparison.Ordinal));

            if (current.Tile != null)
                Dispatcher.BeginInvoke(new Action(() => current.Tile.Focus()),
                    DispatcherPriority.Input);
        }

        private void BtnProfileBack_Click(object sender, RoutedEventArgs e) => ReturnFromProfile();

        private void ReturnFromProfile()
        {
            SaveProfileName();

            string page = _settings.LastPage is "session" or "games" or "mobile" or "history" or "settings"
                ? _settings.LastPage
                : "send";

            var tab = NavTabFor(page);
            if (tab.IsChecked == true) ShowPage(page);
            else tab.IsChecked = true;   // Checked → Nav_Checked → ShowPage
            tab.Focus();
        }

        private void TxtProfileName_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_syncingProfile || TxtProfilePreviewName == null) return;

            string typed = (TxtProfileName.Text ?? "").Trim();
            TxtProfilePreviewName.Text = typed.Length == 0 ? "Dosyaktar" : typed;
        }

        private void TxtProfileName_LostFocus(object sender, RoutedEventArgs e) => SaveProfileName();

        private void TxtProfileName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;

            SaveProfileName();
            Keyboard.ClearFocus();
            e.Handled = true;
        }

        private void SaveProfileName()
        {
            if (TxtProfileName == null) return;

            string name = (TxtProfileName.Text ?? "").Trim();
            if (name.Length == 0) name = _settings.Hostname;
            if (name.Length > 32) name = name.Substring(0, 32);

            bool changed = !string.Equals(name, _settings.Hostname, StringComparison.Ordinal);
            if (changed)
            {
                _settings.Hostname    = name;
                _discovery.DeviceName = name;
                _mobile.DeviceName    = name;

                SettingsService.Save(_settings);

                _suppressSettings = true;
                try { if (TxtHostname != null) TxtHostname.Text = name; }
                finally { _suppressSettings = false; }

                StartDiscovery();
                SetStatus(Loc.S("Profil adı güncellendi"), "ok");
            }

            _syncingProfile = true;
            try
            {
                if (!string.Equals(TxtProfileName.Text, name, StringComparison.Ordinal))
                    TxtProfileName.Text = name;
            }
            finally
            {
                _syncingProfile = false;
            }

            SyncProfileUi();
        }

        // ─── dil ─────────────────────────────────────────────────────────────
        private string _currentPageKey = "send";

        /// <summary>Sayfa başlığı kod tarafından yazılır; dil değişince yeniden uygulanır.</summary>
        private void ApplyPageTitle()
        {
            TxtPageTitle.Text = _currentPageKey switch
            {
                "session"  => Loc.S("Oturum"),
                "games"    => Loc.S("Oyunlar"),
                "mobile"   => Loc.S("Mobil köprü"),
                "history"  => Loc.S("Geçmiş"),
                "settings" => Loc.S("Ayarlar"),
                "profile"  => Loc.S("Profil"),
                _          => Loc.S("Keşif")
            };
        }

        private void Lang_Checked(object sender, RoutedEventArgs e)
        {
            if (!_initialized) return;
            if (sender is not FrameworkElement fe || fe.Tag is not string code) return;

            string next = Loc.Normalize(code);
            if (next == Loc.Current) return;

            _settings.Language = next;
            SettingsService.Save(_settings);
            Loc.SetLanguage(next);
            ApplyLanguage();
        }

        /// <summary>XAML bağlarını değil, kodun yazdığı metinleri tazeler.</summary>
        private void ApplyLanguage()
        {
            _suppressSettings = true;
            try
            {
                LangTr.IsChecked = Loc.Current == "tr";
                LangEn.IsChecked = Loc.Current == "en";
                LangDe.IsChecked = Loc.Current == "de";
                LangFr.IsChecked = Loc.Current == "fr";
                LangEs.IsChecked = Loc.Current == "es";
                LangJa.IsChecked = Loc.Current == "ja";
            }
            finally { _suppressSettings = false; }

            ApplyPageTitle();
            UpdateQueueUi();
            UpdateSharedUi();
            UpdateSessionUi();
            UpdateMobileUi();
            LoadHistoryIntoView();
        }

        private void ShowPage(string key)
        {
            if (PageSend == null) return;

            // Profil, sekmelerin dışında bir yüzey: son sayfa korunur, geri dönüş oraya olur.
            if (key != "profile" && _settings.LastPage != key)
            {
                _settings.LastPage = key;
                if (!App.Ephemeral) SettingsService.Save(_settings);
            }

            PageSend.Visibility     = key == "send"     ? Visibility.Visible : Visibility.Collapsed;
            PageSession.Visibility  = key == "session"  ? Visibility.Visible : Visibility.Collapsed;
            PageGames.Visibility    = key == "games"    ? Visibility.Visible : Visibility.Collapsed;
            PageMobile.Visibility   = key == "mobile"   ? Visibility.Visible : Visibility.Collapsed;
            PageHistory.Visibility  = key == "history"  ? Visibility.Visible : Visibility.Collapsed;
            PageSettings.Visibility = key == "settings" ? Visibility.Visible : Visibility.Collapsed;
            PageProfile.Visibility  = key == "profile"  ? Visibility.Visible : Visibility.Collapsed;

            // Oyunlar ve profil tam genişlik kullanır; sağ aktarım paneli gizlenir.
            RailRight.Visibility = key is "games" or "profile" ? Visibility.Collapsed : Visibility.Visible;

            if (key == "profile")
            {
                ClearNavSelection();
                SyncProfileUi();
            }

            _currentPageKey = key;
            ApplyPageTitle();

            var page = key switch
            {
                "session"  => PageSession,
                "games"    => (FrameworkElement)PageGames,
                "mobile"   => PageMobile,
                "history"  => PageHistory,
                "settings" => PageSettings,
                "profile"  => (FrameworkElement)PageProfile,
                _          => (FrameworkElement)PageSend
            };

            page.BeginAnimation(OpacityProperty, null);

            if (SystemParameters.ClientAreaAnimation)
            {
                if (page.RenderTransform is not TranslateTransform rise || rise.IsFrozen)
                {
                    rise = new TranslateTransform();
                    page.RenderTransform = rise;
                }

                rise.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0,
                    TimeSpan.FromMilliseconds(260))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });

                page.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1,
                    TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                });
            }
            else
            {
                if (page.RenderTransform is TranslateTransform rise)
                    rise.BeginAnimation(TranslateTransform.YProperty, null);

                page.Opacity = 1;
            }

            if (key == "mobile")
            {
                if (!_mobile.IsRunning) StartBridge();
                UpdateMobileUi();
            }
            else if (key == "history")
            {
                LoadHistoryIntoView();
            }
            else if (key == "games")
            {
                GamesView.SetSendAvailable(_isConnectedSession);

                if (!_gamesLoaded)
                {
                    _gamesLoaded = true;
                    _ = GamesView.RefreshAsync();
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  PENCERE
        // ═════════════════════════════════════════════════════════════════════

        private void OnWindowStateChanged(object? sender, EventArgs e)
        {
            // WindowChrome + WindowStyle=None: maximize taşmasını içeriden kapat.
            Padding = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
            => WindowState = WindowState.Minimized;

        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
            => WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;

        private void BtnCloseWindow_Click(object sender, RoutedEventArgs e) => Close();

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (PairingOverlay.Visibility == Visibility.Visible)
                {
                    BtnPairingCancel_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                }
                else if (PageProfile != null && PageProfile.Visibility == Visibility.Visible)
                {
                    if (TxtProfileName.IsKeyboardFocusWithin)
                    {
                        // Düzenlemeden çık: yazılanı geri al, odağı bırak.
                        TxtProfileName.Text = _settings.Hostname;
                        SyncProfileUi();
                        Keyboard.ClearFocus();
                    }
                    else
                    {
                        ReturnFromProfile();
                    }

                    e.Handled = true;
                }
            }
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control
                     && PageGames.Visibility == Visibility.Visible)
            {
                GamesView.FocusSearch();
                e.Handled = true;
            }
            else if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control)
            {
                BtnPickFiles_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control
                     && e.Key >= Key.D1 && e.Key <= Key.D6)
            {
                var tab = (e.Key - Key.D1) switch
                {
                    0 => RbSend,
                    1 => RbSession,
                    2 => RbGames,
                    3 => RbMobile,
                    4 => RbHistory,
                    _ => RbSettings
                };

                tab.IsChecked = true;
                e.Handled = true;
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (_closing) return;
            _closing = true;

            _isConnectedSession = false;
            _receiving = false;

            if (_glowFrameHooked)
            {
                CompositionTarget.Rendering -= OnGlowFrame;
                _glowFrameHooked = false;
            }
            try { _ambient?.Stop(this); } catch { }

            try { _settings.LastTargetIP = _connectedTargetIP; SettingsService.Save(_settings); } catch { }
            try { _sender.Cancel(); }   catch { }
            try { _receiver.Cancel(); } catch { }
            try { _pairing.Dispose(); } catch { }
            try { _discovery.Dispose(); } catch { }
            try { _mobile.Dispose(); } catch { }
            try { _net.Dispose(); } catch { }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  CİHAZ KEŞFİ
        // ═════════════════════════════════════════════════════════════════════

        private int EffectivePort =>
            _settings.Port is > 0 and < 65536 ? _settings.Port : FileTransferService.DefaultPort;

        /// <summary>Eşleştirme portu — aynı makinede ikinci örnek için CLI ile değiştirilebilir.</summary>
        private int EffectivePairPort => App.PairPortOverride ?? PairingService.PairingPort;

        /// <summary>Gönderimde kullanılan port: karşı cihazın ilan ettiği port.</summary>
        private int TargetPort =>
            _connectedTargetPort is > 0 and < 65536 ? _connectedTargetPort : EffectivePort;

        private string EffectiveDownloadDir =>
            string.IsNullOrWhiteSpace(_settings.SaveDirectory)
                ? AppSettings.DefaultSaveDir
                : _settings.SaveDirectory;

        private void StartDiscovery()
        {
            _discovery.DeviceName = _settings.Hostname;
            _discovery.AvatarId   = AvatarCatalog.Find(_settings.AvatarId).Id;
            _discovery.Start(EffectivePort, _isConnectedSession, EffectivePairPort);
            AppendLog(Loc.F("Keşif başladı · port {0}", EffectivePort));
        }

        private void UpdatePeerList(IReadOnlyList<DiscoveredPeer> peers)
        {
            _peers.Clear();
            foreach (var p in peers.OrderBy(p => p.Hostname, StringComparer.CurrentCultureIgnoreCase))
                _peers.Add(p);

            bool has = _peers.Count > 0;
            EmptyPeers.Visibility = has ? Visibility.Collapsed : Visibility.Visible;
            TxtPeerSubtitle.Text  = has
                ? (_peers.Count == 1 ? Loc.S("1 cihaz aynı ağda") : Loc.F("{0} cihaz aynı ağda", _peers.Count))
                : Loc.S("Aynı ağdaki cihazlar aranıyor…");

            if (_selectedPeer != null && !_peers.Any(p => p.IP == _selectedPeer.IP))
                ClearSelectedPeer();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            AppendLog(Loc.S("Ağ taraması yenilendi."));
            SetStatus(Loc.S("Cihazlar taranıyor…"), "info");
            StartDiscovery();
        }

        private void BtnSendToPeer_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement el || el.Tag is not DiscoveredPeer peer) return;

            SelectPeer(peer);

            if (_isConnectedSession && _connectedTargetIP == peer.IP)
            {
                ShowPage("session");
                RbSession.IsChecked = true;
                return;
            }

            if (_isConnectedSession)
            {
                SetStatus(Loc.S("Önce mevcut oturumu kapat"), "warn");
                return;
            }

            _ = BeginPairingAsync(peer);
        }

        private void SelectPeer(DiscoveredPeer peer)
        {
            _selectedPeer = peer;
            TxtTargetName.Text = string.IsNullOrEmpty(peer.Hostname) ? peer.IP : peer.Hostname;
            TxtTargetIp.Text   = peer.IP;
            SelectedTargetBar.Visibility = Visibility.Visible;
            TxtDropHint.Text = Loc.F("{0} cihazına gönderilecek — bağlanmak için dosya seç.", TxtTargetName.Text);
        }

        private void ClearSelectedPeer()
        {
            _selectedPeer = null;
            SelectedTargetBar.Visibility = Visibility.Collapsed;
            TxtDropHint.Text = Loc.S("Klasör, oyun veya 50 GB'lık tek dosya — hepsi olur.");
        }

        private void BtnClearTarget_Click(object sender, RoutedEventArgs e) => ClearSelectedPeer();

        // ═════════════════════════════════════════════════════════════════════
        //  EŞLEŞME
        // ═════════════════════════════════════════════════════════════════════

        private async Task BeginPairingAsync(DiscoveredPeer peer)
        {
            _pendingPairIp   = peer.IP;
            _pendingPairName = string.IsNullOrEmpty(peer.Hostname) ? peer.IP : peer.Hostname;
            _pendingPairPort = peer.Port;
            _pendingPairPin  = Random.Shared.Next(100000, 1000000).ToString();
            _pairOutgoing    = true;

            ShowPairingOverlay();
            AppendLog(Loc.F("{0} için eşleşme isteği gönderiliyor.", _pendingPairName));

            bool sent = await _pairing.SendRequestAsync(_pendingPairIp, _pendingPairPin, _settings.Hostname,
                                                        peer.PairPort, EffectivePairPort);

            if (!sent)
            {
                HidePairingOverlay();
                SetStatus(Loc.S("İstek gönderilemedi — güvenlik duvarı engelliyor olabilir"), "err");

                var answer = MessageBox.Show(
                    Loc.S("İstek gönderilemedi.\n\nWindows Güvenlik Duvarı bağlantıyı engelliyor olabilir. Otomatik izin kuralı eklemek ister misiniz? (Yönetici izni gerekir)"),
                    Loc.S("Bağlantı engellendi"),
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (answer == MessageBoxResult.Yes)
                {
                    bool ok = NetworkManager.EnsureFirewallRule(out string fwMessage);
                    AppendLog(fwMessage, ok ? "info" : "err");
                    SetStatus(ok
                        ? Loc.S("Güvenlik duvarı kuralı eklendi — yeniden deneyin")
                        : "Kural eklenemedi — " + fwMessage,
                        ok ? "ok" : "err");
                }
            }
        }

        private void ShowPairingOverlay()
        {
            PairingOverlay.Visibility = Visibility.Visible;

            TxtPairingHost.Text = _pairOutgoing
                ? Loc.F("{0} onayı bekleniyor", _pendingPairName)
                : Loc.F("{0} bağlanmak istiyor", _pendingPairName);
            TxtPairingIp.Text   = _pendingPairIp;
            TxtPairingPin.Text  = FormatPin(_pendingPairPin);

            PairingActions.Visibility  = _pairOutgoing ? Visibility.Collapsed : Visibility.Visible;
            BtnPairingCancel.Visibility = _pairOutgoing ? Visibility.Visible : Visibility.Collapsed;

            TxtPairingHint.Text = _pairOutgoing
                ? Loc.S("Karşı cihazda aynı kod görünüyorsa kabul et.")
                : Loc.S("Kod iki cihazda da aynıysa kabul edin.");
        }

        private void HidePairingOverlay()
        {
            PairingOverlay.Visibility = Visibility.Collapsed;
            _pendingPairIp = _pendingPairName = _pendingPairPin = "";
            _pendingPairPort = 0;
        }

        private void Pairing_Requested(object? sender, (string IP, string Hostname, string Pin, int ReplyPort) e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (_isConnectedSession)
                {
                    _ = _pairing.SendResponseAsync(e.IP, false, e.ReplyPort);
                    AppendLog(Loc.F("{0} isteği reddedildi — oturum meşgul.", e.Hostname), "warn");
                    return;
                }

                _pendingPairIp        = e.IP;
                _pendingPairName      = string.IsNullOrEmpty(e.Hostname) ? e.IP : e.Hostname;
                _pendingPairPin       = e.Pin;
                _pendingPairReplyPort = e.ReplyPort;
                _pairOutgoing         = false;

                ShowPairingOverlay();
                SetStatus(Loc.F("{0} eşleşme isteği gönderdi", _pendingPairName), "accent");
            });
        }

        private void Pairing_ResponseReceived(object? sender, (string IP, bool Accepted) e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                // HidePairingOverlay bu alanları temizler; ad ve port önce okunmalı.
                string pendingName = _pendingPairName;
                int    pendingPort = _pendingPairPort;
                HidePairingOverlay();

                if (e.Accepted)
                {
                    AppendLog(Loc.S("Eşleşme kabul edildi."));
                    StartSession(e.IP,
                        string.IsNullOrEmpty(pendingName) ? e.IP : pendingName,
                        pendingPort);
                }
                else
                {
                    AppendLog(Loc.S("Eşleşme reddedildi."), "warn");
                    SetStatus(Loc.S("Karşı cihaz isteği reddetti"), "warn");
                }
            });
        }

        private async void BtnPairingAccept_Click(object sender, RoutedEventArgs e)
        {
            string ip = _pendingPairIp;
            string name = _pendingPairName;
            int replyPort = _pendingPairReplyPort;
            HidePairingOverlay();

            await _pairing.SendResponseAsync(ip, true, replyPort);
            StartSession(ip, name);
        }

        private async void BtnPairingReject_Click(object sender, RoutedEventArgs e)
        {
            string ip = _pendingPairIp;
            int replyPort = _pendingPairReplyPort;
            HidePairingOverlay();

            await _pairing.SendResponseAsync(ip, false, replyPort);
            AppendLog(Loc.S("Eşleşme isteği reddedildi."), "warn");
            SetStatus(Loc.S("İstek reddedildi"), "warn");
        }

        private void BtnPairingCancel_Click(object sender, RoutedEventArgs e)
        {
            HidePairingOverlay();
            SetStatus(Loc.S("Eşleşme iptal edildi"), "info");
            AppendLog(Loc.S("Eşleşme isteği iptal edildi."));
        }

        // ═════════════════════════════════════════════════════════════════════
        //  OTURUM
        // ═════════════════════════════════════════════════════════════════════

        private void StartSession(string ip, string name, int peerPort = 0)
        {
            _isConnectedSession  = true;
            _connectedTargetIP   = ip;
            _connectedTargetName = string.IsNullOrEmpty(name) ? ip : name;
            _sessionStarted      = DateTime.Now;

            // Gönderim, karşı cihazın ilan ettiği portu kullanır; iki bilgisayarda
            // farklı port ayarı varsa bağlantı boşa düşmez.
            if (peerPort is <= 0 or >= 65536)
                peerPort = _peers.FirstOrDefault(p => p.IP == ip)?.Port ?? 0;

            _connectedTargetPort = peerPort is > 0 and < 65536 ? peerPort : EffectivePort;

            _settings.LastTargetIP = ip;
            SettingsService.Save(_settings);

            TxtSessName.Text  = _connectedTargetName;
            TxtSessIp.Text    = ip;
            TxtSessSince.Text = _sessionStarted.ToString("HH:mm");
            TxtSessPort.Text  = TargetPort.ToString();
            TxtSessMode.Text  = _settings.UseFlashMode
                ? Loc.F("Flash · {0} kanal", _settings.FlashConnections)
                : Loc.S("Standart");

            UpdateSessionUi();
            ShowPage("session");
            RbSession.IsChecked = true;

            SetStatus(Loc.F("{0} ile bağlantı kuruldu", _connectedTargetName), "ok");
            GamesView.SetSendAvailable(true);
            AppendLog(Loc.F("Oturum açıldı: {0} ({1})", _connectedTargetName, ip));

            if (_settings.AutoReceive)
            {
                StartReceiving();
            }
            else
            {
                // "Almaya hazır" yalnızca gerçekten dinlenirken ilan edilir.
                _discovery.SetReceivingMode(false);
            }

            if (_files.Count > 0) _ = SendQueueAsync();
        }

        private void StartReceiving()
        {
            if (!_isConnectedSession || _receiving) return;

            _receiving = true;
            _discovery.SetReceivingMode(true);
            UpdateSessionUi();
            AppendLog(Loc.F("Dinleme başladı · port {0}", EffectivePort));
            _ = Task.Run(ReceiveLoopAsync);
        }

        private void StopReceiving()
        {
            if (!_receiving) return;

            _receiving = false;
            _discovery.SetReceivingMode(false);
            try { _receiver.Cancel(); } catch { }
            UpdateSessionUi();
            AppendLog(Loc.S("Dinleme durduruldu."));
        }

        private async Task ReceiveLoopAsync()
        {
            while (_receiving && _isConnectedSession && !_closing)
            {
                string dir = EffectiveDownloadDir;

                try
                {
                    var result = await _receiver.StartReceivingAsync(dir, EffectivePort);

                    if (result.Success)
                    {
                        // Meta, dosyalar kapandıktan hemen sonra okunur: bir sonraki
                        // paket aynı kök game.json'ı ezmeden önce yakalanmalı.
                        var meta = GameTransferService.ReadMeta(dir);
                        AppendedReceived(dir, result.SavedPaths, meta);
                    }
                    else if (!_closing && _receiving)
                    {
                        AppendLog(Loc.S("[Alım] ") + result.Message, "warn");
                    }
                }
                catch (OperationCanceledException)
                {
                    // bağlantı kesildi
                }
                catch (Exception ex)
                {
                    if (!_receiving || _closing) break;
                    AppendLog(Loc.S("[Alım] ") + ex.Message, "err");
                    await Task.Delay(1200);
                }
            }
        }

        private void AppendedReceived(string dir, IReadOnlyList<string>? saved = null,
                                      GameTransferMeta? meta = null)
        {
            string peer = _connectedTargetName;

            _ = Task.Run(async () =>
            {
                // Gelen paket bir oyun mu? Kurma kararı kullanıcıya bırakılır:
                // dosyalar indirme klasöründe kalır, oyunlar sekmesinde "Kur" bekler.
                // Meta burada yeniden okunmaz: sıradaki paket kök dosyayı ezebilir.
                if (meta != null)
                {
                    var pending = new PendingGame
                    {
                        Name       = meta.Name,
                        Provider   = meta.Provider,
                        AppId      = meta.AppId,
                        Dir        = dir,
                        InstallDir = meta.InstallDir,
                        MetaJson   = GameTransferService.SerializeMeta(meta),
                        Bytes      = meta.TotalBytes,
                        Peer       = peer,
                        When       = DateTime.Now
                    };

                    string? cover = await TryFindCoverAsync(meta);
                    pending.CoverPath = cover ?? "";

                    ReceivedGameService.Add(pending);

                    _ = Dispatcher.InvokeAsync(() =>
                    {
                        GamesView.RefreshIncoming();
                        ShowArrivalToast(pending, cover);

                        AddHistory(new HistoryEntry
                        {
                            Title     = meta.Name,
                            Detail    = Loc.F("Gelen oyun · {0}", pending.ProviderName),
                            Path      = pending.StagingPath,
                            Peer      = peer,
                            Kind      = HistoryKind.Game,
                            CoverPath = cover ?? "",
                            Direction = HistoryDirection.Received,
                            Success   = true,
                            When      = DateTime.Now
                        });

                        CompleteTransferCard(true, Loc.S("Oyun alındı — kurmaya hazır"));
                        SetStatus(Loc.F("{0} alındı — kurmaya hazır", meta.Name), "ok");
                        AppendLog(Loc.F("[Oyun] {0} alındı, kurulum bekliyor.", meta.Name), "ok");
                        AutoOpenReceivedLocation(pending.StagingPath);
                    });

                    return;
                }

                _ = Dispatcher.InvokeAsync(() =>
                {
                    CompleteTransferCard(true, Loc.S("Kaydedildi: ") + dir);

                    var entry = new HistoryEntry
                    {
                        Direction = HistoryDirection.Received,
                        Peer      = peer,
                        Success   = true,
                        When      = DateTime.Now
                    };

                    if (saved is { Count: 1 })
                    {
                        entry.Title = Path.GetFileName(saved[0]);
                        entry.Detail = FormatSavedDetail(saved[0]);
                        entry.Path = saved[0];
                        entry.Kind = HistoryEntry.Classify(saved[0]);
                    }
                    else
                    {
                        string root = CommonTopFolder(dir, saved);
                        bool folder = !string.Equals(root, dir, StringComparison.OrdinalIgnoreCase);
                        int fileCount = saved?.Count ?? 0;

                        entry.Title      = folder
                            ? Path.GetFileName(root)
                            : (fileCount > 0 ? "{0} dosya" : Loc.S("Gelen dosyalar"));
                        entry.TitleCount = folder ? 0 : fileCount;
                        entry.Detail     = folder
                            ? Loc.F("{0} · klasör", peer)
                            : (fileCount > 0 ? FileTransferService.FormatSize(saved!.Sum(SafeSize)) : dir);
                        entry.Path       = folder ? root : dir;
                        entry.Kind       = folder ? HistoryKind.Folder : HistoryKind.File;
                    }

                    AddHistory(entry);
                    SetStatus(Loc.S("Dosyalar alındı"), "ok");
                    AppendLog(Loc.S("[Alındı] ") + dir, "ok");

                    if (saved is { Count: 1 })
                        AutoOpenReceivedLocation(null, saved[0]);
                    else
                        AutoOpenReceivedLocation(CommonTopFolder(dir, saved));
                });
            });
        }

        /// <summary>
        /// Gelen aktarımın konumunu Explorer'da açar. Tek dosyada dosyayı seçer,
        /// klasör/oyun paketinde ilgili klasörü açar. Ayar kapalıysa dokunmaz.
        /// </summary>
        private void AutoOpenReceivedLocation(string? folder, string? fileToSelect = null)
        {
            if (!_settings.AutoOpenOnReceive) return;

            try
            {
                string? target = null;
                string? select = null;

                if (!string.IsNullOrWhiteSpace(fileToSelect) && File.Exists(fileToSelect))
                {
                    select = fileToSelect;
                    target = fileToSelect;
                }
                else if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                {
                    target = folder;
                }

                if (target == null) return;

                string args = select != null
                    ? $"/select,\"{select}\""
                    : $"\"{target}\"";

                Process.Start(new ProcessStartInfo("explorer.exe", args)
                {
                    UseShellExecute = true
                });
                AppendLog(Loc.S("Konum açıldı: ") + (select ?? target), "ok");
            }
            catch (Exception ex)
            {
                AppendLog(Loc.S("Konum açılamadı: ") + ex.Message, "warn");
            }
        }

        private static long SafeSize(string path)
        {
            try { return new FileInfo(path).Length; }
            catch { return 0; }
        }

        private static string FormatSavedDetail(string path)
        {
            try { return FileTransferService.FormatSize(new FileInfo(path).Length); }
            catch { return ""; }
        }

        /// <summary>
        /// Alınan dosyaların hepsi tek bir üst klasördeyse o klasörü döndürür;
        /// değilse indirme kökünü. Geçmişte klasör adı ve yolu doğru görünür.
        /// </summary>
        private static string CommonTopFolder(string root, IReadOnlyList<string>? saved)
        {
            if (saved == null || saved.Count == 0) return root;

            string? top = null;
            string rootWithSep = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            foreach (string path in saved)
            {
                if (!path.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
                    return root;

                string rel = path.Substring(rootWithSep.Length);
                int sep = rel.IndexOf(Path.DirectorySeparatorChar);
                if (sep <= 0) return root;

                string first = rel.Substring(0, sep);
                if (top == null) top = first;
                else if (!string.Equals(top, first, StringComparison.OrdinalIgnoreCase)) return root;
            }

            return string.IsNullOrEmpty(top) ? root : Path.Combine(root, top);
        }

        private static async Task<string?> TryFindCoverAsync(GameTransferMeta meta)
        {
            try
            {
                var provider = GameProviderInfo.Parse(meta.Provider);
                if (provider == GameProvider.Folder) return null;

                var entry = new GameEntry
                {
                    Name        = meta.Name,
                    InstallPath = meta.InstallDir,
                    Provider    = provider,
                    AppId       = meta.AppId
                };

                return await GameCoverService.EnsureCoverAsync(entry, CancellationToken.None);
            }
            catch
            {
                return null;
            }
        }

        private void UpdateSessionUi()
        {
            if (SessionActive == null) return;

            SessionActive.Visibility = _isConnectedSession ? Visibility.Visible : Visibility.Collapsed;
            SessionEmpty.Visibility  = _isConnectedSession ? Visibility.Collapsed : Visibility.Visible;

            BtnReceiveToggle.Content = _receiving ? Loc.S("Almayı durdur") : Loc.S("Almaya başla");

            if (!_isConnectedSession) return;

            if (_receiving)
            {
                // Dinleme açıkken "Alma kapalı" yazısı ekranda kalmasın.
                if (PbSession.Value <= 0 && string.IsNullOrEmpty(TxtSessionSpeed.Text))
                {
                    TxtSessionPercent.Text = Loc.S("Dinleniyor");
                    TxtSessionSpeed.Text   = "port " + EffectivePort;
                    TxtSessionEta.Text     = Loc.S("gönderim bekleniyor");
                }
            }
            else
            {
                TxtSessionPercent.Text = Loc.S("Alma kapalı — 'Almaya başla'ya bas");
                TxtSessionSpeed.Text   = "";
                TxtSessionEta.Text     = "";
            }
        }

        private void BtnReceiveToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_receiving) StopReceiving();
            else            StartReceiving();
        }

        private void BtnDisconnect_Click(object sender, RoutedEventArgs e)
        {
            if (!_isConnectedSession) return;

            StopReceiving();
            try { _sender.Cancel(); } catch { }

            _isConnectedSession  = false;
            _connectedTargetIP   = "";
            _connectedTargetName = "";
            _connectedTargetPort = 0;
            _senderBusy          = false;

            GamesView.SetSending(false);
            _discovery.SetReceivingMode(false);
            ActiveTransferCard.Visibility = Visibility.Collapsed;
            PbSession.Value = 0;
            TxtSessionSpeed.Text = "";
            TxtSessionEta.Text = "";
            TxtSessionPercent.Text = Loc.S("Hazır");

            UpdateSessionUi();
            ShowPage("send");
            RbSend.IsChecked = true;

            GamesView.SetSendAvailable(false);

            SetStatus(Loc.S("Oturum sonlandırıldı"), "info");
            AppendLog(Loc.S("Oturum kapatıldı."));
        }

        private async void BtnPairWithPin_Click(object sender, RoutedEventArgs e)
        {
            string pin = new string((TxtPairPin.Text ?? "").Where(char.IsDigit).ToArray());

            if (pin.Length != 6)
            {
                SetStatus(Loc.S("PIN 6 haneli olmalı"), "warn");
                TxtPairPin.Focus();
                return;
            }

            // PIN karşıdan gelen isteklerde kullanılır; hedef IP yoksa istek gönderilemez.
            SetStatus(Loc.S("PIN, karşı cihazın isteğini onaylamak için kullanılır"), "info");
            AppendLog(Loc.S("PIN doğrulama: karşı cihazdan istek bekleniyor."), "warn");
            await Task.CompletedTask;
        }

        private async void BtnManualConnect_Click(object sender, RoutedEventArgs e)
        {
            string ip = (TxtManualIp.Text ?? "").Trim();

            if (!NetworkManager.IsValidIP(ip))
            {
                SetStatus(Loc.S("Geçersiz IP adresi"), "warn");
                TxtManualIp.Focus();
                return;
            }

            if (_isConnectedSession)
            {
                SetStatus(Loc.S("Önce mevcut oturumu kapat"), "warn");
                return;
            }

            await BeginPairingAsync(new DiscoveredPeer { IP = ip, Hostname = ip });
        }

        // ═════════════════════════════════════════════════════════════════════
        //  DOSYA SEÇİMİ / SÜRÜKLE-BIRAK
        // ═════════════════════════════════════════════════════════════════════

        private void DropZone_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && !_senderBusy)
                BtnPickFiles_Click(sender, e);
        }

        // İmleç, bırakma alanının cam yüzeyinde gezen bir ışık bırakır.
        private void DropZone_MouseMove(object sender, MouseEventArgs e)
        {
            if (!SystemParameters.ClientAreaAnimation) return;
            if (DropZone.ActualWidth <= 0 || DropZone.ActualHeight <= 0) return;

            var p = e.GetPosition(DropZone);
            double nx = Math.Clamp(p.X / DropZone.ActualWidth,  0, 1);
            double ny = Math.Clamp(p.Y / DropZone.ActualHeight, 0, 1);

            DropSheenBrush.Center         = new Point(nx, ny);
            DropSheenBrush.GradientOrigin = new Point(nx, ny);
            DropSheen.Opacity             = ThemeManager.Current.IsDark ? 0.45 : 0.90;
        }

        private void DropZone_MouseLeave(object sender, MouseEventArgs e)
        {
            DropSheen.BeginAnimation(OpacityProperty, new DoubleAnimation(0,
                TimeSpan.FromMilliseconds(200)));
        }

        private void BtnPickFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.S("Gönderilecek dosyaları seç"),
                Multiselect = true
            };

            if (dlg.ShowDialog() == true)
                _ = HandlePathsAsync(dlg.FileNames);
        }

        private void BtnPickFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog { Title = Loc.S("Gönderilecek klasörü seç") };
            if (dlg.ShowDialog() == true)
                _ = SendFolderAsync(dlg.FolderName);
        }

        private void AttachWindowDragHandlers()
        {
            AllowDrop = true;
            AddHandler(DragDrop.DragOverEvent,  new DragEventHandler(Window_DragOver));
            AddHandler(DragDrop.DragLeaveEvent, new DragEventHandler(Window_DragLeave));
            AddHandler(DragDrop.DropEvent,      new DragEventHandler(Window_Drop));
        }

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                DropOverlay.Visibility = Visibility.Collapsed;
                return;
            }

            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
            DropOverlay.Visibility = Visibility.Visible;
        }

        private void Window_DragLeave(object sender, DragEventArgs e)
        {
            var p = e.GetPosition(this);
            if (p.X < 0 || p.Y < 0 || p.X > ActualWidth || p.Y > ActualHeight)
                DropOverlay.Visibility = Visibility.Collapsed;
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            DropOverlay.Visibility = Visibility.Collapsed;

            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0)
                _ = HandleDropAsync(paths);
        }

        private void DropZone_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
                DropOverlay.Visibility = Visibility.Visible;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        private void DropZone_DragLeave(object sender, DragEventArgs e)
        {
            DropOverlay.Visibility = Visibility.Collapsed;
        }

        private void DropZone_Drop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            DropOverlay.Visibility = Visibility.Collapsed;

            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0)
                _ = HandleDropAsync(paths);
        }

        private async Task HandleDropAsync(string[] paths)
        {
            var files = paths.Where(File.Exists).ToList();
            var dirs  = paths.Where(Directory.Exists).ToList();

            if (files.Count == 0 && dirs.Count == 1)
            {
                await SendFolderAsync(dirs[0]);
                return;
            }

            if (dirs.Count > 0 && files.Count == 0)
            {
                await SendFolderAsync(dirs[0]);
                return;
            }

            if (dirs.Count > 0)
                AppendLog(Loc.S("Klasörler tek tek gönderilir; bu bırakmada yalnızca dosyalar alındı."), "warn");

            await HandlePathsAsync(files);
        }

        private async Task HandlePathsAsync(IEnumerable<string> paths)
        {
            var list = paths.Where(File.Exists).ToList();
            if (list.Count == 0) return;

            foreach (var p in list) AddToQueue(p);

            if (_isConnectedSession)
            {
                await SendQueueAsync();
                return;
            }

            var peer = _selectedPeer ?? (_peers.Count == 1 ? _peers[0] : null);

            if (peer == null)
            {
                SetStatus(Loc.S("Hedef seçilmedi — Keşif'te bir cihaza 'Gönder' de"), "warn");
                ShowPage("send");
                RbSend.IsChecked = true;
                OpenPairingPromptForSelection();
                return;
            }

            await BeginPairingAsync(peer);
        }

        private void OpenPairingPromptForSelection()
        {
            if (_peers.Count == 0)
                AppendLog(Loc.S("Ağda cihaz yok. Karşı tarafta Dosyaktar açık ve aynı ağda olmalı."), "warn");
            else
                AppendLog(Loc.F("{0} dosya kuyrukta — bir cihaza 'Gönder' de.", _files.Count), "warn");
        }

        /// <summary>--queue= ile verilen dosyayı kuyruğa ekler (CLI / otomasyon).</summary>
        public void EnqueueFile(string path) => AddToQueue(path);

        private void AddToQueue(string path)        {
            if (_files.Any(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase)))
                return;

            try { _files.Add(new FileEntry(path)); }
            catch (Exception ex) { AppendLog("Dosya eklenemedi: " + ex.Message, "err"); }

            UpdateQueueUi();
        }

        private void BtnRemoveQueued_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is FileEntry fe)
            {
                _files.Remove(fe);
                UpdateQueueUi();
            }
        }

        private void UpdateQueueUi()
        {
            TxtQueueCount.Text = _files.Count.ToString();
            EmptyQueue.Visibility = _files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // ═════════════════════════════════════════════════════════════════════
        //  GÖNDERİM
        // ═════════════════════════════════════════════════════════════════════

        private void BtnSessionSendFiles_Click(object sender, RoutedEventArgs e) => BtnPickFiles_Click(sender, e);

        private void BtnSessionSendFolder_Click(object sender, RoutedEventArgs e) => BtnPickFolder_Click(sender, e);

        private async Task SendQueueAsync()
        {
            if (!_isConnectedSession)
            {
                SetStatus(Loc.S("Önce bir cihazla eşleş"), "warn");
                return;
            }

            if (_senderBusy)
            {
                AppendLog(Loc.S("Zaten bir aktarım sürüyor."), "warn");
                return;
            }

            var snapshot = _files.Select(f => f.Path).Where(File.Exists).ToList();
            if (snapshot.Count == 0)
            {
                SetStatus(Loc.S("Gönderilecek dosya yok"), "warn");
                return;
            }

            long totalSize = _files.Where(f => File.Exists(f.Path)).Sum(f => f.Size);
            string sendTitle = snapshot.Count == 1
                ? Path.GetFileName(snapshot[0])
                : Loc.F("{0} dosya", snapshot.Count);

            _senderBusy = true;
            BtnCancelTransfer.IsEnabled = true;

            AnnounceSendCeremony(sendTitle, "files", totalSize);

            BeginTransferCard(sendTitle, _connectedTargetName);

            SetStatus(Loc.S("Gönderiliyor…"), "accent");

            TransferResult result;
            try
            {
                result = await _sender.SendFilesAsync(snapshot, _connectedTargetIP, TargetPort);
            }
            catch (Exception ex)
            {
                result = TransferResult.FromException(ex);
            }

            _senderBusy = false;
            BtnCancelTransfer.IsEnabled = false;

            bool cancelled = result.Outcome == TransferOutcome.Cancelled;

            if (result.Success)
            {
                long total = _files.Where(f => File.Exists(f.Path)).Sum(f => f.Size);
                CompleteTransferCard(true, Loc.S("Tamamlandı · ") + FileTransferService.FormatSize(total));
                AddHistory(new HistoryEntry
                {
                    Title     = snapshot.Count == 1 ? Path.GetFileName(snapshot[0]) : "{0} dosya",
                    TitleCount = snapshot.Count == 1 ? 0 : snapshot.Count,
                    Detail    = FileTransferService.FormatSize(total),
                    Path      = snapshot.Count == 1 ? snapshot[0] : Path.GetDirectoryName(snapshot[0]) ?? "",
                    Peer      = _connectedTargetName,
                    Kind      = snapshot.Count == 1 ? HistoryEntry.Classify(snapshot[0]) : HistoryKind.File,
                    Direction = HistoryDirection.Sent,
                    Success   = true,
                    When      = DateTime.Now
                });

                _files.Clear();
                UpdateQueueUi();
                SetStatus(Loc.S("Transfer tamamlandı"), "ok");
            }
            else if (cancelled)
            {
                CompleteTransferCard(false, Loc.S("İptal edildi"));
                SetStatus(Loc.S("Transfer iptal edildi"), "warn");
                AppendLog(Loc.S("Transfer iptal edildi."), "warn");
            }
            else
            {
                CompleteTransferCard(false, Loc.S("Başarısız"));
                AddHistory(new HistoryEntry
                {
                    Title     = snapshot.Count == 1 ? Path.GetFileName(snapshot[0]) : "{0} dosya",
                    TitleCount = snapshot.Count == 1 ? 0 : snapshot.Count,
                    Detail    = result.Message,
                    Peer      = _connectedTargetName,
                    Direction = HistoryDirection.Sent,
                    Success   = false,
                    When      = DateTime.Now
                });
                SetStatus(Loc.S("Transfer başarısız: ") + result.Message, "err");
            }
        }

        private async Task SendFolderAsync(string folder)
        {
            if (!Directory.Exists(folder))
            {
                SetStatus(Loc.S("Klasör bulunamadı"), "err");
                return;
            }

            if (!_isConnectedSession)
            {
                SetStatus(Loc.S("Klasör göndermek için önce bir cihaza bağlan"), "warn");
                return;
            }

            if (_senderBusy)
            {
                AppendLog(Loc.S("Zaten bir aktarım sürüyor."), "warn");
                return;
            }

            _senderBusy = true;
            BtnCancelTransfer.IsEnabled = true;

            string name = new DirectoryInfo(folder).Name;

            AnnounceSendCeremony(name, "folder", 0);

            BeginTransferCard(name, Loc.F("{0} · klasör", _connectedTargetName));
            SetStatus(Loc.S("Klasör taranıyor…"), "accent");

            TransferResult result;
            try
            {
                result = await _sender.SendFolderAsync(folder, _connectedTargetIP, TargetPort);
            }
            catch (Exception ex)
            {
                result = TransferResult.FromException(ex);
            }

            _senderBusy = false;
            BtnCancelTransfer.IsEnabled = false;

            if (result.Success)
            {
                CompleteTransferCard(true, Loc.S("Klasör gönderildi"));
                AddHistory(new HistoryEntry
                {
                    Title     = name,
                    Detail    = Loc.S("Klasör"),
                    Path      = folder,
                    Peer      = _connectedTargetName,
                    Kind      = HistoryKind.Folder,
                    Direction = HistoryDirection.Sent,
                    Success   = true,
                    When      = DateTime.Now
                });
                SetStatus(Loc.S("Klasör gönderildi"), "ok");
            }
            else if (result.Message.Contains("iptal", StringComparison.OrdinalIgnoreCase))
            {
                CompleteTransferCard(false, Loc.S("İptal edildi"));
                SetStatus(Loc.S("Klasör gönderimi iptal edildi"), "warn");
            }
            else
            {
                CompleteTransferCard(false, Loc.S("Başarısız"));
                SetStatus(Loc.S("Klasör gönderilemedi: ") + result.Message, "err");
            }
        }

        private void BeginTransferCard(string title, string detail)
        {
            _cardToken++;
            _flashTitle = title;
            ActiveTransferCard.Visibility = Visibility.Visible;
            TxtActiveName.Text  = title;
            TxtActiveDetail.Text = detail;
            // Tarama/bağlanma sırasında yüzde bilinmiyor: çubuk hareket eder,
            // ekran "0%'da takıldı" gibi görünmez.
            PbActive.IsIndeterminate = true;
            PbActive.Value = 0;
            TxtActivePercent.Text = "…";
            TxtActiveSpeed.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush");
            TxtActiveSpeed.Text = Loc.S("Hazırlanıyor");
        }

        private void ShowProgress(TransferProgress p, bool outgoing)
        {
            _cardToken++;
            ActiveTransferCard.Visibility = Visibility.Visible;

            TxtActiveName.Text = string.IsNullOrWhiteSpace(p.FileName)
                ? (outgoing ? Loc.S("Gönderiliyor") : Loc.S("Alınıyor"))
                : p.FileName;

            TxtActiveDetail.Text = p.TotalFiles > 1
                ? $"{p.CurrentFileIndex}/{p.TotalFiles} · {FileTransferService.FormatSize(p.BytesSent)} / {FileTransferService.FormatSize(p.TotalBytes)}"
                : FileTransferService.FormatSize(p.TotalBytes);

            PbActive.IsIndeterminate = false;
            PbActive.Value = Math.Max(0, Math.Min(100, p.Percentage));
            TxtActivePercent.Text = $"{p.Percentage:0}%";
            TxtActiveSpeed.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush");
            TxtActiveSpeed.Text = p.SpeedMBps > 0.01 ? p.SpeedMBps.ToString("0.0", Loc.Culture) + " MB/s" : "—";
        }

        private void ShowFlash(FlashProgressEventArgs p)
        {
            // Flash modunda kartı ilk ilerleme açar: alıcıda BeginTransferCard
            // çağrılmıyor, gönderen de aynı kartı kullanıyor.
            ActiveTransferCard.Visibility = Visibility.Visible;

            // Başlık kök klasör adıdır ("QA Test Game"); iç dosya yolu değil.
            // Böylece 70 dosyalık oyunda başlık her parçada değişmez, alıcıda
            // da gönderenle aynı ad görünür. __dosyaktar iç klasörü atlanır.
            string raw = p.FileName ?? "";
            if (!string.IsNullOrWhiteSpace(raw))
            {
                string normalized = raw.Replace('/', '\\').TrimStart('\\');
                int cut = normalized.IndexOf('\\');
                string top = cut > 0 ? normalized[..cut] : normalized;
                if (!string.Equals(top, "__dosyaktar", StringComparison.OrdinalIgnoreCase))
                    _flashTitle = top;
            }

            TxtActiveName.Text = string.IsNullOrWhiteSpace(_flashTitle)
                ? Loc.S("Flash aktarımı")
                : _flashTitle;

            string parts = p.FileCount > 0
                ? $"{p.CompletedFiles}/{p.FileCount} · "
                : "";

            string size = p.TotalBytes > 0
                ? $"{FileTransferService.FormatSize(p.TotalBytesReceived)} / {FileTransferService.FormatSize(p.TotalBytes)} · "
                : "";

            TxtActiveDetail.Text = parts + size + Loc.F("Flash · {0} kanal", p.ActiveConnections);

            PbActive.IsIndeterminate = false;
            PbActive.Value = Math.Max(0, Math.Min(100, p.OverallPercentage));
            TxtActivePercent.Text = $"{p.OverallPercentage:0}%";

            TxtActiveSpeed.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush");
            TxtActiveSpeed.Text = p.SpeedMBps > 0.01
                ? p.SpeedMBps.ToString("0.0", Loc.Culture) + " MB/s"
                : "—";
        }

        private void CompleteTransferCard(bool ok, string message, int holdMs = 3200)
        {
            int token = ++_cardToken;

            PbActive.IsIndeterminate = false;
            TxtActivePercent.Text = ok ? "100%" : "—";
            if (ok) PbActive.Value = 100;

            TxtActiveSpeed.SetResourceReference(TextBlock.ForegroundProperty, ok ? "SuccessBrush" : "DangerBrush");
            TxtActiveSpeed.Text = ok ? Loc.S("Tamamlandı") : message;
            TxtActiveDetail.Text = message;

            _ = HideCardLaterAsync(token, holdMs);
        }

        private async Task HideCardLaterAsync(int token, int holdMs)
        {
            await Task.Delay(holdMs);
            if (token != _cardToken || _closing) return;

            ActiveTransferCard.Visibility = Visibility.Collapsed;
            PbActive.IsIndeterminate = false;
            PbActive.Value = 0;
        }

        private void BtnCancelTransfer_Click(object sender, RoutedEventArgs e)
        {
            if (!_senderBusy)
            {
                ActiveTransferCard.Visibility = Visibility.Collapsed;
                PbActive.Value = 0;
                return;
            }

            try { _sender.Cancel(); } catch { }
            _sendQueueCancelRequested = true;
            SetStatus(Loc.S("İptal isteği gönderildi…"), "warn");
        }

        // ═════════════════════════════════════════════════════════════════════
        //  OYUN TAŞIMA
        // ═════════════════════════════════════════════════════════════════════

        private void BtnGameTransfer_Click(object sender, RoutedEventArgs e)
        {
            ShowPage("games");
            RbGames.IsChecked = true;
        }

        private enum SendOutcome { Success, Failed, Cancelled, Connection }

        private bool _sendQueueCancelRequested;

        /// <summary>
        /// Seçilen oyunları sırayla gönderir. Her oyun kendi bağlantısını kurar;
        /// alıcı paketi bitirince dinleyicisini yeniden açar. Bağlantı koparsa
        /// kuyruk durur, tek oyunluk hata ise sonraki oyunla devam eder.
        /// </summary>
        private async Task SendGamesAsync(IReadOnlyList<GameEntry> games)
        {
            if (games.Count == 0) return;

            if (!_isConnectedSession)
            {
                SetStatus(Loc.S("Oyun göndermek için önce bir cihaza bağlan"), "warn");
                return;
            }

            if (_senderBusy)
            {
                SetStatus(Loc.S("Zaten bir aktarım sürüyor — bitmesini bekle"), "warn");
                return;
            }

            _senderBusy = true;
            _sendQueueCancelRequested = false;
            BtnCancelTransfer.IsEnabled = true;
            GamesView.SetSending(true);

            int sent = 0;
            int failed = 0;
            bool cancelled = false;
            bool connectionLost = false;

            try
            {
                for (int i = 0; i < games.Count; i++)
                {
                    if (_sendQueueCancelRequested || _closing)
                    {
                        cancelled = true;
                        break;
                    }

                    // Alıcı paketi bitirip dinleyicisini yeniden kurar; aradaki
                    // boşlukta bağlantı reddedilmesin diye kısa bir nefes.
                    if (i > 0) await Task.Delay(400);
                    if (_sendQueueCancelRequested)
                    {
                        cancelled = true;
                        break;
                    }

                    var outcome = await SendOneGameAsync(games[i], i + 1, games.Count);

                    if (outcome == SendOutcome.Success)
                    {
                        sent++;
                        continue;
                    }

                    if (outcome == SendOutcome.Cancelled)
                    {
                        cancelled = true;
                        break;
                    }

                    if (outcome == SendOutcome.Connection)
                    {
                        connectionLost = true;
                        break;
                    }

                    failed++;
                }
            }
            finally
            {
                _senderBusy = false;
                _sendQueueCancelRequested = false;
                BtnCancelTransfer.IsEnabled = false;
                GamesView.SetSending(false);
            }

            if (games.Count <= 1) return;

            if (cancelled)
                SetStatus(Loc.F("{0}/{1} oyun gönderildi — iptal edildi", sent, games.Count), "warn");
            else if (connectionLost)
                SetStatus(Loc.F("{0}/{1} oyun gönderildi — bağlantı koptu", sent, games.Count), "warn");
            else if (failed == 0)
                SetStatus(Loc.F("{0} oyun gönderildi", sent), "ok");
            else
                SetStatus(Loc.F("{0} oyun gönderildi · {1} gönderilemedi", sent, failed), "warn");
        }

        private async Task<SendOutcome> SendOneGameAsync(GameEntry game, int index, int total)
        {
            bool multi = total > 1;

            if (multi)
                SetStatus(Loc.F("{0}/{1} · {2} hazırlanıyor…", index, total, game.Name), "accent");

            AnnounceSendCeremony(game.Name, "game", game.SizeBytes);

            BeginTransferCard(game.Name, multi
                ? Loc.F("{0} · oyun {1}/{2}", _connectedTargetName, index, total)
                : _connectedTargetName + " · oyun");
            SetStatus(Loc.S("Oyun hazırlanıyor…"), "accent");
            AppendLog(Loc.F("{0} gönderiliyor ({1})…", game.Name, game.ProviderName));

            TransferResult result;
            try
            {
                result = await GameTransferService.SendAsync(
                    _sender, game, _connectedTargetIP, TargetPort, game.SizeBytes);
            }
            catch (Exception ex)
            {
                result = TransferResult.FromException(ex);
            }

            if (result.Success)
            {
                CompleteTransferCard(true, multi
                    ? Loc.F("Oyun gönderildi ({0}/{1})", index, total)
                    : Loc.S("Oyun gönderildi"));

                AddHistory(new HistoryEntry
                {
                    Title     = game.Name,
                    Detail    = game.ProviderName,
                    Path      = game.InstallPath,
                    Peer      = _connectedTargetName,
                    Kind      = HistoryKind.Game,
                    CoverPath = game.CoverPath ?? "",
                    Direction = HistoryDirection.Sent,
                    Success   = true,
                    When      = DateTime.Now
                });

                SetStatus(multi
                    ? Loc.F("{0}/{1} · {2} gönderildi", index, total, game.Name)
                    : Loc.S("Oyun gönderildi"), "ok");
                AppendLog(Loc.F("{0} gönderildi.", game.Name), "ok");
                return SendOutcome.Success;
            }

            if (result.Outcome == TransferOutcome.Cancelled)
            {
                CompleteTransferCard(false, Loc.S("İptal edildi"));
                SetStatus(Loc.S("Oyun gönderimi iptal edildi"), "warn");
                return SendOutcome.Cancelled;
            }

            bool connectionFailure = IsConnectionFailure(result);

            // Hata kartı kaybolmadan kalır; kullanıcı ne olduğunu ve ne yapacağını görür.
            CompleteTransferCard(false, connectionFailure ? Loc.S("Bağlantı kurulamadı") : Loc.S("Gönderilemedi"), 9000);

            AddHistory(new HistoryEntry
            {
                Title     = game.Name,
                Detail    = result.Message,
                Path      = game.InstallPath,
                Peer      = _connectedTargetName,
                Kind      = HistoryKind.Game,
                CoverPath = game.CoverPath ?? "",
                Direction = HistoryDirection.Sent,
                Success   = false,
                When      = DateTime.Now
            });

            SetStatus(Loc.S("Oyun gönderilemedi: ") + result.Message, "err");
            AppendLog(result.Message, "err");

            if (connectionFailure)
            {
                ShowConnectionGuidance(result.Message);
                return SendOutcome.Connection;
            }

            return SendOutcome.Failed;
        }

        private static bool IsConnectionFailure(TransferResult result) =>
            result.Outcome == TransferOutcome.Connection;

        /// <summary>
        /// Bağlantı kurulamadığında "öylece kaldı" hissini bitirir: hangi adresin
        /// yanıt vermediğini ve karşı bilgisayarda sırayla ne yapılacağını söyler.
        /// </summary>
        private void ShowConnectionGuidance(string detail)
        {
            string text = Loc.F(
                "Bağlantı kurulamadı.\n\n{0} ({1}:{2}) yanıt vermiyor.\n\nKarşı bilgisayarda:\n1. Dosyaktar'ı yönetici olarak aç.\n2. Oturum sekmesinde \"Almaya başla\"ya bas.\n3. Güvenlik duvarı sorduysa \"İzin ver\"i seç.\n\nAyrıntı: {3}",
                _connectedTargetName, _connectedTargetIP, TargetPort, detail);

            // Modal kapanırken fare bırakması alttaki oyun kartına "tıklama"
            // olarak geçebiliyor: liste kapalıyken Tamam'a basılır, sonra seçim
            // geri yüklenir. Kullanıcı hiçbir şey kaybetmez.
            var selected = GamesView.SelectedGames;
            GamesView.IsHitTestVisible = false;
            try
            {
                MessageBox.Show(this, text, Loc.S("Oyun gönderilemedi"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    GamesView.IsHitTestVisible = true;
                    GamesView.SelectGames(selected);
                }), DispatcherPriority.Background);
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  MOBİL KÖPRÜ
        // ═════════════════════════════════════════════════════════════════════

        private void StartBridge()
        {
            try
            {
                _mobile.DeviceName = _settings.Hostname;
                _mobile.SaveFolder = EffectiveDownloadDir;
                _mobile.Start(MobileServer.DefaultPort);


                UpdateMobileUi();
                SetStatus(Loc.S("Mobil köprü açık"), "ok");
                AppendLog(Loc.F("Mobil köprü: {0}", _mobile.BaseUrl));
            }
            catch (Exception ex)
            {

                UpdateMobileUi();
                SetStatus(Loc.S("Mobil köprü açılamadı"), "err");
                AppendLog(Loc.S("Mobil köprü hatası: ") + ex.Message, "err");
            }
        }

        private void BtnToggleBridge_Click(object sender, RoutedEventArgs e)
        {
            if (_mobile.IsRunning)
            {
                _mobile.Stop();
                SetStatus(Loc.S("Mobil köprü kapatıldı"), "info");
                AppendLog(Loc.S("Mobil köprü kapatıldı."));
            }
            else
            {
                StartBridge();
            }

            UpdateMobileUi();
            RefreshSessions();
        }

        private void UpdateMobileUi()
        {
            if (TxtBridgeState == null) return;

            bool on = _mobile.IsRunning;

            TxtStatusMobile.Text = Loc.S(on ? Loc.S("Mobil köprü: açık") : Loc.S("Mobil köprü: kapalı"));

            TxtBridgeState.Text = Loc.S(on ? Loc.S("Yayında") : Loc.S("Kapalı"));
            TxtBridgeState.SetResourceReference(TextBlock.ForegroundProperty, on ? "SuccessBrush" : "TextMutedBrush");
            BridgeDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, on ? "SuccessBrush" : "TextMutedBrush");

            BtnToggleBridge.Content = Loc.S(on ? Loc.S("Köprüyü kapat") : Loc.S("Köprüyü aç"));
            BtnToggleBridge.Style = (Style)FindResource(on ? "SecondaryButton" : "PrimaryButton");

            TxtMobilePin.Text = on ? FormatPin(_mobile.Pin) : "— — —";

            if (on)
            {
                TxtMobileUrl.Text = _mobile.BaseUrl;
                TxtMobileIp.Text  = Loc.F("{0} · port {1}", _mobile.IpAddress, _mobile.Port);
                ImgQr.Source      = MakeQr(_mobile.BaseUrl);
            }
            else
            {
                TxtMobileUrl.Text = "http://—";
                TxtMobileIp.Text  = Loc.S("Köprü kapalı — açınca adres oluşur");
                ImgQr.Source      = null;
            }
        }

        private void RefreshMobileCode()
        {
            if (TxtMobilePin == null) return;
            TxtMobilePin.Text = _mobile.IsRunning ? FormatPin(_mobile.Pin) : "— — —";
        }

        private void BtnNewPin_Click(object sender, RoutedEventArgs e)
        {
            if (!_mobile.IsRunning) StartBridge();

            if (_mobile.IsRunning)
            {
                _mobile.RefreshPin();
                UpdateMobileUi();
                SetStatus(Loc.S("Yeni bağlantı kodu üretildi"), "ok");
            }
        }

        private void BtnCopyUrl_Click(object sender, RoutedEventArgs e)
        {
            if (!_mobile.IsRunning)
            {
                SetStatus(Loc.S("Köprü kapalı — adres yok"), "warn");
                return;
            }

            CopyToClipboard(_mobile.BaseUrl, Loc.S("Adres kopyalandı"));
        }

        private void BtnCopyIp_Click(object sender, RoutedEventArgs e)
        {
            string ip = _mobile.IsRunning ? _mobile.IpAddress : NetworkManager.GetLocalIP();
            CopyToClipboard(ip, Loc.S("IP kopyalandı"));
        }

        private void BtnDisconnectMobile_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is MobileSession session)
            {
                _mobile.Disconnect(session);
                RefreshSessions();
                AppendLog(Loc.F("Telefon bağlantısı kesildi: {0}", session.Name));
            }
        }

        private void RefreshSessions()
        {
            if (MobileSessionsList == null) return;

            var list = _mobile.Sessions;

            _sessions.Clear();
            foreach (var s in list) _sessions.Add(s);

            TxtMobileCount.Text = _sessions.Count.ToString();
            EmptyMobileSessions.Visibility = _sessions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnMobileFileReceived(SharedFile file)
        {
            AddHistory(new HistoryEntry
            {
                Title     = file.Name,
                Detail    = Loc.F("Telefondan alındı · {0}", file.SizeText),
                Path      = file.Path,
                Direction = HistoryDirection.Received,
                Success   = true,
                When      = DateTime.Now
            });

            AppendLog(Loc.F("Telefondan dosya alındı: {0} ({1})", file.Name, file.SizeText), "ok");
            SetStatus(Loc.F("Telefondan alındı: {0}", file.Name), "ok");
        }

        private void OnMobileTransfer(MobileTransfer t)
        {
            // Bitiş her zaman işlenir; 600 ms kısıtı son "tamamlandı" olayını yutarsa
            // durum çubuğu %0'da asılı kalıyordu.
            if (!t.Active)
            {
                if (string.IsNullOrEmpty(t.Name)) return;

                bool complete = t.Total <= 0 || t.Bytes >= t.Total;

                if (t.Direction == "down")
                {
                    if (complete)
                        SetStatus(Loc.F("Telefona gönderildi: {0} · {1}", t.Name, FileTransferService.FormatSize(t.Bytes)), "ok");
                    else
                        SetStatus(Loc.F("Telefona gönderim durdu: {0}", t.Name), "warn");
                }
                else if (!complete)
                {
                    // Tamamlanan alımların durum metnini OnMobileFileReceived yazar.
                    SetStatus(Loc.F("Telefondan alım durdu: {0}", t.Name), "warn");
                }
                return;
            }

            // Köprü her parçada haber verir — arayüzü saniyede bir tazele.
            var now = DateTime.UtcNow;
            if (now - _lastMobileUiTick < TimeSpan.FromMilliseconds(600)) return;
            _lastMobileUiTick = now;

            string dir = t.Direction == "down" ? Loc.S("Telefona gönderiliyor") : Loc.S("Telefondan alınıyor");
            SetStatus($"{dir}: {t.Name} · {t.Percent}%", "accent");
        }

        private void BtnAddShared_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.S("Telefona açılacak dosyalar"),
                Multiselect = true
            };

            if (dlg.ShowDialog() != true) return;

            foreach (var path in dlg.FileNames)
            {
                var file = _mobile.AddSharedFile(path);
                if (file != null) _shared.Add(file);
            }

            UpdateSharedUi();
            SetStatus(Loc.F("{0} dosya telefona açık", _shared.Count), "ok");
        }

        private void BtnRemoveShared_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is SharedFile file)
            {
                _mobile.RemoveSharedFile(file.Id);
                _shared.Remove(file);
                UpdateSharedUi();
            }
        }

        private void UpdateSharedUi()
        {
            if (SharedFilesList == null) return;

            TxtSharedCount.Text = _shared.Count == 0
                ? Loc.S("0 dosya")
                : Loc.F("{0} dosya", _shared.Count);
            EmptyShared.Visibility = _shared.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // ═════════════════════════════════════════════════════════════════════
        //  GEÇMİŞ
        // ═════════════════════════════════════════════════════════════════════

        private void LoadHistoryIntoView()
        {
            if (HistoryList == null) return;

            _history.Clear();
            foreach (var entry in HistoryService.Load())
                _history.Add(entry);

            RefreshHistoryView();
        }

        private void AddHistory(HistoryEntry entry)
        {
            HistoryService.Add(entry);

            _history.Insert(0, entry);
            if (_history.Count > 250) _history.RemoveAt(_history.Count - 1);

            RefreshHistoryView();
        }

        private void RefreshHistoryView()
        {
            _historyView?.Refresh();
            UpdateHistoryUi();
        }

        private bool HistoryVisible(object item)
        {
            if (item is not HistoryEntry entry) return false;

            bool kindOk = _historyFilter switch
            {
                "sent"     => entry.Direction == HistoryDirection.Sent,
                "received" => entry.Direction == HistoryDirection.Received,
                "games"    => entry.Kind == HistoryKind.Game,
                _          => true
            };

            if (!kindOk) return false;
            if (_historyQuery.Length == 0) return true;

            return Contains(entry.TitleText, _historyQuery)
                || Contains(entry.DetailText, _historyQuery)
                || Contains(entry.Peer, _historyQuery)
                || Contains(entry.Path, _historyQuery);
        }

        private static bool Contains(string? text, string query) =>
            !string.IsNullOrEmpty(text) &&
            text.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;

        private void HistoryFilter_Checked(object sender, RoutedEventArgs e)
        {
            if (!_initialized) return;
            if ((sender as FrameworkElement)?.Tag is not string filter) return;

            _historyFilter = filter;
            RefreshHistoryView();
        }

        private void TxtHistorySearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_initialized) return;

            _historyQuery = (TxtHistorySearch.Text ?? "").Trim();
            RefreshHistoryView();
        }

        private void UpdateHistoryUi()
        {
            if (EmptyHistory == null) return;

            int total   = _history.Count;
            int visible = 0;
            if (_historyView != null)
                foreach (var _ in _historyView) visible++;

            bool filtering = _historyFilter != "all" || _historyQuery.Length > 0;
            bool empty     = visible == 0;

            EmptyHistory.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;

            if (TxtEmptyHistoryTitle != null)
                TxtEmptyHistoryTitle.Text = filtering && total > 0
                    ? Loc.S("Eşleşen kayıt yok")
                    : Loc.S("Henüz aktarım yok");

            if (TxtEmptyHistorySub != null)
                TxtEmptyHistorySub.Text = filtering && total > 0
                    ? Loc.S("Arama veya filtreyi değiştir.")
                    : Loc.S("İlk dosyanı gönderdiğinde burada görünecek.");

            if (BtnClearHistory != null) BtnClearHistory.IsEnabled = total > 0;
        }

        // ── Geçmiş satırı: konumu aç ───────────────────────────────────────

        private void HistoryRow_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement { DataContext: HistoryEntry entry } row) return;

            row.Focus();

            if (e.ClickCount == 2) RevealHistoryEntry(entry);
        }

        private void HistoryRow_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter && e.Key != Key.Space) return;
            if (sender is FrameworkElement { DataContext: HistoryEntry entry })
            {
                e.Handled = true;
                RevealHistoryEntry(entry);
            }
        }

        /// <summary>
        /// Kaydın dosyasını Explorer'da seçer. Dosya silinmişse klasörünü,
        /// o da yoksa kaydın tuttuğu yolu açmayı dener.
        /// </summary>
        private void RevealHistoryEntry(HistoryEntry entry)
        {
            string path = LocationOf(entry);

            if (path.Length == 0)
            {
                SetStatus(Loc.S("Bu kayıt için dosya konumu yok"), "warn");
                return;
            }

            try
            {
                if (File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"")
                    {
                        UseShellExecute = true
                    });
                    SetStatus(Loc.S("Konum açıldı: ") + Path.GetFileName(path), "ok");
                    return;
                }

                string? folder = Directory.Exists(path) ? path : Path.GetDirectoryName(path);

                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"")
                    {
                        UseShellExecute = true
                    });
                    SetStatus(Loc.S("Klasör açıldı: ") + folder, "ok");
                    return;
                }

                SetStatus(Loc.S("Dosya artık yerinde değil"), "warn");
            }
            catch (Exception ex)
            {
                SetStatus(Loc.S("Konum açılamadı: ") + ex.Message, "err");
            }
        }

        /// <summary>
        /// Yeni kayıtlarda tam yol tutulur. Eski kayıtlarda yol yok; ayrıntı
        /// alanı bir sürücü yoluyla başlıyorsa o kullanılır.
        /// </summary>
        private static string LocationOf(HistoryEntry entry)
        {
            if (!string.IsNullOrWhiteSpace(entry.Path)) return entry.Path;

            string detail = entry.Detail ?? "";
            return detail.Length > 2 && detail[1] == ':' ? detail : "";
        }

        private void BtnClearHistory_Click(object sender, RoutedEventArgs e)
        {
            if (_history.Count == 0) return;

            if (MessageBox.Show(Loc.S("Transfer geçmişi silinsin mi?"), Loc.S("Geçmişi temizle"),
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            HistoryService.Clear();
            _history.Clear();
            RefreshHistoryView();
            SetStatus(Loc.S("Geçmiş temizlendi"), "info");
        }

        // ═════════════════════════════════════════════════════════════════════
        //  GÖNDERİM TÖRENİ — iki bilgisayarda aynı anda
        // ═════════════════════════════════════════════════════════════════════

        private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

        /// <summary>
        /// Aktarım başlamadan önce ağa "şimdi gönderiyorum" sinyali yayınlar ve
        /// kendi törenini oynatır. Karşı cihaz aynı sinyalle töreni başlatır;
        /// böylece iki ekranda da aynı an yaşanır.
        /// </summary>
        private void AnnounceSendCeremony(string title, string kind, long bytes)
        {
            string id = Guid.NewGuid().ToString("N")[..8];
            _lastCeremonyId = id;

            _discovery.AnnounceSendIntent(new SendIntentEventArgs
            {
                SenderName = _settings.Hostname,
                SenderIP   = NetworkManager.GetLocalIP(),
                AvatarId   = _settings.AvatarId,
                Title      = title,
                Kind       = kind,
                Bytes      = bytes,
                TransferId = id
            });

            PlaySendCeremony(title, _connectedTargetName, _settings.AvatarId, outgoing: true);
        }

        private void OnRemoteSendIntent(SendIntentEventArgs intent)
        {
            if (_closing || !_isConnectedSession) return;
            if (string.IsNullOrEmpty(intent.TransferId)) return;
            if (string.Equals(intent.TransferId, _lastCeremonyId, StringComparison.Ordinal)) return;

            // Eşleşilen cihaz mı? Önce süreç kimliği (birden çok ağ kartı olabilir),
            // kimlik yoksa IP karşılaştırması.
            var peer = _peers.FirstOrDefault(p => p.IP == _connectedTargetIP);

            bool fromPeer = !string.IsNullOrEmpty(intent.SenderInstance) && peer != null
                ? string.Equals(intent.SenderInstance, peer.InstanceId, StringComparison.Ordinal)
                : string.Equals(intent.SenderIP, _connectedTargetIP, StringComparison.Ordinal);

            if (!fromPeer) return;

            _lastCeremonyId = intent.TransferId;

            string title = string.IsNullOrWhiteSpace(intent.Title)
                ? Loc.S("Dosyalar")
                : intent.Title;

            string sub = string.IsNullOrWhiteSpace(intent.SenderName)
                ? _connectedTargetName
                : intent.SenderName;

            PlaySendCeremony(title, sub, intent.AvatarId, outgoing: false);
        }

        /// <summary>
        /// Tören: kart belirir, kâğıt uçak iz bırakarak sağa süzülür, kart
        /// söner ve her iki taraf Keşif sayfasına döner. Hareket azaltma açıksa
        /// sade, statik bir kart gösterilir.
        /// </summary>
        private async void PlaySendCeremony(string title, string subtitle, string avatarId, bool outgoing)
        {
            if (CeremonyOverlay == null || _closing) return;

            int token = ++_ceremonyToken;

            CeremonyOverlay.Visibility   = Visibility.Visible;
            CeremonyAvatar.AvatarId      = AvatarCatalog.Find(avatarId).Id;
            TxtCeremonyEyebrow.Text      = Loc.S(outgoing ? "GÖNDERİLİYOR" : "GELİYOR");
            TxtCeremonyTitle.Text        = title;
            TxtCeremonySub.Text          = subtitle;

            var easeOut = new CubicEase { EasingMode = EasingMode.EaseOut };

            if (!SystemParameters.ClientAreaAnimation)
            {
                CeremonyDim.Opacity      = 1;
                CeremonyCard.Opacity     = 1;
                CeremonyPlane.Opacity    = 1;
                CeremonyTrail.Opacity    = 0.8;
                CeremonyGlow.Opacity     = 0.6;
                CeremonyPlaneMove.X      = 34;
                CeremonyPlaneRotate.Angle = 0;
                CeremonyScale.ScaleX     = 1;
                CeremonyScale.ScaleY     = 1;

                await Task.Delay(1100);
            }
            else
            {
                CeremonyDim.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ms(180)));
                CeremonyCard.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ms(220)));
                CeremonyScale.BeginAnimation(ScaleTransform.ScaleXProperty,
                    new DoubleAnimation(0.94, 1, Ms(280)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 } });
                CeremonyScale.BeginAnimation(ScaleTransform.ScaleYProperty,
                    new DoubleAnimation(0.94, 1, Ms(280)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 } });

                CeremonyPlane.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ms(180)));
                CeremonyPlaneMove.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(-96, 150, Ms(780)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
                CeremonyPlaneRotate.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(-8, 14, Ms(780)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });

                var trail = new DoubleAnimationUsingKeyFrames();
                trail.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                trail.KeyFrames.Add(new LinearDoubleKeyFrame(0.9, KeyTime.FromTimeSpan(Ms(240))));
                trail.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(Ms(900))));
                CeremonyTrail.BeginAnimation(OpacityProperty, trail);

                var glow = new DoubleAnimationUsingKeyFrames();
                glow.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                glow.KeyFrames.Add(new LinearDoubleKeyFrame(0.85, KeyTime.FromTimeSpan(Ms(260))));
                glow.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(Ms(900))));
                CeremonyGlow.BeginAnimation(OpacityProperty, glow);
                CeremonyGlow.BeginAnimation(Canvas.LeftProperty,
                    new DoubleAnimation(-6, 140, Ms(780)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });

                await Task.Delay(1050);

                if (token != _ceremonyToken || _closing) return;

                CeremonyCard.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, Ms(200)));
                CeremonyDim.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, Ms(220)) { EasingFunction = easeOut });

                await Task.Delay(230);
            }

            if (token != _ceremonyToken || _closing) return;

            CeremonyOverlay.Visibility = Visibility.Collapsed;
            CeremonyCard.Opacity = 0;
            CeremonyDim.Opacity  = 0;

            // Tören, kullanıcıyı Keşif sayfasına geri getirir.
            if (RbSend != null && !_closing)
            {
                ShowPage("send");
                RbSend.IsChecked = true;
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  GELEN OYUN — bildirim + tek tıkla kurulum
        // ═════════════════════════════════════════════════════════════════════

        private void ShowArrivalToast(PendingGame game, string? coverPath)
        {
            if (ToastHost == null) return;

            _toastGame = game;
            int token = ++_toastToken;

            var peer = _peers.FirstOrDefault(p => p.IP == _connectedTargetIP);
            ToastAvatar.AvatarId = peer?.AvatarId ?? _settings.AvatarId;

            TxtToastTitle.Text  = Loc.S("Oyun alındı");
            TxtToastDetail.Text = game.Bytes > 0
                ? Loc.F("{0} · {1} · kurmaya hazır", game.Name, game.SizeText)
                : Loc.F("{0} · kurmaya hazır", game.Name);

            BtnToastAction.Content = Loc.S("Kur");
            ToastHost.Visibility   = Visibility.Visible;

            if (SystemParameters.ClientAreaAnimation)
            {
                ArrivalToast.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ms(200)));
                ToastOffset.BeginAnimation(TranslateTransform.YProperty,
                    new DoubleAnimation(-14, 0, Ms(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            }
            else
            {
                ArrivalToast.Opacity = 1;
                ToastOffset.Y = 0;
            }

            _ = HideToastLaterAsync(token, 9000);
        }

        private async Task HideToastLaterAsync(int token, int holdMs)
        {
            await Task.Delay(holdMs);
            if (token != _toastToken || _closing) return;

            HideArrivalToast();
        }

        private void HideArrivalToast()
        {
            if (ToastHost == null) return;

            _toastToken++;

            if (!SystemParameters.ClientAreaAnimation || ToastHost.Visibility != Visibility.Visible)
            {
                ToastHost.Visibility = Visibility.Collapsed;
                ArrivalToast.Opacity = 0;
                return;
            }

            var fade = new DoubleAnimation(ArrivalToast.Opacity, 0, Ms(170));
            fade.Completed += (_, _) =>
            {
                ToastHost.Visibility = Visibility.Collapsed;
                ArrivalToast.Opacity = 0;
            };
            ArrivalToast.BeginAnimation(OpacityProperty, fade);
        }

        private void BtnToastClose_Click(object sender, RoutedEventArgs e) => HideArrivalToast();

        private async void BtnToastAction_Click(object sender, RoutedEventArgs e)
        {
            var game = _toastGame;
            HideArrivalToast();

            if (game != null)
                await InstallPendingGameAsync(game);
        }

        /// <summary>
        /// Gelen oyun paketini platforma kurar. Paket tanınmazsa kayıt korunur:
        /// kullanıcı oyunlar sekmesinden "Kur"a yeniden basabilir.
        /// </summary>
        private async Task InstallPendingGameAsync(PendingGame game)
        {
            if (_installingPending) return;

            _installingPending = true;
            SetStatus(Loc.F("{0} kuruluyor…", game.Name), "accent");

            try
            {
                var result = await Task.Run(() => GameTransferService.Install(game.Dir, game.MetaJson, keepMetaOnFailure: true));

                if (result.Registered)
                {
                    ReceivedGameService.Remove(game.StagingPath);
                    GamesView.RefreshIncoming();

                    AddHistory(new HistoryEntry
                    {
                        Title     = game.Name,
                        Detail    = result.Message,
                        Path      = result.TargetPath ?? game.Dir,
                        Peer      = game.Peer,
                        Kind      = HistoryKind.Game,
                        CoverPath = game.CoverPath ?? "",
                        Direction = HistoryDirection.Received,
                        Success   = true,
                        When      = DateTime.Now
                    });

                    SetStatus(Loc.F("{0} kuruldu", game.Name), "ok");
                    AppendLog(result.Message, "ok");
                    _ = GamesView.RefreshAsync();
                }
                else
                {
                    SetStatus(result.Message, "warn");
                    AppendLog(result.Message, "warn");
                }
            }
            catch (Exception ex)
            {
                SetStatus(Loc.S("Kurulum başarısız: ") + ex.Message, "err");
                AppendLog(Loc.S("Kurulum başarısız: ") + ex.Message, "err");
            }
            finally
            {
                _installingPending = false;
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  TEMA
        // ═════════════════════════════════════════════════════════════════════

        private void BuildThemeGallery()
        {
            if (ThemeGallery == null) return;

            ThemeGallery.Children.Clear();

            var current = ThemeManager.Normalize(_settings.Theme);
            var tileStyle = (Style)FindResource("ThemeTile");

            foreach (var palette in ThemeManager.Palettes)
            {
                var tile = new RadioButton
                {
                    GroupName = "theme",
                    Style     = tileStyle,
                    Tag       = palette.Name,
                    ToolTip   = Loc.S(palette.Description),
                    Content   = BuildThemeSwatch(palette),
                    IsChecked = palette.Id == current
                };

                System.Windows.Automation.AutomationProperties.SetName(tile, palette.Name);
                System.Windows.Automation.AutomationProperties.SetHelpText(tile, Loc.S(palette.Description));
                System.Windows.Automation.AutomationProperties.SetAutomationId(tile, "RbTheme_" + palette.Id);

                var captured = palette;
                tile.Checked += (_, _) => ApplyTheme(captured);
                ThemeGallery.Children.Add(tile);
            }

            TxtActiveTheme.Text = ThemeManager.Find(current).Name;
        }

        private static FrameworkElement BuildThemeSwatch(ThemePalette p)
        {
            var surface = new LinearGradientBrush(p.Background, p.Surface, new Point(0, 0), new Point(1, 1));
            var accent  = new LinearGradientBrush(p.Accent, p.Accent2, new Point(0, 0), new Point(1, 1));

            var host = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background   = surface,
                BorderBrush  = new SolidColorBrush(p.Border),
                BorderThickness = new Thickness(1)
            };

            var chip = new Border
            {
                Width  = 40,
                Height = 22,
                CornerRadius = new CornerRadius(6),
                Background = accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment   = VerticalAlignment.Center
            };

            host.Child = chip;
            return host;
        }

        private void ApplyTheme(ThemePalette palette)
        {
            if (palette == null) return;

            ThemeManager.Apply(palette);

            _settings.Theme = palette.Id;
            SettingsService.Save(_settings);

            if (TxtActiveTheme != null) TxtActiveTheme.Text = palette.Name;
            AppendLog("Tema: " + palette.Name);
        }

        private void BtnThemeCycle_Click(object sender, RoutedEventArgs e)
        {
            var next = ThemeManager.Next(ThemeManager.Current);
            if (next == null) return;

            ApplyTheme(next);

            // Galerideki seçimi de kaydır
            foreach (var child in ThemeGallery.Children)
            {
                if (child is RadioButton rb && string.Equals(rb.Tag as string, next.Name, StringComparison.Ordinal))
                {
                    rb.IsChecked = true;
                    break;
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  AYARLAR
        // ═════════════════════════════════════════════════════════════════════

        private void LoadSettingsToUI()
        {
            _suppressSettings = true;

            TxtHostname.Text      = _settings.Hostname;
            TxtPort.Text          = EffectivePort.ToString();
            TxtDownloadFolder.Text = EffectiveDownloadDir;

            ChkAutoReceive.IsChecked = _settings.AutoReceive;
            ChkAutoOpenReceive.IsChecked = _settings.AutoOpenOnReceive;
            ChkFlashMode.IsChecked   = _settings.UseFlashMode;
            ChkCheckUpdates.IsChecked = _settings.CheckUpdates;
            ChkAutoUpdate.IsChecked   = _settings.AutoUpdate;

            SliFlashConns.Value   = Math.Max(2, Math.Min(32, _settings.FlashConnections));
            TxtFlashConns.Text    = ((int)SliFlashConns.Value).ToString();

            TxtActiveTheme.Text = ThemeManager.Find(_settings.Theme).Name;

            var version = UpdateService.GetCurrentVersion();
            string shortVersion = $"v{version.Major}.{version.Minor}";

            TxtAppVersion.Text    = $"Dosyaktar v{version.Major}.{version.Minor}.{version.Build}";
            TxtStatusVersion.Text = shortVersion;
            TxtTitleVersion.Text  = shortVersion;

            _suppressSettings = false;
        }

        private void UpdateIdentity()
        {
            if (AvatarSmall == null) return;

            var spec = AvatarCatalog.Find(_settings.AvatarId);
            AvatarSmall.AvatarId = spec.Id;

            if (AvatarTile != null)
                AvatarTile.ToolTip = "Profil ve avatarlar · " + spec.Name;

            SyncProfileUi();
        }

        private void Setting_Changed(object sender, RoutedEventArgs e)
        {
            if (!_initialized || _suppressSettings) return;
            PersistSettingsFromUi();
        }

        private void PersistSettingsFromUi()
        {
            string host = (TxtHostname.Text ?? "").Trim();
            if (host.Length == 0) host = Environment.MachineName;
            if (host.Length > 32) host = host.Substring(0, 32);

            bool hostChanged = !string.Equals(host, _settings.Hostname, StringComparison.Ordinal);
            _settings.Hostname = host;
            _discovery.DeviceName = host;
            _mobile.DeviceName    = host;

            int port = EffectivePort;
            if (int.TryParse((TxtPort.Text ?? "").Trim(), out int parsed) && parsed is > 0 and < 65536)
                port = parsed;
            else
                TxtPort.Text = EffectivePort.ToString();

            bool portChanged = port != _settings.Port;
            _settings.Port = port;

            string folder = (TxtDownloadFolder.Text ?? "").Trim();
            if (Directory.Exists(folder)) _settings.SaveDirectory = folder;
            else TxtDownloadFolder.Text = EffectiveDownloadDir;

            _settings.AutoReceive = ChkAutoReceive.IsChecked == true;
            _settings.AutoOpenOnReceive = ChkAutoOpenReceive.IsChecked == true;
            _settings.UseFlashMode = ChkFlashMode.IsChecked == true;
            _settings.CheckUpdates = ChkCheckUpdates.IsChecked == true;
            _settings.AutoUpdate  = ChkAutoUpdate.IsChecked == true;

            _settings.FlashConnections = (int)SliFlashConns.Value;

            _mobile.SaveFolder = EffectiveDownloadDir;

            SettingsService.Save(_settings);

            UpdateIdentity();
            UpdateMobileUi();

            if (hostChanged) StartDiscovery();
            if (portChanged) { StartDiscovery(); AppendLog(Loc.F("Port {0} olarak güncellendi.", port)); }

            if (_isConnectedSession)
            {
                if (_settings.AutoReceive && !_receiving) StartReceiving();
                if (!_settings.AutoReceive && _receiving) StopReceiving();

                TxtSessPort.Text = EffectivePort.ToString();
                TxtSessMode.Text = _settings.UseFlashMode
                    ? Loc.F("Flash · {0} kanal", _settings.FlashConnections)
                    : Loc.S("Standart");
            }

            SetStatus(Loc.S("Ayarlar kaydedildi"), "ok");
        }

        private void SliFlashConns_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtFlashConns != null)
                TxtFlashConns.Text = ((int)e.NewValue).ToString();

            if (!_initialized || _suppressSettings) return;

            _settings.FlashConnections = (int)e.NewValue;
            SettingsService.Save(_settings);
        }

        private void BtnBrowseFolder_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog
            {
                Title = Loc.S("Kayıt klasörünü seç"),
                InitialDirectory = Directory.Exists(TxtDownloadFolder.Text)
                    ? TxtDownloadFolder.Text
                    : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            };

            if (dlg.ShowDialog() == true && Directory.Exists(dlg.FolderName))
            {
                TxtDownloadFolder.Text = dlg.FolderName;
                PersistSettingsFromUi();
            }
        }

        private void BtnOpenDownloadFolder_Click(object sender, RoutedEventArgs e)
        {
            string dir = EffectiveDownloadDir;

            try
            {
                Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                SetStatus(Loc.S("Klasör açılamadı: ") + ex.Message, "err");
            }
        }

        private void BtnResetApp_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(
                Loc.S("Tüm ayarlar, geçmiş ve kayıtlı hedefler silinecek. Uygulama yeniden başlatılacak.\n\nOnaylıyor musunuz?"),
                Loc.S("Sıfırla"),
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes) return;

            try
            {
                SettingsService.Save(new AppSettings());
                HistoryService.Clear();
            }
            catch { }

            try
            {
                string? exe = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exe))
                    Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            }
            catch { }

            Close();
        }

        // ═════════════════════════════════════════════════════════════════════
        //  GÜNCELLEME
        // ═════════════════════════════════════════════════════════════════════

        private async Task CheckUpdatesOnStartAsync()
        {
            if (!_settings.CheckUpdates) return;

            await Task.Delay(2200);
            if (_closing) return;

            await RunUpdateCheckAsync(silentAuto: _settings.AutoUpdate);
        }

        private async void BtnCheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn) btn.IsEnabled = false;
            try { await RunUpdateCheckAsync(silentAuto: false); }
            finally { if (sender is Button b) b.IsEnabled = true; }
        }

        private async Task RunUpdateCheckAsync(bool silentAuto)
        {
            var svc = new UpdateService();

            svc.StatusChanged += (_, msg) => Dispatcher.InvokeAsync(() => AppendLog(Loc.S("[Güncelleme] ") + msg));

            try
            {
                var info = await svc.CheckAndMaybeAutoUpdateAsync(silent: silentAuto);

                if (info != null)
                {
                    await Dispatcher.InvokeAsync(() =>
                        new UpdateWindow(info) { Owner = this }.ShowDialog());
                }
                else if (!silentAuto)
                {
                    if (svc.LastCheckFailed)
                        SetStatus(Loc.S("Güncelleme kontrolü başarısız"), "err");
                    else
                        SetStatus(Loc.S("Sürüm güncel"), "ok");
                }
            }
            catch (Exception ex)
            {
                AppendLog(Loc.S("[Güncelleme] ") + ex.Message, "err");
                if (!silentAuto) SetStatus(Loc.S("Güncelleme kontrolü başarısız"), "err");
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  YARDIMCILAR
        // ═════════════════════════════════════════════════════════════════════

        private void UpdateNetworkInfo()
        {
            try
            {
                string ip = NetworkManager.GetLocalIP();

                if (string.IsNullOrEmpty(ip) || ip == "127.0.0.1")
                {
                    TxtTitleNet.Text  = Loc.S("Ağ yok");
                    TxtStatusNet.Text = Loc.S("Bağlantı yok");
                    TxtTitleNet.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
                    return;
                }

                string kind = "Ethernet";
                var nic = NetworkInterface.GetAllNetworkInterfaces()
                    .FirstOrDefault(n => n.OperationalStatus == OperationalStatus.Up &&
                                         n.GetIPProperties().UnicastAddresses
                                             .Any(a => a.Address.ToString() == ip));

                if (nic != null && nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                    kind = "Wi-Fi";

                TxtTitleNet.Text  = kind;
                TxtStatusNet.Text = $"{kind} · {ip}";
                TxtTitleNet.SetResourceReference(TextBlock.ForegroundProperty, "SuccessBrush");
            }
            catch
            {
                TxtTitleNet.Text  = Loc.S("Ağ");
                TxtStatusNet.Text = Loc.S("Tespit edilemedi");
            }
        }

        private void SetStatus(string text, string tone = "info")
        {
            if (TxtStatus == null) return;

            TxtStatus.Text = text;

            string brush = tone switch
            {
                "ok"     => "SuccessBrush",
                "warn"   => "WarningBrush",
                "err"    => "DangerBrush",
                "accent" => "AccentBrush",
                _        => "TextMutedBrush"
            };

            StatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, brush);
        }

        private void AppendLog(string message, string kind = "info")
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => AppendLog(message, kind));
                return;
            }

            if (_logs.Count > 140) _logs.RemoveAt(_logs.Count - 1);

            _logs.Insert(0, new LogEntry
            {
                Time = DateTime.Now.ToString("HH:mm:ss"),
                Text = message,
                Kind = kind
            });

            LogScroll?.ScrollToTop();
        }

        private void StartScanPulse()
        {
            if (ScanRing == null) return;

            if (!SystemParameters.ClientAreaAnimation)
            {
                // Hareket azaltma: sabit halka + nokta yeterli.
                ScanRing.Opacity = 0.45;
                ScanPingA.Opacity = 0;
                ScanPingB.Opacity = 0;
                ScanSweep.Opacity = 0;
                ScanDotScale.ScaleX = 1;
                ScanDotScale.ScaleY = 1;
                return;
            }

            // Dış halka nefes alır.
            ScanRing.BeginAnimation(OpacityProperty, new DoubleAnimation(0.18, 0.55, TimeSpan.FromSeconds(2.4))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            });

            // Merkezden dışa doğru sürekli sonar pingleri.
            StartScanPing(ScanPingA, ScanPingAScale, TimeSpan.Zero);
            StartScanPing(ScanPingB, ScanPingBScale, TimeSpan.FromSeconds(0.95));

            // Sabit hızda dönen tarama yayı: "arıyor" hissi.
            ScanSweepRotate.BeginAnimation(
                RotateTransform.AngleProperty,
                new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.7))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                });

            // Merkez nokta kalp atışı.
            var beat = new DoubleAnimation(1.0, 1.38, TimeSpan.FromMilliseconds(820))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };

            ScanDotScale.BeginAnimation(ScaleTransform.ScaleXProperty, beat);
            ScanDotScale.BeginAnimation(ScaleTransform.ScaleYProperty, beat);
        }

        private static void StartScanPing(UIElement ring, ScaleTransform scale, TimeSpan delay)
        {
            var grow = new DoubleAnimation(0.32, 1.0, TimeSpan.FromSeconds(1.9))
            {
                BeginTime = delay,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);

            var fade = new DoubleAnimation(0.60, 0.0, TimeSpan.FromSeconds(1.9))
            {
                BeginTime = delay,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            ring.BeginAnimation(OpacityProperty, fade);
        }

        private static BitmapImage? MakeQr(string text)
        {
            try
            {
                using var generator = new QRCodeGenerator();
                using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
                byte[] png = new PngByteQRCode(data).GetGraphic(10);

                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption  = BitmapCacheOption.OnLoad;
                image.StreamSource = new MemoryStream(png);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch
            {
                return null;
            }
        }

        private static string FormatPin(string pin) =>
            pin.Length == 6 ? pin.Substring(0, 3) + " " + pin.Substring(3) : pin;

        private void CopyToClipboard(string text, string okMessage)
        {
            try
            {
                Clipboard.SetText(text);
                SetStatus(okMessage, "ok");
            }
            catch (Exception ex)
            {
                SetStatus(Loc.S("Panoya kopyalanamadı: ") + ex.Message, "err");
            }
        }
    }
}
