using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using NorasJalopyMods.App;
using NorasJalopyMods.Core;
using static NorasJalopyMods.Windows.Tests.UiTree;

namespace NorasJalopyMods.Windows.Tests
{
    // The main window built on a test game folder (a copy of the original game DLLs) with its
    // settings in a temporary folder: every control the catalog asks for, and the selection rules
    // as the controls show them.
    public sealed class MainWindowTests : IDisposable
    {
        static readonly ModCatalog Catalog = ModCatalog.Current;
        readonly WpfThread wpf;
        readonly TempDir temp = new TempDir();

        public MainWindowTests(WpfThread wpf) { this.wpf = wpf; }

        public void Dispose() => temp.Dispose();

        void WithMain(Action<MainWindow, List<DependencyObject>> test, bool? devOptions = null, string settingsText = null)
        {
            TestEnvironment.RequireGame();
            string game = temp.MakeGame();
            wpf.Run(() =>
            {
                var paths = new AppPaths(temp.Sub("appdata"), saveDir: temp.Sub("save"));
                var folder = GameFolder.Inspect(game, paths);
                Assert.Equal(DllState.Original, folder.State);
                if (settingsText != null) { Directory.CreateDirectory(Path.GetDirectoryName(paths.ModSettingsFile)); File.WriteAllText(paths.ModSettingsFile, settingsText); }
                var main = new MainWindow(paths, folder, devOptions, gameRunning: () => false);
                try
                {
                    test(main, All(main).ToList());
                    Assert.Empty(wpf.Dialogs);
                }
                finally { main.Close(); }
            });
        }

        static List<ToggleSwitch> Switches(IEnumerable<DependencyObject> all, string text) => all.OfType<ToggleSwitch>().Where(s => s.Text == text).ToList();
        // The mods the release window shows (ModInfo.DebugOnly: only the debug console build's).
        static List<ModInfo> ShownMods => Catalog.Mods.Where(m => !m.DebugOnly).ToList();
        static List<ModInfo> SwitchMods => ShownMods.Where(m => !m.HasOptions).ToList();
        static List<string> FixNames => Catalog.Mods.Where(m => Catalog.FixKeys.Contains(m.Key)).Select(m => m.Name).ToList();

        const string AllowAll = "Allow all mods in Time trial";

        // The option exists only in the debug console build: the release window has no such switch
        // and ignores the key in its mods.ini; the dev window has it on the tab Debug, set from the file.
        [Fact]
        public void The_release_window_has_no_option_to_allow_all_mods_in_Time_trial_and_ignores_its_key()
        {
            WithMain((main, all) => Assert.Empty(Switches(all, AllowAll)), devOptions: false, settingsText: "TimeTrialAllowAll=1\r\n");
        }

        [Fact]
        public void The_dev_window_has_the_option_on_the_tab_Debug_off_by_default()
        {
            WithMain((main, all) =>
            {
                var onDebugPage = Switches(All(main.Pages[main.Pages.Count - 2].Value), AllowAll);
                Assert.Single(onDebugPage);
                Assert.False(onDebugPage[0].Checked);
            }, devOptions: true);
        }

        [Fact]
        public void The_dev_window_reads_the_option_from_its_mods_ini()
        {
            WithMain((main, all) => Assert.True(Switches(all, AllowAll).Single().Checked), devOptions: true, settingsText: "TimeTrialAllowAll=1\r\n");
        }

        const string HardAllowAll = "Allow all mods in Hard mode";

        [Fact]
        public void The_release_window_has_no_option_to_allow_all_mods_in_Hard_mode()
        {
            WithMain((main, all) => Assert.Empty(Switches(all, HardAllowAll)), devOptions: false, settingsText: "HardModeAllowAll=1\r\n");
        }

        [Fact]
        public void The_dev_window_reads_the_Hard_mode_option_on_the_tab_Debug()
        {
            WithMain((main, all) => Assert.True(Switches(All(main.Pages[main.Pages.Count - 2].Value), HardAllowAll).Single().Checked), devOptions: true, settingsText: "HardModeAllowAll=1\r\n");
        }

        // Explanations are in the "?" help; only icons and buttons have tooltips, and a blocked switch its reason.
        // The rows of the pages App and Game need none.
        [Fact]
        public void The_switches_of_the_page_Debug_have_a_help_button_and_the_rows_of_App_and_Game_none()
        {
            WithMain((main, all) =>
            {
                foreach (var page in main.Pages.Take(2))
                {
                    var titles = All(page.Value).OfType<TextBlock>().Where(t => t.FontWeight == System.Windows.FontWeights.Bold).ToList();
                    Assert.NotEmpty(titles);
                    Assert.All(titles, t => Assert.Null(t.ToolTip));
                    Assert.DoesNotContain(All(page.Value).OfType<Button>(), b => AutomationProperties.GetName(b).StartsWith("Help for "));
                }
                var debug = All(main.Pages[main.Pages.Count - 2].Value).ToList();
                foreach (var name in new[] { "Debug messages & logs", "More details", AllowAll, "Allow all mods in Hard mode" })
                {
                    Assert.Null(Switches(debug, name).Single().ToolTip);
                    Assert.NotNull(ButtonNamed(debug, "Help for " + name));
                }
            }, devOptions: true);
        }

