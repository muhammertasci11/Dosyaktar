using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Dosyaktar.Localization;
using Dosyaktar.Services;

namespace Dosyaktar
{
    public partial class UpdateWindow : Window
    {
        private readonly UpdateInfo               _info;
        private readonly UpdateService            _svc = new();
        private          CancellationTokenSource? _cts;
        private          bool                     _downloading;

        public UpdateWindow(UpdateInfo info)
        {
            InitializeComponent();
            Fx.WindowCorners.Apply(this);
            _info = info;

            string current = UpdateService.GetCurrentVersion().ToString();
            TxtVersionInfo.Text = Loc.F("Mevcut: v{0}   →   Yeni: {1}", current, info.TagName);

            string notes = string.IsNullOrWhiteSpace(info.ReleaseNotes)
                ? Loc.S("Bu sürümde çeşitli iyileştirmeler ve hata düzeltmeleri yapıldı.")
                : info.ReleaseNotes;
            TxtReleaseNotes.Text = notes;
        }

        private async void BtnUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (_downloading) return;
            _downloading = true;

            BtnUpdate.IsEnabled      = false;
            BtnSkip.IsEnabled        = false;
            BtnUpdate.Content        = Loc.S("İndiriliyor...");
            ProgressPanel.Visibility = Visibility.Visible;

            _cts = new CancellationTokenSource();
            var progress = new Progress<int>(p =>
            {
                PbDownload.Value  = p;
                TxtDlPercent.Text = $"{p}%";
            });

            try
            {
                string newExe = await _svc.DownloadUpdateAsync(_info, progress, _cts.Token);
                BtnUpdate.Content = Loc.S("Yükleniyor...");
                await Task.Delay(500);
                UpdateService.ApplyUpdate(newExe);
            }
            catch (OperationCanceledException)
            {
                ResetButtons(Loc.S("İptal edildi."));
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.F("İndirme başarısız:\n{0}", ex.Message),
                    Loc.S("Güncelleme Hatası"), MessageBoxButton.OK, MessageBoxImage.Warning);
                ResetButtons(Loc.S("Güncelle"));
            }
        }

        private void BtnSkip_Click(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
            Close();
        }

        private void ResetButtons(string btnText)
        {
            _downloading        = false;
            BtnUpdate.IsEnabled = true;
            BtnSkip.IsEnabled   = true;
            BtnUpdate.Content   = btnText;
        }

        protected override void OnClosed(EventArgs e)
        {
            _cts?.Cancel();
            base.OnClosed(e);
        }
    }
}
