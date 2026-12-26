using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // The one-time action on the save (Port to city).
    internal sealed partial class MainWindow
    {
        readonly TextBlock portName = new TextBlock { Text = "Port to city", FontSize = Visuals.NameFontSize, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        // The town (index = routeLevel); locked while the port is marked, so Apply ports to the
        // town the question named.
        readonly ComboBox portTown = new ComboBox { Width = 160, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        Button portButton;
        // Hard+'s sign after the action, as a mod row shows it while Hard mode locks the mod
        // (UpdateTrialSigns): shown while Hard+ is selected.
        readonly IconView portHardSign = HardPlusLockSign();
        bool portPending;

        // The one-time action: a button instead of a switch, with a warning sign, a "?", and a
        // question before it marks the action. Not a mod: no mods.ini key, not counted under Mods
        // active. A click only marks the action; Apply does it (only a restored backup undoes it after
        // that), and a second click drops the mark.
        FrameworkElement BuildOneTimeGroup()
        {
            var group = new GroupBox("One time actions");

            portTown.ItemsSource = CityPort.Towns;
            portTown.SelectedIndex = 0;
            AutomationProperties.SetName(portTown, "Town");
            var port = portButton = Visuals.IconButton(Icons.Location, "Port to city");
            port.Click += async (s, e) => await PortToCity();
            AddOneTimeAction(group.Body, port, portName, portTown, portHardSign,
                "The button marks the port; Apply does it. The next time the game is loaded, you wake up in that town's motel, and the trip goes on away from home. Car, money, inventory, and diary stay. Needs a save past the uncle's tutorial at home.\n\nThe uncle does not come along: he waits in the town where he was, and his story goes on once you have picked him up. Without the S.C.R.E.W. fixes he comes along.\n\nThe letters of the towns skipped are not shown on this trip. The uncle's farewell in Istanbul comes only after a drive from Malko Tarnovo.\n\nThe story letters, the shop achievements of a country, and Purist can be earned without the whole trip.\n\nThe save is backed up first; Restore on the page Save Editor brings it back.",
                "Moves the save once to the town chosen: the game starts in its motel, with the car in front.");
            return group;
        }

        // Hard+ forbids returning home, so the action that puts the save at home or in a town is
        // greyed with the reason while it is selected, and a mark made before is dropped. Called from
        // UpdateControls; it does not call it back.
        void UpdateOneTimeBlock(ModSettings current)
        {
            if (portButton == null) { return; }
            string blocked = OneTimeActions.BlockedReason(current);
            bool allowed = blocked == null;
            if (!allowed)
            {
                portPending = false;
                portName.Text = "Port to city";
                portName.FontWeight = FontWeights.Normal;
                portTown.IsEnabled = true;
            }
            portButton.IsEnabled = allowed;
            Visuals.Tip(portButton, allowed ? AutomationProperties.GetName(portButton) : blocked);
            portTown.IsEnabled = allowed && !portPending;
            portHardSign.Visibility = allowed ? Visibility.Collapsed : Visibility.Visible;
        }

        static IconView HardPlusLockSign()
        {
            var sign = Visuals.Sign(Icons.HardPlus, Visuals.Red, "Not allowed while Hard+ is on.");
            sign.Mark = IconMark.Struck;
            sign.Visibility = Visibility.Collapsed;
            return sign;
        }

        // A row of button, name, optional list, Hard+ sign, warning sign, and "?", with the description below.
        void AddOneTimeAction(StackPanel inner, Button button, TextBlock name, FrameworkElement list, IconView hardSign, string help, string description)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 3, 0) };
            button.Margin = new Thickness(0, 0, 8, 0);
            string actionName = AutomationProperties.GetName(button);
            Visuals.Tip(button, actionName);
            row.Children.Add(button);
            row.Children.Add(name);
            if (list != null) { row.Children.Add(list); }
            row.Children.Add(hardSign);
            row.Children.Add(Visuals.Sign(Icons.Warning, Visuals.Warning, "Changes your save game. The whole save is backed up in the settings folder (save-backups) first."));
            row.Children.Add(modTabs.HelpButton(actionName, help));
            inner.Children.Add(row);
            inner.Children.Add(Visuals.Description(description, button.Width + 8));
        }

        async Task PortToCity()
        {
            if (portPending)
            {
                SetPortPending(false);
                return;
            }
            string town = portTown.SelectedItem as string ?? "";
            if (await Msg("Port to city", "Port the save to " + town + " on Apply?\nThe save is backed up first.", MsgButtons.YesNo, MsgIcon.Warning, 1) != MsgResult.Yes) { return; }
            SetPortPending(true);
        }

        void SetPortPending(bool pending)
        {
            portPending = pending;
            portTown.IsEnabled = !pending;
            portName.Text = pending ? "Port to city (on Apply)" : "Port to city";
            portName.FontWeight = pending ? FontWeights.Bold : FontWeights.Normal;
            UpdateControls();
        }

        // Part of Apply. Returns the status text, or null when the save could not be changed (Apply
        // then stops).
        async Task<string> RunOneTimeActions()
        {
            string town = portTown.SelectedItem as string ?? "";
            int townIndex = portTown.SelectedIndex;
            try
            {
                CityPort.Result result = await Task.Run(() => CityPort.Run(paths.SaveDir, paths.SaveBackupDir, DateTime.Now, townIndex));
                AppLog.Log(Level.Info, "port to city " + result + " (" + town + ")");
                if (result == CityPort.Result.TutorialNotDone)
                {
                    await Msg("Port to city", "The save is not past the uncle's tutorial at home; it was not ported.", icon: MsgIcon.Information);
                }
                else if (result == CityPort.Result.UnknownRouteLevel)
                {
                    await Msg("Port to city", "The save's route entry is missing or has an unknown form; it was not ported.", icon: MsgIcon.Warning);
                }
                SetPortPending(false);
                return result == CityPort.Result.Ported ? "Applied. The game starts in " + town + " when it is loaded next." : "Nothing was changed.";
            }
            // SaveWriter refuses while Jalopy runs or when the save changed since it was read
            // (InvalidOperationException); a failed write puts the files back (IOException).
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            {
                AppLog.Log(Level.Error, "port to city: the save could not be changed: " + e.Message);
                await Msg("One time actions", "The save could not be changed:\n" + e.Message, icon: MsgIcon.Error);
                return null;
            }
        }
    }
}