        [Fact]
        public void The_window_has_the_title_and_the_pages_in_order()
        {
            WithMain((main, all) =>
            {
                // The title is the app name only; the version is a row of the tab App.
                Assert.Matches(new Regex(@"^Noras Jalopy Mods( \[debug console\])?$"), main.Title);
                var titles = main.Pages.Select(p => p.Key).ToList();
                Assert.Equal(new[] { "App", "Game", "Big Mods", "Stability & Fix", "QoL", "Economy", "Cheat", "Graphics", "Sound", "Save Editor", "Debug", "About" }, titles);
                var mod = Texts(main.Pages[0].Value).ToList();
                var game = Texts(main.Pages[1].Value).ToList();
                // The tab Game holds the game and the save, the tab App the mod file, the backup, the
                // settings, and Mods active; the tab Debug the logging switches.
                var debug = main.Pages[titles.Count - 2].Value;
                Assert.Single(Switches(All(debug), "Debug messages & logs"));
                Assert.Single(Switches(All(debug), "More details"));
                Assert.Contains("Save folder", game);
                Assert.Contains("Game file", game);
                Assert.DoesNotContain("Mods active", game);
                Assert.Contains("App Version", mod);
                Assert.Matches(new Regex(@"^v\d+\.\d+"), AppVersionText(main.Pages[0].Value));
                Assert.Contains("Installed Mod", mod);
                Assert.DoesNotContain("Mod file", mod);
                Assert.Contains("Backup", mod);
                Assert.Contains("Mods active", mod);
                Assert.DoesNotContain("Save folder", mod);
            });
        }

        static string AppVersionText(DependencyObject page)
        {
            var blocks = All(page).OfType<TextBlock>().ToList();
            return blocks[blocks.FindIndex(t => t.Text == "App Version") + 1].Text;
        }

        [Fact]
        public void The_navigation_has_gaps_and_the_last_two_pages_at_the_bottom()
        {
            WithMain((main, all) =>
            {
                ShowOffScreen(main);
                main.UpdateLayout();
                var items = All((DependencyObject)main.Content).Concat(main.Pages.Select(p => (DependencyObject)p.Value)).OfType<ListBox>().First().Items.Cast<ListBoxItem>().ToList();
                Assert.Equal(main.Pages.Count, items.Count);
                string TitleOf(ListBoxItem i) => Texts(i).First();
                double Top(ListBoxItem i) => i.TransformToAncestor(main).Transform(new Point(0, 0)).Y;
                // Half a line between App/Game and the mod tabs, and before Save Editor.
                var gaps = Enumerable.Range(1, items.Count - 1).Where(i => Top(items[i]) - (Top(items[i - 1]) + items[i - 1].ActualHeight) > 1).Select(i => TitleOf(items[i])).ToList();
                Assert.Contains("Big Mods", gaps);
                Assert.Contains("Save Editor", gaps);
                Assert.DoesNotContain("QoL", gaps);
                // Debug directly above About, at the bottom of the column.
                var column = (FrameworkElement)System.Windows.Media.VisualTreeHelper.GetParent(items[0]);
                var debug = items[items.Count - 2];
                var about = items[items.Count - 1];
                Assert.Equal("Debug", TitleOf(debug));
                Assert.Equal("About", TitleOf(about));
                Assert.True(Math.Abs(Top(debug) + debug.ActualHeight - Top(about)) < 1);
                Assert.True(Math.Abs(Top(about) + about.ActualHeight - column.ActualHeight) < 1);
            });
        }

        [Fact]
        public void A_newer_release_shows_a_marker_at_the_app_version_only_then()
        {
            WithMain((main, all) =>
            {
                Assert.False(main.UpdateShown);
                main.ShowUpdate(new ReleaseInfo("9.9.9", "https://github.com/Noramon75/NorasJalopyMods/releases/tag/v9.9.9"));
                Assert.True(main.UpdateShown);
                var links = All(main.Pages[0].Value).OfType<TextBlock>().SelectMany(t => t.Inlines.OfType<System.Windows.Documents.Hyperlink>()).ToList();
                Assert.Equal("9.9.9 available", Assert.Single(links).Inlines.OfType<System.Windows.Documents.Run>().Single().Text);
            });
        }

        [Fact]
        public void Every_mod_has_its_control()
        {
            WithMain((main, all) =>
            {
                var fixKeys = Catalog.FixKeys;
                Assert.NotEmpty(fixKeys);
                // One switch per on/off mod except the fixes, which the main window does not list.
                var modSwitches = all.OfType<ToggleSwitch>().Where(s => s.Tag is ModInfo).ToList();
                Assert.Equal(SwitchMods.Count - fixKeys.Count, modSwitches.Count);
                Assert.DoesNotContain(modSwitches, s => fixKeys.Contains(((ModInfo)s.Tag).Key));
                Assert.DoesNotContain(Texts((DependencyObject)main.Content).Concat(main.Pages.SelectMany(p => Texts(p.Value))), FixNames.Contains);
                // Crossed swords after every mod that cannot be on together with another (either direction).
                var conflicting = ShownMods.Where(m => Catalog.ConflictsWith(m.Key, false).Count > 0).ToList();
                Assert.NotEmpty(conflicting);
                Assert.Equal(conflicting.Count, all.OfType<IconView>().Count(i => i.Shape == Icons.Conflict));
                // One three-way switch per three-way mod (Radio plays your own music, MusicSource, shows as two
                // switches; Hard mode, SwitchPerOption, as one switch per level), one drop-down list
                // per other mod with options.
                var threeWays = all.OfType<ThreeWaySwitch>().Where(s => s.Tag is ModInfo).ToList();
                int threeWayMods = Catalog.Mods.Count(m => m.ThreeWay && !m.MusicSource && !m.SwitchPerOption);
                Assert.True(threeWayMods > 0);
                Assert.Equal(threeWayMods, threeWays.Count);
                int music = Catalog.Mods.Count(m => m.MusicSource);
                int perOption = ShownMods.Count(m => m.SwitchPerOption);
                Assert.Equal(1, perOption);
                Assert.Equal(ShownMods.Count - SwitchMods.Count - threeWayMods - music - perOption, all.OfType<ComboBox>().Count(c => c.Tag is ModInfo));
                // Hard mode: the switches Hard and Hard+, each with its own "?".
                Assert.Single(all.OfType<ToggleSwitch>(), s => s.Text == "Hard");
                Assert.Single(all.OfType<ToggleSwitch>(), s => s.Text == "Hard+");
                Assert.Single(all.OfType<System.Windows.Controls.Button>(), b => System.Windows.Automation.AutomationProperties.GetName(b) == "Help for Hard+");
                // A three-way switch starts at the game's option and shows the chosen one.
                var guests = threeWays.Single(s => ((ModInfo)s.Tag).Key == "MotelGuestMoney");
                Assert.Equal("Motel guests give money: at random", guests.Text);
                guests.SelectedIndex = 2;
                Assert.Equal("Motel guests give money: never", guests.Text);
            });
        }

