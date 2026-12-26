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
    // The result is the typed or chosen path, or null when cancelled.
    internal sealed class GameFolderDialog : Dialog
    {
        readonly ComboBox path;

        internal GameFolderDialog(IList<string> steamInstalls, string suggestion) : base("Game folder", Icons.Select)
        {
            var info = Visuals.Text(steamInstalls.Count > 0
                ? "Choose the folder of Jalopy (game version 1.0). Found in your Steam libraries:"
                : "Choose the folder of Jalopy (game version 1.0), the folder that contains Jalopy.exe:");
            path = new ComboBox { IsEditable = true, HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = steamInstalls.ToList() };
            path.Text = !string.IsNullOrEmpty(suggestion) ? suggestion : steamInstalls.FirstOrDefault() ?? "";
            var browse = new Button { Content = "Browse...", MinWidth = 88, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
            browse.Click += (s, e) => Browse();
            var row = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            Visuals.Columns(row, "*,Auto");
            row.Children.Add(path);
            Grid.SetColumn(browse, 1);
            row.Children.Add(browse);
            Content = new StackPanel { Children = { info, row } };
            AddButton("OK", () => SelectedPath, true);
            AddButton("Cancel", () => null);
        }

        string SelectedPath => (path.Text ?? "").Trim().Trim('"');

        void Browse()
        {
            var dialog = new OpenFolderDialog { Title = "Folder of Jalopy (contains Jalopy.exe)" };
            if (Directory.Exists(SelectedPath)) { dialog.InitialDirectory = SelectedPath; }
            if (dialog.ShowDialog(Window.GetWindow(path)) == true) { path.Text = dialog.FolderName; }
        }

        // The question, repeated until a supported folder is chosen. Null when the user cancels: at
        // the start (initial) only after confirming to close the app, later the current folder stays.
        internal static async Task<GameFolder> Ask(AppPaths paths, Window owner, bool initial)
        {
            string suggestion = AppSettings.LoadGamePath(paths);
            while (true)
            {
                string chosen = await new GameFolderDialog(GameChoice.SteamInstalls(), suggestion).Show<string>(owner);
                if (chosen == null && !initial) { return null; }
                if (chosen == null)
                {
                    var needed = new Dialog("Game folder", Icons.Information) { Content = DialogText.Build("Noras Jalopy Mods needs the folder of Jalopy to work."), Dismissed = false };
                    needed.AddButton("Choose a folder", () => true, true);
                    needed.AddButton("Close the app", () => false);
                    if (await needed.Show<bool>(owner)) { continue; }
                    return null;
                }
                suggestion = chosen;
                GameFolder game = GameChoice.Check(paths, chosen, out string error);
                if (game != null) { return game; }
                await MessageBox.Show(owner, "Game folder", error, icon: MsgIcon.Error);
            }
        }
    }
}
