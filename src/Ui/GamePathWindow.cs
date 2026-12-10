using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // Asks for the Jalopy folder; Jalopy installations found in the Steam libraries are offered.
    // The result (DialogHost) is the typed or chosen path, or null when cancelled.
    internal sealed class GamePathWindow : Window
    {
        readonly ComboBox path;

        public GamePathWindow(IList<string> steamInstalls, string suggestion)
        {
            Title = AppInfo.Title + " - Game folder";
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = true;
            Width = 640;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontSize = Visuals.BaseFontSize;

            var info = Visuals.Text(steamInstalls.Count > 0
                ? "Choose the folder of Jalopy (game version 1.0). Found in your Steam libraries:"
                : "Choose the folder of Jalopy (game version 1.0), the folder that contains Jalopy.exe:");
            path = new ComboBox { IsEditable = true, HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = steamInstalls.ToList() };
            path.Text = !string.IsNullOrEmpty(suggestion) ? suggestion : steamInstalls.FirstOrDefault() ?? "";
            var browse = new Button { Content = "Browse...", MinWidth = 88, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
            browse.Click += (s, e) => Browse();
            var ok = new Button { Content = "OK", MinWidth = 88, IsDefault = true, Padding = new Thickness(10, 3, 10, 3) };
            ok.Click += (s, e) => DialogHost.Finish(this, SelectedPath);
            var cancel = new Button { Content = "Cancel", MinWidth = 88, IsCancel = true, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
            cancel.Click += (s, e) => DialogHost.Finish(this, null);

            var pathRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            Visuals.Columns(pathRow, "*,Auto");
            pathRow.Children.Add(path);
            Grid.SetColumn(browse, 1);
            pathRow.Children.Add(browse);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            Content = new StackPanel { Margin = new Thickness(16), Children = { info, pathRow, buttons } };
        }

        string SelectedPath => (path.Text ?? "").Trim().Trim('"');

        void Browse()
        {
            var dialog = new OpenFolderDialog { Title = "Folder of Jalopy (contains Jalopy.exe)" };
            if (Directory.Exists(SelectedPath)) { dialog.InitialDirectory = SelectedPath; }
            if (dialog.ShowDialog(this) == true) { path.Text = dialog.FolderName; }
        }
    }

    // The question for the game folder, repeated until a supported folder is chosen.
    internal static class GameFolderDialog
    {
        // Null when the user cancels: at the start (initial) only after confirming to close the app,
        // later the current folder stays.
        public static async Task<GameFolder> Ask(AppPaths paths, Window owner, bool initial)
        {
            string suggestion = AppSettings.LoadGamePath(paths);
            while (true)
            {
                var dialog = new GamePathWindow(GameChoice.SteamInstalls(), suggestion) { Owner = owner };
                if (owner != null) { dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
                string chosen = DialogHost.ShowModal<string>(dialog);
                if (chosen == null && !initial) { return null; }
                if (chosen == null)
                {
                    var answer = await MessageBox.Show(owner, "Noras Jalopy Mods needs the folder of Jalopy to work.\n\nRetry: choose a folder\nCancel: close the app",
                        AppInfo.Title, MsgButtons.RetryCancel, MsgIcon.Information);
                    if (answer == MsgResult.Retry) { continue; }
                    return null;
                }
                suggestion = chosen;
                GameFolder game = GameChoice.Check(paths, chosen, out string error);
                if (game != null) { return game; }
                await MessageBox.Show(owner, error, AppInfo.Title, MsgButtons.Ok, MsgIcon.Error);
            }
        }
    }
}