        [Fact]
        public void Every_category_with_several_mods_has_a_select_all()
        {
            WithMain((main, all) =>
            {
                // Select all covers on/off mods and three-way mods with an "on" option, without
                // inverted and keep-one switches (Weather), without mods usable only with another one
                // (Uncle knows it all), and without the fixes (their one switch is S.C.R.E.W. Bugs).
                var allMods = Catalog.Mods.Where(m => (!m.HasOptions || m.Options.Any(o => o.Tone == SwitchTone.On)) && !m.Inverted
                    && string.IsNullOrEmpty(m.KeepOne) && m.OnlyWith == null && !Catalog.FixKeys.Contains(m.Key)).ToList();
                var multi = allMods.GroupBy(m => m.Tab + "/" + m.Category).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                // A category whose mods are all three-way switches (Shop stock) has a three-way Select all.
                var multiThreeWay = multi.Where(name => Catalog.Mods.Where(m => m.Tab + "/" + m.Category == name).All(m => m.ThreeWay)).ToList();
                var selectAll = Switches(all, "Select all");
                var selectAll3 = all.OfType<ThreeWaySwitch>().Where(s => s.Text == "Select all").ToList();
                Assert.NotEmpty(selectAll3);
                Assert.Equal(multi.Count, selectAll.Count + selectAll3.Count);
                Assert.Equal(multiThreeWay.Count, selectAll3.Count);
            });
        }

        [Fact]
        public void Select_all_switches_its_category()
        {
            WithMain((main, all) =>
            {
                var tabs = main.Tabs;
                // The category Car of the tab Cheat: Car never dirty and the no-wear switches.
                var car = tabs.Boxes.Values.Where(b => ((ModInfo)b.Tag).Tab == ModTab.Cheats && ((ModInfo)b.Tag).Category == "Car").ToList();
                var carAll = tabs.AllBoxes.Keys.Single(s => GroupOf(s) == GroupOf(car[0]));
                car[0].Checked = true;
                Assert.Equal(CheckState.Indeterminate, carAll.CheckState);
                carAll.PerformClick();
                Assert.All(car, b => Assert.True(b.Checked));
                Assert.Equal(CheckState.Checked, carAll.CheckState);
                carAll.PerformClick();
                Assert.All(car, b => Assert.False(b.Checked));
                Assert.Equal(CheckState.Unchecked, carAll.CheckState);

                // Cheat > Loot: a bold Select all that puts a three-way switch on its "on" option.
                var scrapyard = (ThreeWaySwitch)tabs.Choices["ScrapyardParts"].Control;
                var lootAll = tabs.AllBoxes.Keys.Single(s => GroupOf(s) == GroupOf(scrapyard));
                Assert.Equal(FontWeights.Bold, lootAll.FontWeight);
                lootAll.PerformClick();
                Assert.Equal(2, scrapyard.SelectedIndex);
                Assert.Equal(CheckState.Checked, lootAll.CheckState);
                lootAll.PerformClick();
                Assert.Equal(0, scrapyard.SelectedIndex);
                Assert.Equal(CheckState.Unchecked, lootAll.CheckState);
            });
        }

        [Fact]
        public void The_three_way_select_all_sets_every_shop()
        {
            WithMain((main, all) =>
            {
                var tabs = main.Tabs;
                // QoL > Shops: the three-way Select all shows left or right only when all shops agree,
                // else the middle; a picked position sets every shop, the middle too while it is
                // shown for a mix.
                var shops = tabs.Choices.Values.Where(c => c.Mod.Key.StartsWith("Shop", StringComparison.Ordinal) && c.Mod.Tab == ModTab.QualityOfLife)
                    .Select(c => (ThreeWaySwitch)c.Control).ToList();
                Assert.True(shops.Count > 1);
                var shopsAll = tabs.AllSwitches.Keys.Single(s => GroupOf(s) == GroupOf(shops[0]));
                string Positions() => string.Join(",", shops.Select(s => ((ModInfo)s.Tag).Options[s.SelectedIndex].Position));
                string Each(int position) => string.Join(",", shops.Select(_ => position));
                Assert.Equal(FontWeights.Bold, shopsAll.FontWeight);
                Assert.Equal(0, shopsAll.SelectedIndex);
                shops[0].SelectedIndex = ModView.PositionIndex((ModInfo)shops[0].Tag, 2);
                Assert.Equal(1, shopsAll.SelectedIndex);
                shopsAll.Pick(2);
                Assert.Equal(Each(2), Positions());
                Assert.Equal(2, shopsAll.SelectedIndex);
                shops[0].SelectedIndex = 0;
                Assert.Equal(1, shopsAll.SelectedIndex);
                shopsAll.Pick(1);
                Assert.Equal(Each(1), Positions());
                Assert.Equal(1, shopsAll.SelectedIndex);
                shopsAll.Pick(0);
                Assert.Equal(Each(0), Positions());
                Assert.Equal(0, shopsAll.SelectedIndex);
            });
        }

