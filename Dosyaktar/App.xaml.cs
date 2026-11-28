using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Dosyaktar.Localization;
using Dosyaktar.Services;

namespace Dosyaktar
{
    public partial class App : Application
    {
        /// <summary>True for CLI-driven runs (screenshots): nothing is written to settings.</summary>
        public static bool Ephemeral { get; private set; }

        /// <summary>--pair-port= : eşleştirme portunu bu oturum için değiştirir.</summary>
        public static int? PairPortOverride { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            RegisterCrashHandlers();
            EnsureDesktopShortcut();

            var settings = SettingsService.Load();

            // Theme first — every window resolves DynamicResource against it.
            ThemeManager.Apply(string.IsNullOrWhiteSpace(settings.Theme) ? "prism" : settings.Theme);

            // --lang=xx overrides the saved language for this session (used by the
            // screenshot pipeline and by people who keep several shortcuts).
            string? langArg = null;
            string? pageArg = null;
            string? nameArg = null;
            string? portArg = null;
            string? pairArg = null;
            string? shotDir = null;
            string? queueArg = null;
            string? shotSize = null;
            int shotCount = 1, shotEvery = 250, shotDelay = 1200;
            bool offscreen = false;
            foreach (var arg in e.Args)
            {
                if (arg.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
                    langArg = arg.Substring("--lang=".Length);
                else if (arg.StartsWith("--page=", StringComparison.OrdinalIgnoreCase))
                    pageArg = arg.Substring("--page=".Length);
                else if (arg.StartsWith("--name=", StringComparison.OrdinalIgnoreCase))
                    nameArg = arg.Substring("--name=".Length);
                else if (arg.StartsWith("--port=", StringComparison.OrdinalIgnoreCase))
                    portArg = arg.Substring("--port=".Length);
                else if (arg.StartsWith("--pair-port=", StringComparison.OrdinalIgnoreCase))
                    pairArg = arg.Substring("--pair-port=".Length);
                else if (arg.StartsWith("--shot=", StringComparison.OrdinalIgnoreCase))
                    shotDir = arg.Substring("--shot=".Length);
                else if (arg.StartsWith("--queue=", StringComparison.OrdinalIgnoreCase))
                    queueArg = arg.Substring("--queue=".Length);
                else if (arg.StartsWith("--shot-count=", StringComparison.OrdinalIgnoreCase))
                    int.TryParse(arg.Substring("--shot-count=".Length), out shotCount);
                else if (arg.StartsWith("--shot-every=", StringComparison.OrdinalIgnoreCase))
                    int.TryParse(arg.Substring("--shot-every=".Length), out shotEvery);
                else if (arg.StartsWith("--shot-delay=", StringComparison.OrdinalIgnoreCase))
                    int.TryParse(arg.Substring("--shot-delay=".Length), out shotDelay);
                else if (arg.StartsWith("--shot-size=", StringComparison.OrdinalIgnoreCase))
                    shotSize = arg.Substring("--shot-size=".Length);
                else if (arg.Equals("--offscreen", StringComparison.OrdinalIgnoreCase))
                    offscreen = true;
            }

            if (!string.IsNullOrWhiteSpace(pageArg)) settings.LastPage = pageArg;
            if (!string.IsNullOrWhiteSpace(nameArg)) settings.Hostname = nameArg.Trim();
            if (int.TryParse(portArg, out var pv) && pv is > 0 and < 65536) settings.Port = pv;
            if (int.TryParse(pairArg, out var ppv) && ppv is > 0 and < 65536) PairPortOverride = ppv;

            // Screenshot runs (--lang / --page / --offscreen) must not overwrite the
            // user's saved session state.
            Ephemeral = offscreen || langArg != null || pageArg != null
                        || nameArg != null || portArg != null || pairArg != null
                        || shotDir != null || queueArg != null || shotSize != null;

            Loc.SetLanguage(langArg ?? settings.Language);

            var window = new MainWindow(settings);

            // --shot-size=WxH shrinks the window before the first frame: a smaller
            // visual tree renders faster, which is what makes a usable demo clip.
            if (!string.IsNullOrWhiteSpace(shotSize))
            {
                var dims = shotSize!.Split('x', 'X');
                if (dims.Length == 2
                    && double.TryParse(dims[0], out var sw) && sw >= window.MinWidth
                    && double.TryParse(dims[1], out var sh) && sh >= window.MinHeight)
                {
                    window.Width  = sw;
                    window.Height = sh;
                }
            }

            if (offscreen)
            {
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Left = -32000;
                window.Top = -32000;
            }

            MainWindow = window;
            window.Show();

            if (!string.IsNullOrWhiteSpace(queueArg) && File.Exists(queueArg))
                window.EnqueueFile(queueArg!);

            if (!string.IsNullOrWhiteSpace(shotDir)) StartFrameCapture(window, shotDir!, shotDelay, shotEvery, shotCount);
        }

        // ─── kare yakalama (--shot) ──────────────────────────────────────────
        // PrintWindow DWM'e bağlıdır ve pencere ekran dışındayken sessizce boş
        // dönebilir. Burada görsel ağaç doğrudan bitmap'e çizilir; ekran durumu
        // ne olursa olsun aynı kareyi verir.
        private static void StartFrameCapture(Window window, string dir, int delayMs, int everyMs, int count)
        {
            try { Directory.CreateDirectory(dir); } catch { return; }

            int index = 0;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(0, delayMs)) };
            timer.Tick += (_, _) =>
            {
                try
                {
                    window.UpdateLayout();
                    var dpi = VisualTreeHelper.GetDpi(window);
                    int w = (int)Math.Round(window.ActualWidth  * dpi.DpiScaleX);
                    int h = (int)Math.Round(window.ActualHeight * dpi.DpiScaleY);
                    if (w > 0 && h > 0)
                    {
                        var rtb = new RenderTargetBitmap(w, h, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
                        rtb.Render(window);
                        var enc = new PngBitmapEncoder();
                        enc.Frames.Add(BitmapFrame.Create(rtb));
                        string file = Path.Combine(dir, $"frame-{index:D4}.png");
                        using (var fs = File.Create(file)) enc.Save(fs);
                    }
                }
                catch (Exception ex)
                {
                    // yakalama hatası uygulamayı düşürmez ama sessiz de kalmaz
                    try { File.WriteAllText(Path.Combine(dir, "shot-error.txt"), ex.ToString()); } catch { }
                }

                index++;
                if (index >= Math.Max(1, count)) timer.Stop();
                else timer.Interval = TimeSpan.FromMilliseconds(Math.Max(16, everyMs));
            };
            timer.Start();
        }

