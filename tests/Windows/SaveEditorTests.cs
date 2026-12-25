using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using NorasJalopyMods.App;
using NorasJalopyMods.Core;
using static NorasJalopyMods.Windows.Tests.UiTree;

namespace NorasJalopyMods.Windows.Tests
{
    // The save editor on a synthetic save folder (never the user's save), and the part lists' tier
    // headings.
    public sealed class SaveEditorTests : IDisposable
    {
        readonly WpfThread wpf;
        readonly TempDir temp = new TempDir();

        public SaveEditorTests(WpfThread wpf) { this.wpf = wpf; }

        public void Dispose() => temp.Dispose();

        [Fact]
        public void The_editor_shows_the_values_and_saves_a_change_with_a_backup()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "needs Windows");
            string saveDir = temp.Sub("save");
            Directory.CreateDirectory(saveDir);
            File.WriteAllBytes(Path.Combine(saveDir, "moneyAmount"), Es2Record.Create("", 923).ToBytes());
            File.WriteAllBytes(Path.Combine(saveDir, "carEngineCondition"), Es2Record.Create("", 2.5f).ToBytes());
            File.WriteAllBytes(Path.Combine(saveDir, "routeLevel"), Es2Record.Create("", 3).ToBytes());
            File.WriteAllBytes(Path.Combine(saveDir, "norasMoneyInCents"), Es2Record.Create("", 92345).ToBytes());
            File.WriteAllBytes(Path.Combine(saveDir, "norasCockpit"), Es2Record.Create("", "window.driver=0;future.thing=1;mirror.WingMirror=1").ToBytes());
            string backups = temp.Sub("save-backups");
            wpf.Run(() =>
            {
                var page = new SaveEditorPage(saveDir, backups, () => new KeyValuePair<string, bool>(null, true), () => false);
                var editor = new Window { Content = page, Width = 900, Height = 780 };
                try
                {
                    ShowOffScreen(editor);
                    page.Refresh();
                    // The page says it analyzes the save while it reads it in the background.
                    var analyzing = All(editor).OfType<TextBlock>().Single(t => t.Text.StartsWith("Analyzing save", StringComparison.Ordinal));
                    Assert.Equal(Visibility.Visible, analyzing.Visibility);
                    WaitFor(page.Loading);
                    Assert.Equal(Visibility.Collapsed, analyzing.Visibility);
                    editor.UpdateLayout();
                    var tabs = All(editor).OfType<TabControl>().Single();
                    var original = (TabItem)tabs.Items[0];
                    var mod = (TabItem)tabs.Items[1];
                    Assert.Equal(new object[] { "Original values", "Mod values" }, tabs.Items.Cast<TabItem>().Select(t => t.Header));
                    // The warning about broken saves and achievements.
                    Assert.Single(Texts(editor), t => t.Contains("unlock achievements"));
                    // The save folder is on the tab Game, not on this page.
                    Assert.DoesNotContain(Texts(editor), t => t.StartsWith("Save folder", StringComparison.Ordinal));
                    // The money is an editable number; the route position is shown read only by its
                    // town before the tutorial; without the game data the extras are listed but the
                    // car is not changed.
                    var money = All(original).OfType<NumberBox>().Where(n => n.Value == 923).ToList();
                    Assert.Single(money);
                    Assert.Single(Texts(original), t => t == "Letenye");
                    Assert.Empty(All(original).OfType<ComboBox>());
                    Assert.Single(Texts(original), t => t == "Roof rack: fitted");
                    // The cents of Money with cents are on the tab App values.
                    var cents = All(mod).OfType<NumberBox>().ToList();
                    Assert.Single(cents);
                    Assert.Equal(45, cents[0].Value);
                    // The cockpit states of Cockpit settings are saved are one switch each; the entry the
                    // editor does not know is not listed.
                    Assert.Single(Texts(mod), t => t == "Cockpit settings are saved");
                    Assert.Single(Texts(mod), t => t == "Driver's window open");
                    Assert.Single(Texts(mod), t => t == "Wing mirror: second position");
                    var cockpit = All(mod).OfType<ToggleSwitch>().ToList();
                    Assert.Equal(new[] { false, true }, cockpit.Select(c => c.Checked));

                    var save = All(editor).OfType<Button>().Single(b => (b.Content as string) == "Save changes");
                    Assert.False(save.IsEnabled);
                    Picture(editor, "save-editor-0");
                    tabs.SelectedIndex = 1;
                    editor.UpdateLayout();
                    Picture(editor, "save-editor-1");
                    money[0].Value = 5000;
                    cockpit[0].Checked = true;
                    // The money keeps its cents, so the value of Money with cents changes with it: two
                    // values, and the cockpit string is a third.
                    Assert.True(save.IsEnabled);
                    Assert.Equal("Save changes", save.Content);
                    save.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    Assert.Empty(wpf.Dialogs);
                    int written = Es2File.Parse(File.ReadAllBytes(Path.Combine(saveDir, "moneyAmount"))).Records[0].AsInt();
                    int centsNow = Es2File.Parse(File.ReadAllBytes(Path.Combine(saveDir, "norasMoneyInCents"))).Records[0].AsInt();
                    Assert.Equal(5000, written);
                    Assert.Equal(500045, centsNow);
                    Assert.Equal("window.driver=1;future.thing=1;mirror.WingMirror=1", Es2File.Parse(File.ReadAllBytes(Path.Combine(saveDir, "norasCockpit"))).Records[0].AsString());
                    // A backup first, and the permanent first one.
                    Assert.Equal(2, SaveBackup.List(backups).Count);
                    Assert.False(page.HasUnsavedChanges);
                    WaitFor(page.Loading);
                }
                finally { editor.Close(); }
            });
        }

        // Pumps the WPF thread until the task is done (the page continues on it after the read).
        static void WaitFor(System.Threading.Tasks.Task task)
        {
            var frame = new System.Windows.Threading.DispatcherFrame();
            task.ContinueWith(_ => frame.Continue = false, System.Threading.Tasks.TaskScheduler.Default);
            System.Windows.Threading.Dispatcher.PushFrame(frame);
        }

        [Fact]
        public void The_game_folder_dialog_offers_the_steam_installs()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "needs Windows");
            wpf.Run(() =>
            {
                const string install = @"C:\Program Files (x86)\Steam\steamapps\common\Jalopy";
                // Asked before the main window exists, in a window of its own.
                var window = new StartWindow();
                try
                {
                    ShowOffScreen(window);
                    var dialog = new GameFolderDialog(new[] { install }, null);
                    var answer = window.Dialogs.Show(dialog);
                    WpfThread.Pump();
                    var path = All(window.Dialogs.CurrentBox).OfType<ComboBox>().Single();
                    Assert.Equal(install, path.Text);
                    Assert.Single(path.Items);
                    Picture(window, "start-game-folder");
                    All(window.Dialogs.CurrentBox).OfType<Button>().Single(b => (b.Content as string) == "OK").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    Assert.Equal(install, answer.Result);
                    // The window closed with a question open, and a question after that: cancelled.
                    var open = window.Dialogs.Show(new GameFolderDialog(new[] { install }, null));
                    window.Close();
                    Assert.Null(open.Result);
                    Assert.Null(window.Dialogs.Show(new GameFolderDialog(new[] { install }, null)).Result);
                }
                finally { window.Close(); }
            });
        }

        [Fact]
        public void The_arrow_keys_step_over_a_tier_heading()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "needs Windows");
            wpf.Run(() =>
            {
                var tiers = new HeadingComboBox();
                tiers.AddEntry("None (0)");
                tiers.AddHeading("Tier 1");
                tiers.AddEntry("Stock (1)");
                tiers.AddHeading("Tier 2");
                tiers.AddEntry("Naked (8)");
                // A heading cannot be clicked.
                Assert.False(((ComboBoxItem)tiers.Items[1]).IsEnabled);
                tiers.SelectedIndex = 2;
                int changes = 0;
                tiers.EntryChanged += (s, e) => changes++;
                // Down from Stock onto the heading lands on the next part, up again on Stock.
                tiers.SelectedIndex = 3;
                Assert.Equal(4, tiers.SelectedIndex);
                Assert.Equal(1, changes);
                tiers.SelectedIndex = 3;
                Assert.Equal(2, tiers.SelectedIndex);
                Assert.Equal(2, changes);
            });
        }
    }
}