        [Fact]
        public void Road_and_weather_have_headings_and_labels_without_the_prefix()
        {
            WithMain((main, all) =>
            {
                var cheat = main.Pages.Single(p => p.Key == "Cheat").Value;
                var texts = Texts(cheat).ToList();
                Assert.Single(texts, t => t == "Road");
                Assert.Single(texts, t => t == "Weather");
                var labels = All(cheat).OfType<ToggleSwitch>().Where(s => s.Tag is ModInfo m && m.KeepOne != null).Select(s => s.Text).ToList();
                Assert.Equal(new[] { "Good", "Poor", "Bad", "Sun", "Fog", "Light rain", "Heavy rain" }, labels);
                // The catalog names stay in full.
                Assert.Equal("Road: Bad", Catalog.Find("Road.NoBad").Name);
                Assert.DoesNotContain(texts, t => t.StartsWith("The Weather and Road switches", StringComparison.Ordinal));
            });
        }

        [Fact]
        public void The_last_switch_of_a_keep_one_group_is_blocked()
        {
            WithMain((main, all) =>
            {
                var boxes = main.Tabs.Boxes.Values.Where(b => !string.IsNullOrEmpty(((ModInfo)b.Tag).KeepOne)).ToList();
                var weather = boxes.Where(b => ((ModInfo)b.Tag).Key.StartsWith("Weather.", StringComparison.Ordinal)).ToList();
                var road = boxes.Where(b => ((ModInfo)b.Tag).Key.StartsWith("Road.", StringComparison.Ordinal)).ToList();
                Assert.Equal(4, weather.Count);
                Assert.All(weather, b => Assert.True(b.Checked));
                for (int i = 0; i < 3; i++) { weather[i].Checked = false; }
                weather[3].PerformClick();
                Assert.True(weather[3].Blocked);
                Assert.True(weather[3].Checked);
                weather[0].Checked = true;
                Assert.False(weather[3].Blocked);
                for (int i = 1; i < 3; i++) { weather[i].Checked = true; }
                // Road is a keep-one group of its own in the same category.
                Assert.Equal(3, road.Count);
                Assert.All(road, b => Assert.True(b.Checked));
                for (int i = 0; i < 2; i++) { road[i].Checked = false; }
                road[2].PerformClick();
                Assert.True(road[2].Blocked);
                Assert.True(road[2].Checked);
                Assert.False(weather[3].Blocked);
            });
        }

        [Fact]
        public void Time_trial_asks_and_then_locks_the_mods_that_block_a_record()
        {
            WithMain((main, all) =>
            {
                ShowOffScreen(main);
                var boxes = main.Tabs.Boxes;
                var noWear = boxes.Values.Where(b => ((ModInfo)b.Tag).Tab == ModTab.Cheats && ((ModInfo)b.Tag).Category == "Car").ToList()[1];
                // They stay blocked (and off) until it is off again.
                var noWearSign = main.Tabs.TrialSigns[((ModInfo)noWear.Tag).Key];
                var oilSign = main.Tabs.TrialSigns["RealisticOil"];
                Assert.Equal(System.Windows.Visibility.Collapsed, noWearSign.Visibility);
                // The question names no mods; Yes switches Time trial on.
                wpf.AnswerWith = title => title == "Time trial" ? MsgResult.Yes : null;
                boxes["TimeTrial"].Checked = true;
                Assert.Single(wpf.Dialogs);
                Assert.Contains("Time trial may turn off some mods; turn it on?", wpf.Dialogs[0]);
                wpf.Dialogs.Clear();
                wpf.AnswerWith = null;
                Assert.True(boxes["TimeTrial"].Checked);
                Assert.True(noWear.Blocked);
                Assert.False(noWear.Checked);
                // The stopwatch signs: red and struck through on the locked mod, green with a "!" on the oil Time trial keeps on.
                Assert.Equal(System.Windows.Visibility.Visible, noWearSign.Visibility);
                Assert.Same(Visuals.Red, noWearSign.Foreground);
                Assert.Same(Icons.Trial, noWearSign.Shape);
                Assert.Equal(IconMark.Struck, noWearSign.Mark);
                Assert.Equal(System.Windows.Visibility.Visible, oilSign.Visibility);
                Assert.Same(Visuals.ForestGreen, oilSign.Foreground);
                Assert.Equal(IconMark.Required, oilSign.Mark);
                PictureOf(main, "Cheat", "time-trial-locks");
                Assert.True(boxes["RealisticOil"].Checked);
                Assert.True(boxes["RealisticOil"].Blocked);
                boxes["TimeTrial"].Checked = false;
                Assert.False(noWear.Blocked);
                Assert.False(noWear.Checked);
                // With the oil on already and nothing locked on, nothing changes and nothing is asked.
                boxes["TimeTrial"].Checked = true;
                Assert.Empty(wpf.Dialogs);
                Assert.True(boxes["TimeTrial"].Checked);
                boxes["TimeTrial"].Checked = false;
                // Without an answer the question counts as No: Time trial goes off again.
                boxes["RealisticOil"].Checked = false;
                boxes["TimeTrial"].Checked = true;
                Assert.Single(wpf.Dialogs);
                Assert.False(boxes["TimeTrial"].Checked);
                Assert.False(boxes["RealisticOil"].Checked);
                wpf.Dialogs.Clear();
                Assert.Equal(System.Windows.Visibility.Collapsed, noWearSign.Visibility);
                Assert.Equal(System.Windows.Visibility.Collapsed, oilSign.Visibility);
            });
        }