        // ─── crash reporting ─────────────────────────────────────────────────
        private void RegisterCrashHandlers()
        {
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                if (args.ExceptionObject is Exception ex) ShowFatal(ex, "AppDomain");
            };

            TaskScheduler_Unobserved();

            DispatcherUnhandledException += (_, args) =>
            {
                var inner = args.Exception;
                while (inner.InnerException != null) inner = inner.InnerException;

                MessageBox.Show(
                    Loc.F("Beklenmeyen bir arayüz hatası oluştu.\n\n{0}\n\nTür: {1}", inner.Message, inner.GetType().Name),
                    "Dosyaktar",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                args.Handled = true;
            };
        }

        private static void TaskScheduler_Unobserved()
        {
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, args) =>
            {
                args.SetObserved();
            };
        }

        private static void ShowFatal(Exception ex, string source)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Dosyaktar");
                Directory.CreateDirectory(dir);
                File.AppendAllText(
                    Path.Combine(dir, "crash.log"),
                    $"[{DateTime.Now:O}] ({source}) {ex}{Environment.NewLine}{Environment.NewLine}");
            }
            catch { }

            MessageBox.Show(
                Loc.F("Dosyaktar beklenmedik bir hata nedeniyle kapanıyor.\n\n{0}\n\n", ex.Message) +
                Loc.S("Ayrıntılar %APPDATA%\\Dosyaktar\\crash.log dosyasına yazıldı."),
                "Dosyaktar",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        // ─── first-run desktop shortcut ──────────────────────────────────────
        private static void EnsureDesktopShortcut()
        {
            try
            {
                string? exePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (string.IsNullOrEmpty(exePath)) return;

                // Only for the packaged single-file build, not `dotnet run`.
                if (exePath.EndsWith("dotnet.exe", StringComparison.OrdinalIgnoreCase)) return;

                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string shortcutPath = Path.Combine(desktop, "Dosyaktar.lnk");
                if (File.Exists(shortcutPath)) return;

                Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;

                object? shell = Activator.CreateInstance(shellType);
                if (shell == null) return;

                object? shortcut = shellType.InvokeMember(
                    "CreateShortcut", System.Reflection.BindingFlags.InvokeMethod,
                    null, shell, new object[] { shortcutPath });

                if (shortcut == null) return;

                Type shortcutType = shortcut.GetType();
                shortcutType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty,
                    null, shortcut, new object[] { exePath });
                shortcutType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty,
                    null, shortcut, new object[] { Path.GetDirectoryName(exePath) ?? string.Empty });
                shortcutType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty,
                    null, shortcut, new object[] { exePath + ",0" });
                shortcutType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod,
                    null, shortcut, null);
            }
            catch
            {
                // A shortcut is a nicety — never block startup on it.
            }
        }
    }
}
