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

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            if (StylesOnly) { return; }
            try
            {
                var paths = AppInfo.Paths;
                AppLog.Init(paths.LogDir);
                AppLog.Log(Level.Info, AppInfo.Title + " started, " + Environment.OSVersion + ", .NET " + Environment.Version);
                // The game folder may have to be asked for before a main window exists, so the app
                // does not end with the first dialog (ShutdownMode in App.xaml).
                GameFolder game = GameChoice.LoadSaved(paths) ?? await GameFolderDialog.Ask(paths, null, initial: true);
                if (game == null) { Shutdown(); return; }
                var main = new MainWindow(paths, game);
                MainWindow = main;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show();
                main.StartUpdateCheck();
            }
            catch (Exception ex)
            {
                AppLog.Log(Level.Error, "start failed: " + ex);
                Shutdown(1);
            }
        }
    }
}