        [Fact]
        public void Hard_mode_asks_once_when_switched_on_and_locks_the_other_mods()
        {
            WithMain((main, all) =>
            {
                ShowOffScreen(main);
                var boxes = main.Tabs.Boxes;
                var hard = main.Tabs.Choices["HardMode"];
                var kitSign = main.Tabs.TrialSigns["SuperRepairKit"];
                boxes["SuperRepairKit"].Checked = true;
                // Without an answer the question counts as No: Hard mode stays off, nothing changes.
                hard.SelectedIndex = 1;
                Assert.Single(wpf.Dialogs);
                Assert.Contains("Hard mode resets the Laika, its cargo, your money and home storage, and the story, takes you to Berlin, and may turn off some mods. The save is not backed up. Read the mod's help (?) for more information. Turn it on?", wpf.Dialogs[0]);
                wpf.Dialogs.Clear();
                Assert.Equal(0, hard.SelectedIndex);
                Assert.True(boxes["SuperRepairKit"].Checked);
                // Yes: the locked mod goes off and is blocked, the required ones go on.
                wpf.AnswerWith = title => title == "Hard mode" ? MsgResult.Yes : null;
                hard.SelectedIndex = 1;
                wpf.AnswerWith = null;
                Assert.Single(wpf.Dialogs);
                wpf.Dialogs.Clear();
                Assert.Equal(1, hard.SelectedIndex);
                Assert.False(boxes["SuperRepairKit"].Checked);
                Assert.True(boxes["SuperRepairKit"].Blocked);
                Assert.Equal(System.Windows.Visibility.Visible, kitSign.Visibility);
                Assert.Same(Visuals.Red, kitSign.Foreground);
                Assert.Same(Icons.Hard, kitSign.Shape);
                Assert.Equal(IconMark.Struck, kitSign.Mark);
                PictureOf(main, "Cheat", "hard-mode-locks");
                PictureOf(main, "Economy", "hard-mode-required");
                Assert.True(boxes["MoneyCents"].Checked);
                Assert.True(boxes["MoneyCents"].Blocked);
                Assert.Same(Visuals.ForestGreen, main.Tabs.TrialSigns["MoneyCents"].Foreground);
                // S.C.R.E.W. Bugs is required: every fix on, its switch blocked, with the green sign.
                string fix = ModCatalog.Current.FixKeys[0];
                Assert.All(ModCatalog.Current.FixKeys, k => Assert.True(main.Tabs.Boxes[k].Checked));
                var bugs = main.Tabs.AllBoxes.First(e => e.Value.Contains(fix));
                Assert.True(bugs.Key.Blocked);
                var bugsSign = main.Tabs.TrialSigns[bugs.Value[0]];
                Assert.Equal(System.Windows.Visibility.Visible, bugsSign.Visibility);
                Assert.Same(Visuals.ForestGreen, bugsSign.Foreground);
                Assert.Equal(IconMark.Required, bugsSign.Mark);
                // Hard to Hard+ asks the reset's question (it resets too); No stays at Hard.
                boxes["HeadlightRepair"].Checked = true;
                Assert.True(boxes["HeadlightRepair"].Checked);
                hard.SelectedIndex = 2;
                Assert.Single(wpf.Dialogs);
                Assert.Contains("Read the mod's help (?) for more information. Turn it on?", wpf.Dialogs[0]);
                wpf.Dialogs.Clear();
                Assert.Equal(1, hard.SelectedIndex);
                Assert.True(boxes["HeadlightRepair"].Checked);
                // Yes: Hard+ turns off the Hard-only mods.
                wpf.AnswerWith = title => title == "Hard mode" ? MsgResult.Yes : null;
                hard.SelectedIndex = 2;
                Assert.Single(wpf.Dialogs);
                wpf.Dialogs.Clear();
                Assert.Equal(2, hard.SelectedIndex);
                Assert.Same(Icons.HardPlus, kitSign.Shape);
                Assert.Equal(IconMark.Struck, kitSign.Mark);
                Assert.False(boxes["HeadlightRepair"].Checked);
                Assert.Equal(0, main.Tabs.Choices["AutoRoute"].SelectedIndex);
                // Hard+ forbids returning home: the one-time actions that move the save are greyed.
                var story = ButtonNamed(all, "Reset story");
                var port = ButtonNamed(all, "Port to city");
                Assert.False(story.IsEnabled);
                Assert.False(port.IsEnabled);
                // Hard+ to Hard asks its own short question (no reset); No stays at Hard+.
                wpf.AnswerWith = null;
                hard.SelectedIndex = 1;
                Assert.Single(wpf.Dialogs);
                Assert.Contains("Hard applies from the next game start; the save is not reset. Switch to Hard?", wpf.Dialogs[0]);
                wpf.Dialogs.Clear();
                Assert.Equal(2, hard.SelectedIndex);
                Assert.False(story.IsEnabled);
                wpf.AnswerWith = title => title == "Hard mode" ? MsgResult.Yes : null;
                hard.SelectedIndex = 1;
                Assert.True(story.IsEnabled);
                Assert.True(port.IsEnabled);
                hard.SelectedIndex = 2;
                wpf.AnswerWith = null;
                wpf.Dialogs.Clear();
                // Off and on again asks again.
                hard.SelectedIndex = 0;
                Assert.Empty(wpf.Dialogs);
                Assert.True(story.IsEnabled);
                Assert.False(boxes["SuperRepairKit"].Blocked);
                Assert.Equal(System.Windows.Visibility.Collapsed, kitSign.Visibility);
                hard.SelectedIndex = 1;
                Assert.Single(wpf.Dialogs);
                wpf.Dialogs.Clear();
                Assert.Equal(0, hard.SelectedIndex);
            });
        }

