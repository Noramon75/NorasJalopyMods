using System;
using System.Threading.Tasks;
using System.Windows;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    public partial class App : Application
    {
        // Set by the Windows tests (tests/Windows): only the styles, without the start, which would take
        // the single instance's place, read the real settings, and show the main window.
        internal bool StylesOnly { get; set; }

        readonly SingleInstance instance = new SingleInstance(AppInfo.InstanceName);

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            if (StylesOnly) { return; }
            try
            {
                SingleInstance.Start start = instance.Enter(() => Dispatcher.BeginInvoke(() => SingleInstance.ShowApp(this)));
                if (start == SingleInstance.Start.NotReachable) { await MessageBox.Show(ShowStartWindow(), "Already running", "The app is already running, as administrator."); }
                if (start != SingleInstance.Start.First) { Shutdown(); return; }
                var paths = AppInfo.Paths;
                AppLog.Init(paths.LogDir);
                AppLog.Log(Level.Info, AppInfo.Title + " started, " + Environment.OSVersion + ", .NET " + Environment.Version);
                // The game folder may have to be asked for before a main window exists, so the app
                // does not end with the start window (ShutdownMode in App.xaml).
                GameFolder game = GameChoice.LoadSaved(paths);
                StartWindow asking = null;
                if (game == null) { game = await GameFolderDialog.Ask(paths, asking = ShowStartWindow(), initial: true); }
                if (game == null) { Shutdown(); return; }
                var main = new MainWindow(paths, game);
                MainWindow = main;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show();
                asking?.Close();
                main.StartUpdateCheck();
            }
            catch (Exception ex)
            {
                AppLog.Log(Level.Error, "start failed: " + ex);
                await MessageBox.Show(ShowStartWindow(), "Start failed", "The app could not start:\n" + ex.Message, icon: MsgIcon.Error);
                Shutdown(1);
            }
        }

        static StartWindow ShowStartWindow()
        {
            var window = new StartWindow();
            window.Show();
            return window;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            instance.Dispose();
            base.OnExit(e);
        }
    }
}
