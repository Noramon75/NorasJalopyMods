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
    // The one-time actions on the save (Reset story, Port to city).
    internal sealed partial class MainWindow
    {
        readonly TextBlock storyName = new TextBlock { Text = "Reset story", FontSize = Visuals.NameFontSize, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        readonly TextBlock portName = new TextBlock { Text = "Port to city", FontSize = Visuals.NameFontSize, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        // The town (index = routeLevel); locked while the port is marked, so Apply ports to the
        // town the question named.
        readonly ComboBox portTown = new ComboBox { Width = 160, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        Button resetStoryButton;
        Button portButton;
        // Hard+'s sign after each action, as a mod row shows it while Hard mode locks the mod
        // (UpdateTrialSigns): shown while Hard+ is selected.
        readonly IconView storyHardSign = HardPlusLockSign();
        readonly IconView portHardSign = HardPlusLockSign();
        bool storyResetPending;
        bool portPending;

        // The one-time actions: buttons instead of switches, each with a warning sign, a "?", and a
        // question before it marks the action. Not mods: no mods.ini key, not counted under Mods
        // active. A click only marks the action; Apply does it (only a restored backup undoes it after
        // that), and a second click drops the mark.
        FrameworkElement BuildOneTimeGroup()
        {
            var group = new GroupBox("One time actions");

            var reset = resetStoryButton = Visuals.IconButton(Icons.ResetStory, "Reset story");
            reset.Click += async (s, e) => await ResetStory();
            AddOneTimeAction(group.Body, reset, storyName, null, storyHardSign,
                "The button marks the reset; Apply does it. The next time the game is loaded, the uncle is back and you start at home in Berlin. With Port to city you start in the chosen town, and the uncle waits in Berlin.\n\nThe save is backed up first; Restore on the page Save Editor brings it back.",
                "Lets you play the uncle's story again from home: he is back and the game starts in Berlin. The diary keeps its stamps.");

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

        // Hard+ forbids returning home, so the two actions that put the save at home or in a town are
        // greyed with the reason while it is selected, and a mark made before is dropped. Called from
        // UpdateControls; it does not call it back.
        void UpdateOneTimeBlock(ModSettings current)
        {
            if (resetStoryButton == null || portButton == null) { return; }
            string blocked = OneTimeActions.BlockedReason(current);
            bool allowed = blocked == null;
            if (!allowed)
            {
                storyResetPending = false;
                portPending = false;
                storyName.Text = "Reset story";
                storyName.FontWeight = FontWeights.Normal;
                portName.Text = "Port to city";
                portName.FontWeight = FontWeights.Normal;
                portTown.IsEnabled = true;
            }
            foreach (var button in new[] { resetStoryButton, portButton })
            {
                button.IsEnabled = allowed;
                Visuals.Tip(button, allowed ? AutomationProperties.GetName(button) : blocked);
            }
            portTown.IsEnabled = allowed && !portPending;
            storyHardSign.Visibility = portHardSign.Visibility = allowed ? Visibility.Collapsed : Visibility.Visible;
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

        async Task ResetStory()
        {
            if (storyResetPending)
            {
                SetStoryResetPending(false);
                return;
            }
            // Short on purpose; the details are in the "?".
            if (await Msg("Reset story", "Reset the uncle's story on Apply?\nThe save is moved home to Berlin; it is backed up first.", MsgButtons.YesNo, MsgIcon.Warning, 1) != MsgResult.Yes) { return; }
            SetStoryResetPending(true);
        }

        void SetStoryResetPending(bool pending)
        {
            storyResetPending = pending;
            storyName.Text = pending ? "Reset story (on Apply)" : "Reset story";
            storyName.FontWeight = pending ? FontWeights.Bold : FontWeights.Normal;
            UpdateControls();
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

        // Part of Apply: Reset story first, then Port to city (OneTimeActions). Returns the status
        // text, or null when the save could not be changed (Apply then stops).
        async Task<string> RunOneTimeActions()
        {
            string town = portTown.SelectedItem as string ?? "";
            int townIndex = portTown.SelectedIndex;
            bool reset = storyResetPending, port = portPending;
            try
            {
                var outcome = await Task.Run(() => OneTimeActions.Run(paths.SaveDir, paths.SaveBackupDir, DateTime.Now, reset, port ? townIndex : (int?)null));
                AppLog.Log(Level.Info, "one-time actions: reset story " + (outcome.Reset?.ToString() ?? "-") + ", port to city " + (outcome.Port?.ToString() ?? "-") + (port ? " (" + town + ")" : ""));
                if (outcome.Reset == StoryReset.Result.NotFinished)
                {
                    await Msg("Reset story", "The story is not finished in this save; it was not reset.", icon: MsgIcon.Information);
                }
                else if (outcome.Reset == StoryReset.Result.ResetNotHome)
                {
                    await Msg("Reset story", "The story is reset, but the save could not be moved home.", icon: MsgIcon.Warning);
                }
                if (outcome.Port == CityPort.Result.TutorialNotDone)
                {
                    await Msg("Port to city", "The save is not past the uncle's tutorial at home; it was not ported.", icon: MsgIcon.Information);
                }
                else if (outcome.Port == CityPort.Result.UnknownRouteLevel)
                {
                    await Msg("Port to city", "The save's route entry is missing or has an unknown form; it was not ported.", icon: MsgIcon.Warning);
                }
                if (storyResetPending) { SetStoryResetPending(false); }
                if (portPending) { SetPortPending(false); }
                bool ported = outcome.Port == CityPort.Result.Ported;
                if (outcome.Reset == StoryReset.Result.Reset || outcome.Reset == StoryReset.Result.ResetNotHome)
                {
                    return ported ? "Applied. The story starts again in " + town + " when the game is loaded next."
                        : "Applied. The story starts again at home when the game is loaded next.";
                }
                return ported ? "Applied. The game starts in " + town + " when it is loaded next." : "Nothing was changed.";
            }
            // SaveWriter refuses while Jalopy runs or when the save changed since it was read
            // (InvalidOperationException); a failed write puts the files back (IOException).
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            {
                AppLog.Log(Level.Error, "one-time actions: the save could not be changed: " + e.Message);
                await Msg("One time actions", "The save could not be changed:\n" + e.Message, icon: MsgIcon.Error);
                return null;
            }
        }
    }
}