        // Reset switches Hard mode off; the next switch-on resets the save again, so it asks again.
        [Fact]
        public void Hard_mode_asks_again_after_Reset()
        {
            WithMain((main, all) =>
            {
                var hard = main.Tabs.Choices["HardMode"];
                Assert.Equal(1, hard.SelectedIndex);
                Assert.Empty(wpf.Dialogs);
                wpf.AnswerWith = title => title == "Reset" ? MsgResult.Ok : null;
                all.OfType<Button>().Single(b => Equals(b.Content, "Reset")).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                // Written in the background; the wait cursor goes at the end.
                for (int i = 0; i < 500 && System.Windows.Input.Mouse.OverrideCursor != null; i++) { System.Threading.Thread.Sleep(10); WpfThread.Pump(); }
                Assert.Null(System.Windows.Input.Mouse.OverrideCursor);
                wpf.AnswerWith = null;
                Assert.Equal(0, hard.SelectedIndex);
                Assert.Single(wpf.Dialogs);
                wpf.Dialogs.Clear();
                hard.SelectedIndex = 1;
                Assert.Single(wpf.Dialogs);
                Assert.Contains("The save is not backed up.", wpf.Dialogs[0]);
                wpf.Dialogs.Clear();
                Assert.Equal(0, hard.SelectedIndex);
            }, settingsText: "HardMode=hard\r\n");
        }

        // The parts of Hard+ (required there, locked in Hard) and of the border control (required in both).
        static readonly string[] HardPlusKeys = { "HardUnpaidCrowbar", "HardUnpaidJack" };
        static List<string> PartKeys => Catalog.Mods.Where(m => m.DebugOnly).Select(m => m.Key).ToList();
        // The display of the boxes is usable with Hard mode but not turned on by it.
        static readonly string[] DisplayKeys = { "BorderBoxes" };
        static List<string> KeptKeys => PartKeys.Except(DisplayKeys).ToList();
        static List<string> BorderKeys => KeptKeys.Except(HardPlusKeys).ToList();

        // The parts of Hard mode's border control: the release window does not show them, but
        // switches them with Hard mode, so the selection writes them.
        [Fact]
        public void The_release_window_hides_the_border_control_parts_and_switches_them_with_Hard_mode()
        {
            WithMain((main, all) =>
            {
                ShowOffScreen(main);
                Assert.Equal(8, PartKeys.Count);
                Assert.DoesNotContain(all.OfType<ToggleSwitch>(), s => s.Tag is ModInfo m && m.DebugOnly);
                var names = Catalog.Mods.Where(m => m.DebugOnly).Select(m => m.Name).ToList();
                Assert.DoesNotContain(main.Pages.SelectMany(p => Texts(p.Value)), names.Contains);
                var hard = main.Tabs.Choices["HardMode"];
                wpf.AnswerWith = title => title == "Hard mode" ? MsgResult.Yes : null;
                hard.SelectedIndex = 2;
                wpf.AnswerWith = null;
                Assert.Single(wpf.Dialogs);
                wpf.Dialogs.Clear();
                Assert.All(KeptKeys, k => Assert.True(main.Tabs.Boxes[k].Checked, k));
                hard.SelectedIndex = 0;
                Assert.All(PartKeys, k => Assert.False(main.Tabs.Boxes[k].Checked, k));
            }, devOptions: false);
        }

        // The debug build shows them below Hard mode, kept on by it unless its rules are lifted.
        [Fact]
        public void The_dev_window_shows_the_border_control_parts_kept_on_by_Hard_mode()
        {
            WithMain((main, all) =>
            {
                ShowOffScreen(main);
                Assert.Equal(PartKeys.OrderBy(k => k), all.OfType<ToggleSwitch>().Where(s => s.Tag is ModInfo m && m.DebugOnly).Select(s => ((ModInfo)s.Tag).Key).OrderBy(k => k));
                Assert.All(PartKeys, k => Assert.True(main.Tabs.Boxes[k].Blocked, k));
                // They are a section of the page Debug, not of Big Mods.
                var onDebug = All(main.Pages.Single(p => p.Key == "Debug").Value).OfType<ToggleSwitch>().Where(s => s.Tag is ModInfo m && m.DebugOnly).Select(s => ((ModInfo)s.Tag).Key);
                Assert.Equal(PartKeys.OrderBy(k => k), onDebug.OrderBy(k => k));
                Assert.DoesNotContain(All(main.Pages.Single(p => p.Key == "Big Mods").Value).OfType<ToggleSwitch>(), s => s.Tag is ModInfo m && m.DebugOnly);
                var hard = main.Tabs.Choices["HardMode"];
                wpf.AnswerWith = title => title == "Hard mode" ? MsgResult.Yes : null;
                hard.SelectedIndex = 1;
                // Hard keeps the border parts on; the parts of Hard+ stay off and locked.
                Assert.All(BorderKeys, k => Assert.True(main.Tabs.Boxes[k].Checked && main.Tabs.Boxes[k].Blocked, k));
                Assert.All(HardPlusKeys, k => Assert.True(!main.Tabs.Boxes[k].Checked && main.Tabs.Boxes[k].Blocked, k));
                hard.SelectedIndex = 2;
                Assert.All(KeptKeys, k => Assert.True(main.Tabs.Boxes[k].Checked && main.Tabs.Boxes[k].Blocked, k));
                hard.SelectedIndex = 1;
                Assert.All(HardPlusKeys, k => Assert.False(main.Tabs.Boxes[k].Checked, k));
                wpf.AnswerWith = null;
                wpf.Dialogs.Clear();
            }, devOptions: true);
        }

        // With "Allow all mods in Hard mode" each can be switched alone, still only with Hard mode.
        [Fact]
        public void The_dev_window_lets_the_border_control_parts_be_switched_with_the_debug_option()
        {
            WithMain((main, all) =>
            {
                var hard = main.Tabs.Choices["HardMode"];
                hard.SelectedIndex = 1;
                Assert.All(PartKeys, k => Assert.False(main.Tabs.Boxes[k].Blocked, k));
                main.Tabs.Boxes["BorderZone"].Checked = true;
                Assert.True(main.Tabs.Boxes["BorderZone"].Checked);
                hard.SelectedIndex = 0;
                Assert.False(main.Tabs.Boxes["BorderZone"].Checked);
            }, devOptions: true, settingsText: "HardModeAllowAll=1\r\n");
        }

        [Fact]
        public void Own_radio_music_has_shuffle_uncle_and_the_source()
        {
            WithMain((main, all) =>
            {
                var radio = Switches(all, "Radio plays your own music").Single();
                var shuffle = Switches(all, "Shuffle").Single();
                var uncle = Switches(all, "Uncle knows it all").Single();
                var source = all.OfType<MusicSourcePanel>().Single();
                Assert.Equal("Radio", Title(GroupOf(radio)));
                Assert.Same(GroupOf(radio), GroupOf(source));
                Assert.Same(GroupOf(radio), GroupOf(uncle));
                // Shuffle is off while the mod is off; switched on, the mod shuffles by default.
                Assert.False(radio.Checked);
                Assert.False(shuffle.IsEnabled);
                var choice = main.Tabs.Choices["RadioMusic"];
                string Value() => choice.Mod.Options[choice.SelectedIndex].Value;
                radio.Checked = true;
                Assert.True(shuffle.IsEnabled);
                Assert.True(shuffle.Checked);
                Assert.Equal("shuffle", Value());
                shuffle.Checked = false;
                Assert.Equal("list", Value());
                // Uncle knows it all is usable only with own music, and goes off with it.
                Assert.False(uncle.Blocked);
                uncle.Checked = true;
                shuffle.Checked = true;
                radio.Checked = false;
                Assert.False(uncle.Checked);
                Assert.True(uncle.Blocked);
            });
        }

        [Fact]
        public void Fixed_time_of_day_is_a_switch_with_a_list()
        {
            WithMain((main, all) =>
            {
                var list = (ComboBox)main.Tabs.Choices["FixedTime"].Control;
                var sw = Switches(all, "Time of day fixed").Single();
                Assert.Equal(24, list.Items.Count);
                Assert.False(list.IsEnabled);
                sw.Checked = true;
                Assert.True(list.IsEnabled);
                Assert.Equal("12:00", list.SelectedItem);
            });
        }

        [Fact]
        public void The_fixes_switch_together()
        {
            WithMain((main, all) =>
            {
                var fixes = Switches(all, ModView.BugsName).Single();
                Assert.Equal("Bugs", Title(GroupOf(fixes)));
                Assert.Equal(FontWeights.Bold, fixes.FontWeight);
                Assert.Equal(CheckState.Unchecked, fixes.CheckState);
                fixes.PerformClick();
                Assert.Equal(CheckState.Checked, fixes.CheckState);
                fixes.PerformClick();
                Assert.Equal(CheckState.Unchecked, fixes.CheckState);
                // Wrecks hold every engine part requires the wreck fix, and so all fixes; while it is on they stay on.
                var wrecks = main.Tabs.Boxes["WreckParts"];
                wrecks.Checked = true;
                Assert.Equal(CheckState.Checked, fixes.CheckState);
                fixes.PerformClick();
                Assert.Equal(CheckState.Checked, fixes.CheckState);
                wrecks.Checked = false;
                fixes.PerformClick();
                Assert.Equal(CheckState.Unchecked, fixes.CheckState);
            });
        }

        [Fact]
        public void The_bug_list_names_each_fix_by_area()
        {
            WithMain((main, all) =>
            {
                var button = all.OfType<Button>().Single(b => AutomationProperties.GetName(b) == "List of the bug fixes");
                Assert.Equal("Bugs", Title(GroupOf(button)));
                ShowOffScreen(main);
                wpf.WithRealDialogs(() =>
                {
                    button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    WpfThread.Pump();
                    var box = main.Dialogs.CurrentBox;
                    var inDialog = All(box).ToList();
                    var areas = inDialog.OfType<App.GroupBox>().Select(Title).ToList();
                    var order = new[] { "Save, menus, and story", "Car, driving, and parts", "Remaining", "Economy, items, and motel", "World, routes, and borders" };
                    Assert.True(areas.Count >= 3);
                    Assert.Equal(order.Where(areas.Contains), areas);
                    // Each fix once, by name, without a switch.
                    Assert.Equal(Catalog.FixKeys.Count, inDialog.OfType<TextBlock>().Count(t => FixNames.Contains(t.Text)));
                    Assert.Empty(inDialog.OfType<SwitchBase>());
                    // Opened, the list stands at its start, and scrolled to its end the last box shows
                    // its bottom line.
                    var list = inDialog.OfType<ScrollViewer>().Single();
                    Assert.Equal(0, list.VerticalOffset);
                    Picture(main, "dialog-bug-list");
                    var header = ((StackPanel)inDialog.OfType<App.GroupBox>().First().Child).Children.OfType<TextBlock>().First();
                    Assert.Equal(Visuals.HeaderFontSize, header.FontSize);
                    list.ScrollToEnd();
                    main.UpdateLayout();
                    var last = inDialog.OfType<App.GroupBox>().Last();
                    double bottom = last.TransformToAncestor(list).TransformBounds(new Rect(last.RenderSize)).Bottom;
                    Assert.True(bottom <= list.ViewportHeight + 0.5, "last box ends at " + bottom + " of " + list.ViewportHeight);
                    // The help of a fix opens over the list, which is back where it was afterwards.
                    double offset = list.VerticalOffset;
                    var help = inDialog.OfType<Button>().Last(b => AutomationProperties.GetName(b).StartsWith("Help for "));
                    help.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    WpfThread.Pump();
                    Assert.NotSame(box, main.Dialogs.CurrentBox);
                    main.Dialogs.Current.Finish(null);
                    WpfThread.Pump();
                    Assert.Same(box, main.Dialogs.CurrentBox);
                    Assert.True(box.IsVisible);
                    Assert.Equal(offset, list.VerticalOffset);
                    main.Dialogs.Current.Finish(null);
                    Assert.Null(main.Dialogs.Current);
                });
            });
        }

        // The dialogs of the main window over the page they are opened from.
        [Fact]
        public void The_dialogs_open_inside_the_window()
        {
            WithMain((main, all) =>
            {
                ShowOffScreen(main);
                wpf.WithRealDialogs(() =>
                {
                    void Shown(Dialog dialog, string picture)
                    {
                        _ = main.Dialogs.Show(dialog);
                        WpfThread.Pump();
                        var box = main.Dialogs.CurrentBox;
                        Assert.All(All(box).OfType<Button>(), b => Assert.True(b.IsVisible && b.ActualWidth > 0));
                        Assert.All(All(box).OfType<Slider>(), s => Assert.True(s.ActualWidth >= 200));
                        Picture(main, picture);
                        dialog.Finish(null);
                        WpfThread.Pump();
                        Assert.Null(main.Dialogs.Current);
                    }
                    void Help(string key, string picture)
                    {
                        var mod = Catalog.Mods.Single(m => m.Key == key);
                        Shown(App.MessageBox.Create(mod.Name, mod.Help), picture);
                    }
                    main.SelectPage(4);
                    Help("InfoText", "dialog-help-long");
                    Help("PriceInfo", "dialog-help-table");
                    Help("LaikaDriver", "dialog-help-labels");
                    Shown(App.MessageBox.Create("Reset", "Switch all mods off now?\nThe game stays prepared for the mods; switch them on again and press Apply to use them.", MsgButtons.OkCancel, MsgIcon.Question), "dialog-question");
                    Shown(App.MessageBox.Create("Apply", "These mods cannot be combined:\n- One and two\n- Three and four", icon: MsgIcon.Error), "dialog-error");
                    Shown(new GameFolderDialog(new[] { @"C:\Program Files (x86)\Steam\steamapps\common\Jalopy" }, null), "dialog-game-folder");
                    Shown(new ColorSwatch.ColorDialog(System.Windows.Media.Colors.SteelBlue), "dialog-colour");
                    Shown(new SaveEditorPage.RestoreDialog(new[] { @"C:\b\2026-12-24_120000", @"C:\b\2026-12-23_120000" }), "dialog-restore");
                    // At the smallest size of the window too.
                    main.Width = main.MinWidth;
                    main.Height = main.MinHeight;
                    main.UpdateLayout();
                    Help("InfoText", "dialog-help-small");
                });
            });
        }

        [Fact]
        public void Closing_the_window_with_unsaved_changes_asks_first()
        {
            string save = temp.Sub("save");
            Directory.CreateDirectory(save);
            File.WriteAllBytes(Path.Combine(save, "moneyAmount"), Es2Record.Create("", 923).ToBytes());
            WithMain((main, all) =>
            {
                ShowOffScreen(main);
                bool gone = false;
                main.Closed += (s, e) => gone = true;
                var editor = (SaveEditorPage)main.Pages.Single(p => p.Value is SaveEditorPage).Value;
                main.SelectPage(main.Pages.ToList().FindIndex(p => p.Value == editor));
                while (!editor.Loading.IsCompleted) { WpfThread.Pump(); }
                WpfThread.Pump();
                All(editor).OfType<NumberBox>().Single(n => n.Value == 923).Value = 5000;
                Assert.True(editor.HasUnsavedChanges);
                wpf.WithRealDialogs(() =>
                {
                    main.Close();
                    main.Close();
                    WpfThread.Pump();
                    // Asked once; No keeps the window.
                    var question = main.Dialogs.Current;
                    Assert.Equal("Save editor", question.Title);
                    question.Finish(MsgResult.No);
                    WpfThread.Pump();
                    Assert.Null(main.Dialogs.Current);
                    Assert.False(gone);
                    main.Close();
                    WpfThread.Pump();
                    main.Dialogs.Current.Finish(MsgResult.Yes);
                    WpfThread.Pump();
                    Assert.True(gone);
                });
            });
        }

        [Fact]
        public void Cheat_ends_with_the_one_time_actions()
        {
            WithMain((main, all) =>
            {
                var reset = ButtonNamed(all, "Reset story");
                var port = ButtonNamed(all, "Port to city");
                var town = all.OfType<ComboBox>().Single(c => AutomationProperties.GetName(c) == "Town");
                Assert.Equal("One time actions", Title(GroupOf(reset)));
                Assert.Equal("One time actions", Title(GroupOf(port)));
                Assert.Equal(7, town.Items.Count);
                Assert.Equal("Berlin (home)", town.SelectedItem);
                Assert.Same(LogicalTreeHelper.GetParent(port), LogicalTreeHelper.GetParent(town));
                Assert.Equal(2, all.OfType<Button>().Count(b => AutomationProperties.GetName(b) is "Help for Reset story" or "Help for Port to city"));
            });
        }

        static void PictureOf(MainWindow main, string page, string name)
        {
            main.SelectPage(main.Pages.Select(p => p.Key).ToList().IndexOf(page));
            Picture(main, name);
        }

        // Pictures of every page (NJM_PICTURES), a long one also scrolled to its end.
        [Fact]
        public void Every_page_draws()
        {
            WithMain((main, all) =>
            {
                main.Tabs.Boxes.Values.First(b => ((ModInfo)b.Tag).Tab == ModTab.Cheats).Checked = true;
                ShowOffScreen(main);
                for (int i = 0; i < main.Pages.Count; i++)
                {
                    main.SelectPage(i);
                    main.UpdateLayout();
                    Assert.True(main.Pages[i].Value.ActualHeight > 0, main.Pages[i].Key + " is not laid out");
                    Picture(main, "main-" + i);
                    if (main.Pages[i].Value is ScrollViewer scroll && scroll.ScrollableHeight > 0)
                    {
                        scroll.ScrollToEnd();
                        main.UpdateLayout();
                        Picture(main, "main-" + i + "-end");
                    }
                }
            });
        }
    }
}
