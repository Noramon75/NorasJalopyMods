using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // Main window: a navigation column on the left (App, Game, the mod tabs of ModView while they have
    // mods, Save Editor, with half a line of space between these groups; Debug and About at the bottom), the selected page beside it, below them
    // the buttons Apply, Reset, and Start game in one row, and a status line at the bottom. The tab
    // App shows what the mod collection installs (with Restore original), the tab Game the game
    // folder and its state (with the save folder), the page Save Editor the
    // save's values (SaveEditorPage), the tab Debug the logging switches; the other pages are the mods (ModTabs).
    internal sealed partial class MainWindow : DialogWindow
    {
        static readonly ModCatalog Catalog = ModCatalog.Current;

        readonly AppPaths paths;
        readonly Func<bool> gameRunning;
        // The files Apply copies into the game lie in the package's folder for game 1.0: the mod
        // assembly and the rebuilt Mono runtime (docs/mono-runtime.md).
        readonly string modAssemblySource = Path.Combine(AppContext.BaseDirectory, PatchInfo.GameFilesFolder, AppInfo.ModAssemblySourceFile);
        readonly string runtimeSource = Path.Combine(AppContext.BaseDirectory, PatchInfo.GameFilesFolder, PatchInfo.RuntimePackageFolder, PatchInfo.MonoDllName);
        readonly ModTabs modTabs;
        Dictionary<string, ToggleSwitch> boxes => modTabs.Boxes;
        Dictionary<ToggleSwitch, List<string>> allBoxes => modTabs.AllBoxes;
        Dictionary<string, ModTabs.Choice> choiceBoxes => modTabs.Choices;
        // Values on the Game tab.
        readonly TextBlock folderValue = NewValue();
        readonly TextBlock versionValue = NewValue();
        readonly TextBlock storeValue = NewValue();
        readonly TextBlock gameFileValue = NewValue();
        readonly TextBlock modFileValue = NewValue();
        readonly TextBlock appVersionValue = NewValue();
        // The dot behind "App" in the navigation column while an update is offered.
        readonly IconView updateDot = new IconView(Icons.Dot, 12) { Foreground = Visuals.Blue, Visibility = Visibility.Collapsed, Margin = new Thickness(6, 0, 0, 0) };
        // "<version> available" linking to the release page; shown only when GitHub has a newer release.
        readonly TextBlock updateLink = new TextBlock { Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 3, 0) };
        readonly TextBlock backupValue = NewValue();
        readonly TextBlock settingsValue = NewValue();
        readonly TextBlock savesValue = NewValue();
        // Active mods per tab under Mod; the last line is the total.
        readonly StackPanel modsValue = new StackPanel { Margin = new Thickness(15, 0, 3, 8) };
        // The status line at the bottom: what Apply would change, or the result of the last action.
        readonly TextBlock pendingLabel = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Foreground = Visuals.Warning };
        readonly ToggleSwitch debugBox = new ToggleSwitch { Text = "Debug messages & logs", FontSize = Visuals.BaseFontSize, VerticalAlignment = VerticalAlignment.Center };
        readonly Button deleteLogsButton = Visuals.IconButton(Icons.Delete, "Delete the log files");
        readonly ToggleSwitch moreDetailsBox = new ToggleSwitch { Text = "More details", FontSize = Visuals.BaseFontSize, VerticalAlignment = VerticalAlignment.Center };
        // The groups of the mods only the debug console build shows (ModTab.Debug), listed on the tab Debug; null when there are none.
        Panel debugMods;

        // The debug console build's option (ModSettings.TimeTrialAllowAll); on the tab Debug only when devOptions is set.
        readonly ToggleSwitch allowAllBox = new ToggleSwitch { Text = "Allow all mods in Time trial", FontSize = Visuals.BaseFontSize, VerticalAlignment = VerticalAlignment.Center };
        // The same for Hard mode (ModSettings.HardModeAllowAll).
        readonly ToggleSwitch hardAllowAllBox = new ToggleSwitch { Text = "Allow all mods in Hard mode", FontSize = Visuals.BaseFontSize, VerticalAlignment = VerticalAlignment.Center };
        // The level of each mod with a lock rule at the last ConfirmLocks while it was on and not
        // lifted: a change from one level to another turns mods off without the question.
        readonly Dictionary<string, string> lockLevels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // Whether the options that exist only in the debug console build are offered, read, and written.
        readonly bool devOptions;
        readonly Button applyButton = FooterButton("Apply");
        readonly Button resetButton = FooterButton("Reset");
        readonly Button restoreButton = Visuals.IconButton(Icons.Restore, "Restore original");
        readonly Button startButton = FooterButton("Start game");
        readonly ListBox nav = new ListBox { Style = (Style)Application.Current.FindResource("NavList") };
        readonly ContentControl pageHost = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        // The pages in the order of the navigation column.
        readonly List<NavPage> pages = new List<NavPage>();
        const string SaveEditorTitle = "Save Editor";
        readonly SaveEditorPage saveEditor;
        GameFolder game;
        ModSettings saved;
        bool updating;
        // While Run changes the game files or the settings.
        bool changing;
        string startupProblem;
        // The window's content below the dialogs.
        FrameworkElement windowBody;
        bool askingToClose, closeAnyway;

        // An entry of the navigation column: its text, an optional icon (not used yet), and the page it shows.
        sealed class NavPage
        {
            public string Title;
            public IconShape Icon;
            // Half a line of space above the entry (a group boundary of the column).
            public bool GapBefore;
            // The dot behind the text, shown while the app has an update to offer (App only).
            public FrameworkElement Marker;
            public FrameworkElement Content;
        }

        // devOptions: null for the build's own setting (AppInfo.DevBuild); the Windows tests set it to
        // build the window of the debug console build. gameRunning: null for the real check; the tests
        // set it, so that a game running on the same computer does not lock the save editor for them.
        public MainWindow(AppPaths paths, GameFolder game, bool? devOptions = null, Func<bool> gameRunning = null)
        {
            this.gameRunning = gameRunning ?? Installer.GameRunning;
            this.devOptions = devOptions ?? AppInfo.DevBuild;
            this.paths = paths;
            this.game = game;
            // Editing needs a game folder identified as game 1.0 (its save values are the ones the
            // editor knows); the folder can change while the app runs, so it is asked at every read.
            saveEditor = new SaveEditorPage(paths.SaveDir, paths.SaveBackupDir,
                () => new KeyValuePair<string, bool>(this.game.Dir, this.game.State != DllState.Unsupported), this.gameRunning);
            modTabs = new ModTabs(this, Catalog, SelectionChanged, ToggleAll, SetAll, this.devOptions);
            BuildLayout();
            LoadSelection();
            ShowGame(game);
            Activated += (s, e) => ReloadChangedSelection();
            // Shown once the window is up.
            ContentRendered += (s, e) =>
            {
                if (startupProblem != null) { string problem = startupProblem; startupProblem = null; _ = Msg("Mod settings", problem, icon: MsgIcon.Warning); }
            };
        }

        // For the Windows tests (tests/Windows): the pages by title, the mod controls, and the page shown.
        internal IList<KeyValuePair<string, FrameworkElement>> Pages => pages.Select(p => new KeyValuePair<string, FrameworkElement>(p.Title, p.Content)).ToList();
        internal ModTabs Tabs => modTabs;
        internal void SelectPage(int index) => nav.SelectedIndex = index;

        static Button FooterButton(string text) =>
            new Button { Content = text, Width = 110, Height = 32, Margin = new Thickness(4), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };

        Task<MsgResult> Msg(string title, string text, MsgButtons buttons = MsgButtons.None, MsgIcon icon = MsgIcon.Information, int defaultButton = 0) =>
            MessageBox.Show(this, title, text, buttons, icon, defaultButton);

        void BuildLayout()
        {
            // Page order: App, Game, a gap, the mod tabs in ModView's order, a gap, Save Editor; Debug and
            // About at the bottom. A tab without mods is not shown.
            AddPage("App", BuildAppTab());
            AddPage("Game", BuildGameTab());
            bool first = true;
            foreach (var page in modTabs.Build(tab => tab == ModTab.Cheats ? BuildOneTimeGroup() : null))
            {
                // The debug build's parts are a section of the page Debug, not a page of their own.
                if (page.Tab == ModTab.Debug)
                {
                    ((ScrollViewer)page.Content).Content = null;
                    debugMods = page.Body;
                    continue;
                }
                AddPage(page.Title, page.Content, first);
                first = false;
            }
            AddPage(SaveEditorTitle, saveEditor, true);
            SetUpMusicSource();
            AddPage("Debug", BuildDebugTab());
            AddPage("About", BuildAboutTab());
            BuildNavigation();

            // Footer: Apply, Reset, and Start game in one row on the right; the status line is below.
            debugBox.CheckedChanged += (s, e) => { moreDetailsBox.IsEnabled = debugBox.Checked; SelectionChanged(); };
            moreDetailsBox.CheckedChanged += (s, e) => SelectionChanged();
            allowAllBox.CheckedChanged += (s, e) => SelectionChanged();
            hardAllowAllBox.CheckedChanged += (s, e) => SelectionChanged();
            Visuals.Tip(deleteLogsButton, "Delete the log files");
            deleteLogsButton.Click += async (s, e) => await DeleteLogs();
            var footer = new Grid { Margin = new Thickness(10, 6, 10, 6) };
            Visuals.Columns(footer, "*,Auto,Auto,Auto");
            Place(footer, applyButton, 1, 0);
            Place(footer, resetButton, 2, 0);
            Place(footer, startButton, 3, 0);
            Visuals.Tip(applyButton, "Installs the selected mods. They take effect at the next game start.");
            Visuals.Tip(resetButton, "Switches all mods off now. The game stays prepared for the mods, so switching them on again needs only Apply.");
            Visuals.Tip(restoreButton, "Restore original: puts the original game files back (Assembly-UnityScript.dll and mono.dll) and removes the mods from the game. The selection is kept.");
            Visuals.Tip(startButton, "Starts Jalopy.");
            applyButton.IsDefault = true;
            applyButton.Click += async (s, e) => await Apply();
            resetButton.Click += async (s, e) => await ResetMods();
            restoreButton.Click += async (s, e) => await RestoreOriginal();
            startButton.Click += async (s, e) => await StartGame();

            var status = new Border
            {
                Child = pendingLabel, Padding = new Thickness(12, 4, 12, 4), MinHeight = 26,
                BorderBrush = Visuals.Line, BorderThickness = new Thickness(0, 1, 0, 0), Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3)),
            };
            // The navigation column and the footer share one colour: the column with a line on its
            // right, the footer with a line on its top, and the corner below the column without lines.
            var side = new SolidColorBrush(Color.FromRgb(0xF7, 0xF7, 0xF7));
            var navBorder = new Border { Child = nav, Width = 180, BorderBrush = Visuals.Line, BorderThickness = new Thickness(0, 0, 1, 0), Background = side };
            var footerBorder = new Border { Child = footer, BorderBrush = Visuals.Line, BorderThickness = new Thickness(0, 1, 0, 0), Background = side };
            var corner = new Border { Background = side };

            // The status at the very bottom; above it the navigation column and the page, with the
            // corner and the footer below them.
            var body = new Grid();
            Visuals.Columns(body, "Auto,*");
            Visuals.Rows(body, "*,Auto");
            Place(body, navBorder, 0, 0);
            Place(body, pageHost, 1, 0);
            Place(body, corner, 0, 1);
            Place(body, footerBorder, 1, 1);
            var root = new DockPanel();
            DockPanel.SetDock(status, Dock.Bottom);
            root.Children.Add(status);
            root.Children.Add(body);
            windowBody = root;
            SetContent(root, pageHost);
        }

        static void Place(Grid grid, UIElement control, int column, int row)
        {
            Grid.SetColumn(control, column);
            Grid.SetRow(control, row);
            grid.Children.Add(control);
        }

        void AddPage(string title, FrameworkElement content, bool gapBefore = false, IconShape icon = null) =>
            pages.Add(new NavPage { Title = title, Icon = icon, Content = content, GapBefore = gapBefore, Marker = title == "App" ? updateDot : null });

        // The navigation column: the text of each page, with its icon in front once it has one. The
        // last two pages (Debug, About) stand at the bottom of the column (NavPanel); a gap of half a
        // line before a page is only the margin of its entry. The column does not scroll.
        void BuildNavigation()
        {
            var panel = new FrameworkElementFactory(typeof(NavPanel));
            panel.SetValue(NavPanel.BottomCountProperty, 2);
            nav.ItemsPanel = new ItemsPanelTemplate(panel);
            ScrollViewer.SetVerticalScrollBarVisibility(nav, ScrollBarVisibility.Disabled);
            var items = pages.Select(p =>
            {
                var item = new ListBoxItem { Content = NavItem(p) };
                if (p.GapBefore) { item.Margin = new Thickness(0, Visuals.BaseFontSize, 0, 0); }
                return item;
            }).ToList();
            nav.ItemsSource = items;
            nav.SelectionChanged += (s, e) =>
            {
                if (nav.SelectedIndex < 0) { return; }
                var page = pages[nav.SelectedIndex].Content;
                pageHost.Content = page;
                if (page == saveEditor) { saveEditor.Refresh(); }
            };
            nav.SelectedIndex = 0;
        }

        static FrameworkElement NavItem(NavPage page)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            if (page.Icon != null)
            {
                row.Children.Add(new IconView(page.Icon, 20) { Margin = new Thickness(0, 0, 10, 0) });
            }
            row.Children.Add(new TextBlock { Text = page.Title, VerticalAlignment = VerticalAlignment.Center });
            if (page.Marker != null) { row.Children.Add(page.Marker); }
            return row;
        }

        // A value below its bold title (more room for long paths).
        static TextBlock NewValue() => new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(15, 0, 3, 8) };

        // A text colour; null gives the theme's again.
        static void SetBrush(TextBlock block, Brush brush)
        {
            if (brush == null) { block.ClearValue(TextBlock.ForegroundProperty); } else { block.Foreground = brush; }
        }

        void SetStatus(string text, Brush brush)
        {
            pendingLabel.Text = text;
            pendingLabel.Foreground = brush;
        }

        // The tab Debug: the logging switches for testing and bug reports, and the log files.
        // Options that exist only in the debug console build (NorasJalopyMods-dev.exe) go here too,
        // when devOptions is set (the debug console build): the group Overrides (Allow all mods in Time trial and in
        // Hard mode), and the mods marked ModInfo.DebugOnly (ModTab.Debug) as groups below.
        FrameworkElement BuildDebugTab()
        {
            var flow = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            // Headed groups like the categories of the mod tabs: the logging switches, then (debug console build only) the overrides.
            var logging = new GroupBox("Logging");
            var debugRow = new StackPanel { Orientation = Orientation.Horizontal };
            debugRow.Children.Add(debugBox);
            debugRow.Children.Add(deleteLogsButton);
            debugRow.Children.Add(modTabs.HelpButton("Debug messages & logs",
                "off: the log file has only what the mods did and what went wrong.\non: the mods' debug lines go to the log file and on the screen, and the log file also gets everything the game logs itself.\n\nEvery game start writes a log file to the folder logs of the settings folder (tab App). Please attach it to a bug report."));
            logging.Body.Children.Add(debugRow);
            var detailsRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            moreDetailsBox.HorizontalAlignment = HorizontalAlignment.Left;
            detailsRow.Children.Add(moreDetailsBox);
            detailsRow.Children.Add(modTabs.HelpButton("More details", "Also logs what repeats while playing, such as the wear and drain that the cheats prevent, to the log file and the screen.\n\nOnly available while Debug messages & logs is on."));
            logging.Body.Children.Add(detailsRow);
            flow.Children.Add(logging);
            if (devOptions)
            {
                var overrides = new GroupBox("Overrides");
                var trialRow = new StackPanel { Orientation = Orientation.Horizontal };
                trialRow.Children.Add(allowAllBox);
                trialRow.Children.Add(modTabs.HelpButton(allowAllBox.Text, "Time trial locks nothing, and its wear check does not end a run, so the clock and the lines can be tested with the cheats on.\n\nOnly in this build; it is stored in its own mods.ini."));
                overrides.Body.Children.Add(trialRow);
                var hardRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
                hardRow.Children.Add(hardAllowAllBox);
                hardRow.Children.Add(modTabs.HelpButton(hardAllowAllBox.Text, "Hard mode locks and requires nothing, so its rules can be tested with any mods.\n\nOnly in this build; it is stored in its own mods.ini."));
                overrides.Body.Children.Add(hardRow);
                flow.Children.Add(overrides);
            }
            if (debugMods != null)
            {
                debugMods.Margin = new Thickness(0);
                flow.Children.Add(debugMods);
            }
            return new ScrollViewer { Content = new Border { Padding = new Thickness(12), Child = flow } };
        }

        // The tab About: what the app is, how it works, and its licence.
        FrameworkElement BuildAboutTab()
        {
            var flow = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
            TextBlock Para(string text, FontWeight? weight = null, double top = 0) =>
                Visuals.Text(text, Visuals.BaseFontSize, weight, margin: new Thickness(3, top, 3, 6));
            TextBlock Head(string text) => Para(text, FontWeights.Bold, 10);
            // A list item: the wrapped lines start below the text, not below the bullet.
            FrameworkElement Bullet(string text, IconShape icon = null, string after = null)
            {
                var row = new Grid { Margin = new Thickness(3, 0, 3, 4) };
                Visuals.Columns(row, "Auto,*");
                row.Children.Add(new TextBlock { Text = "•", Margin = new Thickness(0, 0, 8, 0) });
                var body = Visuals.Text(text);
                if (icon != null) { body.Inlines.Add(Visuals.InText(icon)); body.Inlines.Add(after); }
                Grid.SetColumn(body, 1);
                row.Children.Add(body);
                return row;
            }
            flow.Children.Add(Para("A mod collection for Jalopy: bug fixes, quality-of-life tweaks, cheats, and more, switched on and off in this app."));
            flow.Children.Add(Para("It needs game version 1.0 (original_jalopy on Steam, 1.09 on GOG). Check the internet for how to switch the version on Steam or GOG."));
            flow.Children.Add(Head("Use at your own risk"));
            flow.Children.Add(Para("The mods change the game's code. Back up your saves (folder button on the tab Game) before you use them."));
            flow.Children.Add(Head("Good to know"));
            flow.Children.Add(Bullet("Save before trying a mod with a warning sign (", Icons.Warning, "); hover the sign to see why."));
            flow.Children.Add(Bullet("Every game start writes a log file to the folder logs of the settings folder; the tab Debug makes it log more."));
            flow.Children.Add(Bullet("Saves stay loadable without the mods. What a cheat did in the game (money, repaired parts) stays in the save."));
            flow.Children.Add(Bullet("Only game version 1.0 is supported; the app checks the game file before it changes anything and keeps a backup of the original."));
            flow.Children.Add(Head("Licence"));
            flow.Children.Add(Para("MIT License, see LICENSE.txt. An unofficial fan project, not connected to the makers of Jalopy."));
            flow.Children.Add(Para("Third-party components (details in THIRD-PARTY-NOTICES.txt):"));
            flow.Children.Add(Bullet("Mono.Cecil by Jb Evain, MIT License: patches the game file."));
            flow.Children.Add(Bullet("Mono runtime, GNU LGPL 2: the repaired version that fixes the game's random crashes."));
            flow.Children.Add(Bullet("Material Symbols by Google, Apache License 2.0: the icons of this app."));
            return new ScrollViewer { Content = new Border { Padding = new Thickness(12), Child = flow } };
        }

        // The tab Game: the game, its files, and the save. The mod collection's own state is on the
        // tab App.
        FrameworkElement BuildGameTab()
        {
            var select = Visuals.IconButton(Icons.Select, "Select another game folder");
            select.Click += async (s, e) => await ChangeFolder();
            Visuals.Tip(select, "Choose another Jalopy folder.");
            var openSaves = Visuals.IconButton(Icons.Folder, "Open the save folder");
            Visuals.Tip(openSaves, "Opens the folder with your save games in the file manager.");
            openSaves.Click += async (s, e) => await OpenFolder(paths.SaveDir);
            return InfoTab(new (string, FrameworkElement, FrameworkElement)?[]
            {
                ("Game version", versionValue, null),
                ("Store", storeValue, null),
                ("Game folder", folderValue, select),
                ("Save folder", savesValue, openSaves),
                ("Game file", gameFileValue, null),
            });
        }

        // Asks before the window closes with save editor changes that are not saved.
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            // Not in the middle of writing the game files.
            if (changing) { e.Cancel = true; return; }
            if (e.Cancel || closeAnyway || !saveEditor.HasUnsavedChanges) { return; }
            // The question is a dialog in this window, so the window stays open for it and is closed
            // again with the answer Yes.
            e.Cancel = true;
            if (!askingToClose) { AskToClose(); }
        }

        async void AskToClose()
        {
            askingToClose = true;
            closeAnyway = await Msg("Save editor", "Drop the changes that are not saved?", MsgButtons.YesNo, MsgIcon.Question) == MsgResult.Yes;
            askingToClose = false;
            // Not at once: Close fails while the window still handles the first attempt.
            if (closeAnyway) { _ = Dispatcher.BeginInvoke(new Action(Close)); }
        }

        // The tab App: what the mod collection installs and keeps. Restore original sits at the
        // backup it uses.
        FrameworkElement BuildAppTab()
        {
            appVersionValue.Text = AppInfo.Version;
            var openSettings = Visuals.IconButton(Icons.Folder, "Open the settings folder");
            Visuals.Tip(openSettings, "Opens the folder with mods.ini and the backups in the file manager.");
            openSettings.Click += async (s, e) => await OpenFolder(paths.Root);
            return InfoTab(new (string, FrameworkElement, FrameworkElement)?[]
            {
                ("App Version", appVersionValue, updateLink),
                ("Installed Mod", modFileValue, null),
                ("Backup", backupValue, restoreButton),
                ("Settings", settingsValue, openSettings),
                ("Mods active", modsValue, null),
            });
        }

        // A page of rows: each title in bold with its value below, and an
        // optional icon button on the right; null marks a separator line.
        FrameworkElement InfoTab((string Title, FrameworkElement Value, FrameworkElement Action)?[] rows)
        {
            var table = new Grid { MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Stretch };
            Visuals.Columns(table, "*,Auto");
            int r = 0;
            foreach (var entry in rows)
            {
                if (entry == null)
                {
                    table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    var line = Visuals.Rule(new Thickness(3, 4, 3, 10));
                    Grid.SetRow(line, r);
                    Grid.SetColumnSpan(line, 2);
                    table.Children.Add(line);
                    r++;
                    continue;
                }
                var row = entry.Value;
                table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var title = Visuals.Text(row.Title, Visuals.BaseFontSize, FontWeights.Bold, margin: new Thickness(3, 2, 3, 2));
                Grid.SetRow(title, r);
                table.Children.Add(title);
                Grid.SetRow(row.Value, r + 1);
                table.Children.Add(row.Value);
                if (row.Action != null)
                {
                    row.Action.VerticalAlignment = VerticalAlignment.Center;
                    row.Action.HorizontalAlignment = HorizontalAlignment.Right;
                    Grid.SetColumn(row.Action, 1);
                    Grid.SetRow(row.Action, r);
                    Grid.SetRowSpan(row.Action, 2);
                    table.Children.Add(row.Action);
                }
                r += 2;
            }
            return ModTabs.Scrolling(table);
        }

        void LoadSelection()
        {
            try
            {
                saved = ModSettings.Load(paths.ModSettingsFile, Catalog, devOptions);
                AppLog.Debug = saved.DebugMessages;
                AppLog.Log(Level.Info, "mod settings loaded: " + Selection(saved));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                AppLog.Log(Level.Warn, "mod settings could not be read: " + e.Message);
                saved = new ModSettings(Enumerable.Empty<string>(), false);
                startupProblem = "The mod settings could not be read:\n" + e.Message;
            }
            updating = true;
            foreach (var e in boxes) { e.Value.Checked = saved.Selected.Contains(e.Key) != ((ModInfo)e.Value.Tag).Inverted; }
            foreach (var e in choiceBoxes)
            {
                var mod = e.Value.Mod;
                e.Value.SelectedIndex = Math.Max(0, mod.Options.ToList().FindIndex(o => o.Value == saved.Choice(mod)));
            }
            debugBox.Checked = saved.DebugMessages;
            allowAllBox.Checked = saved.TimeTrialAllowAll;
            hardAllowAllBox.Checked = saved.HardModeAllowAll;
            RememberLockLevels(saved);
            moreDetailsBox.Checked = saved.MoreDetails;
            moreDetailsBox.IsEnabled = saved.DebugMessages;
            updating = false;
        }

        // The in-game mod menus write mods.ini too. When the player comes back to the app, it shows what
        // they changed, unless the app holds changes of its own that are not applied yet.
        void ReloadChangedSelection()
        {
            if (updating || changing || !Current().SameAs(saved)) { return; }
            try { if (ModSettings.Load(paths.ModSettingsFile, Catalog, devOptions).SameAs(saved)) { return; } }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return; }
            LoadSelection();
            UpdateControls();
        }

        string Selection(ModSettings s) => GameStatusText.Selection(Catalog, s);

        // Whether the mods.ini key of a switch is set (an inverted switch is off then).
        static bool KeySet(ToggleSwitch box) => box.Checked != ((ModInfo)box.Tag).Inverted;

        ModSettings Current() => new ModSettings(boxes.Where(b => KeySet(b.Value)).Select(b => b.Key), debugBox.Checked,
            choiceBoxes.Where(c => c.Value.SelectedIndex > 0).ToDictionary(c => c.Key, c => c.Value.Mod.Options[c.Value.SelectedIndex].Value),
            moreDetailsBox.Checked, devOptions && allowAllBox.Checked, devOptions && hardAllowAllBox.Checked);

        // One line per tab with mods ("QoL: 3 / 25"), then the total in italics. The
        // "Select all" switches are not mods and do not count.
        void UpdateModCounts(ModSettings current)
        {
            var lines = new List<(string Text, bool Total)>();
            int active = 0, total = 0;
            foreach (var tab in ModView.Order)
            {
                // The mods the release build does not show (ModInfo.DebugOnly) are not counted there.
                var mods = Catalog.Mods.Where(m => m.Tab == tab && (devOptions || !m.DebugOnly)).ToList();
                if (mods.Count == 0) { continue; }
                int on = mods.Count(current.IsActive);
                lines.Add((ModView.Title(tab) + ": " + on + " / " + mods.Count, false));
                active += on;
                total += mods.Count;
            }
            lines.Add(("Total: " + active + " / " + total, true));
            while (modsValue.Children.Count < lines.Count) { modsValue.Children.Add(new TextBlock { Margin = new Thickness(0, 0, 3, 2) }); }
            for (int i = 0; i < lines.Count; i++)
            {
                var label = (TextBlock)modsValue.Children[i];
                label.Text = lines[i].Text;
                label.FontStyle = lines[i].Total ? FontStyles.Italic : FontStyles.Normal;
            }
        }

        // A change of a mod's control (also the debug switches): the lock questions, then the
        // state of every control.
        async void SelectionChanged()
        {
            if (updating) { return; }
            await ConfirmLocks();
            UpdateControls();
        }

        // A mod with a lock rule (ModInfo.Rule: Time trial, Hard mode) switched on, or its option
        // Allow all mods switched off under it, while that turns off mods or turns on required ones,
        // or while its rule always asks: asks (ModCatalog.LockQuestion, no list). Yes turns the
        // locked mods that are on off, No switches the mod off again. A change from one level to
        // another asks the rule's ChangeQuestion when it has one (Hard to Hard+ resets the save,
        // Hard+ to Hard does not); No goes back to the level before. Without a question such a
        // change and a mod set to a value the rule does not allow while it is on turn the mods off
        // without asking. While it is on, UpdateControls keeps the locked ones blocked
        // (ModCatalog.BlockReason) and the required ones on (ModCatalog.RequiredBy).
        async Task ConfirmLocks()
        {
            var current = Current();
            foreach (var mod in Catalog.Mods.Where(m => m.Rule != null).ToList())
            {
                string before;
                bool wasOn = lockLevels.TryGetValue(mod.Key, out before);
                if (!current.IsActive(mod) || current.Lifted(mod)) { lockLevels.Remove(mod.Key); continue; }
                string level = LockLevel(mod, current);
                lockLevels[mod.Key] = level;
                string change = wasOn && before != level && mod.Rule.ChangeQuestion != null ? mod.Rule.ChangeQuestion(before, level) : null;
                bool ask = change != null || (!wasOn && Catalog.AsksOnSwitchOn(mod.Key, current));
                if (!ask && !Catalog.ChangesOthers(mod.Key, current)) { continue; }
                bool yes = !ask || await Msg(mod.Name, change ?? ModCatalog.LockQuestion(mod), MsgButtons.YesNo, MsgIcon.Question) == MsgResult.Yes;
                if (!yes && change != null)
                {
                    AppLog.Log(Level.Info, mod.Key + " change from " + before + " to " + level + ": no, back to " + before);
                    updating = true;
                    choiceBoxes[mod.Key].SelectedIndex = Math.Max(0, mod.Options.ToList().FindIndex(o => string.Equals(o.Value, before, StringComparison.OrdinalIgnoreCase)));
                    updating = false;
                    lockLevels[mod.Key] = before;
                    current = Current();
                    continue;
                }
                var on = Catalog.LockedOn(mod.Key, current);
                AppLog.Log(Level.Info, mod.Key + " set to " + level + ", turning off " + string.Join(", ", on.Select(m => m.Key)) + ": " + (yes ? "yes" : "switched off again"));
                updating = true;
                if (yes) { foreach (var m in on) { SetOff(m); } } else { SetOff(mod); lockLevels.Remove(mod.Key); }
                updating = false;
                current = Current();
            }
        }

        static string LockLevel(ModInfo mod, ModSettings settings) => mod.HasOptions ? settings.Choice(mod) : "1";

        // The levels of the mods with a lock rule that are on in the loaded settings: they were
        // agreed to before, so loading them asks nothing.
        void RememberLockLevels(ModSettings settings)
        {
            lockLevels.Clear();
            foreach (var mod in Catalog.Mods.Where(m => m.Rule != null && settings.IsActive(m) && !settings.Lifted(m))) { lockLevels[mod.Key] = LockLevel(mod, settings); }
        }

        // A mod back to the game's behavior: the mods.ini key not set, or the first option.
        void SetOff(ModInfo mod)
        {
            ModTabs.Choice choice;
            if (choiceBoxes.TryGetValue(mod.Key, out choice)) { choice.SelectedIndex = 0; }
            else if (boxes.ContainsKey(mod.Key)) { boxes[mod.Key].Checked = mod.Inverted; }
        }

        // All on unless all selectable ones are on already, then all off. Mods are switched one by
        // one, so a mod blocked by one switched on before stays off.
        async void ToggleAll(List<string> keys)
        {
            var current = Current();
            bool allOn = keys.All(k => IsFullyOn(k) || Catalog.BlockReason(k, current) != null);
            updating = true;
            foreach (string k in keys)
            {
                ModTabs.Choice choice;
                bool isChoice = choiceBoxes.TryGetValue(k, out choice);
                if (allOn)
                {
                    if (isChoice) { choice.SelectedIndex = 0; } else { boxes[k].Checked = false; }
                    continue;
                }
                if (IsFullyOn(k)) { continue; }
                bool free = (isChoice && choice.SelectedIndex > 0) || Catalog.BlockReason(k, Current()) == null;
                if (!free) { continue; }
                if (isChoice) { choice.SelectedIndex = ModView.OnIndex(choice.Mod); } else { boxes[k].Checked = true; }
            }
            updating = false;
            await ConfirmLocks();
            UpdateControls();
        }

        // A three-way "Select all" set to a position: every mod of its category to the option at that
        // position. A mod that a selected one blocks stays at the game's option (as ToggleAll).
        void SetAll(List<string> keys, int position)
        {
            updating = true;
            foreach (string k in keys)
            {
                ModTabs.Choice choice;
                if (!choiceBoxes.TryGetValue(k, out choice)) { continue; }
                int index = ModView.PositionIndex(choice.Mod, position);
                if (index < 0) { continue; }
                if (index > 0 && choice.SelectedIndex == 0 && Catalog.BlockReason(k, Current()) != null) { continue; }
                choice.SelectedIndex = index;
            }
            updating = false;
            UpdateControls();
        }

        // A switch that is on, or a three-way mod at its "on" option.
        bool IsFullyOn(string key)
        {
            ModTabs.Choice choice;
            if (choiceBoxes.TryGetValue(key, out choice)) { return choice.SelectedIndex == ModView.OnIndex(choice.Mod); }
            return boxes[key].Checked;
        }

        // A switch that is on, or a three-way mod at any option other than the game's.
        bool IsAnyOn(string key)
        {
            ModTabs.Choice choice;
            if (choiceBoxes.TryGetValue(key, out choice)) { return choice.SelectedIndex > 0; }
            return boxes[key].Checked;
        }

        // Conflicting mods are disabled while a conflicting one is selected; the tooltip says why.
        void UpdateControls()
        {
            var current = Current();
            // A mod another active mod requires (ModInfo.Requires) is switched on and kept on.
            bool forced = false;
            updating = true;
            foreach (var e in boxes)
            {
                if (KeySet(e.Value) || Catalog.RequiredBy(e.Key, current) == null) { continue; }
                e.Value.Checked = !((ModInfo)e.Value.Tag).Inverted;
                forced = true;
            }
            // A mod with options that a lock rule requires goes to its default option and is kept on.
            foreach (var e in choiceBoxes)
            {
                if (e.Value.SelectedIndex > 0 || Catalog.RequiredBy(e.Key, current) == null) { continue; }
                e.Value.SelectedIndex = e.Value.Mod.DefaultIndex;
                forced = true;
            }
            // A mod usable only with another one (ModInfo.OnlyWith) goes off with it.
            foreach (var e in boxes)
            {
                string with = ((ModInfo)e.Value.Tag).OnlyWith;
                if (with == null || !e.Value.Checked || current.Selected.Contains(with)) { continue; }
                e.Value.Checked = false;
                forced = true;
            }
            // The fixes go together (ModCatalog.FixKeys): one switched on as a requirement switches
            // them all on.
            var fixBoxes = Catalog.FixKeys.Where(boxes.ContainsKey).Select(k => boxes[k]).ToList();
            if (fixBoxes.Any(b => b.Checked) && !fixBoxes.All(b => b.Checked))
            {
                foreach (var b in fixBoxes) { b.Checked = true; }
                forced = true;
            }
            updating = false;
            if (forced) { current = Current(); }
            UpdateModCounts(current);
            UpdateTrialSigns(current);
            foreach (var e in boxes)
            {
                var mod = (ModInfo)e.Value.Tag;
                string required = Catalog.RequiredBy(e.Key, current);
                if (required != null)
                {
                    e.Value.Blocked = true;
                    Visuals.Tip(e.Value, "Cannot be switched off: " + required);
                    continue;
                }
                string reason = KeySet(e.Value) ? null : Catalog.BlockReason(e.Key, current);
                e.Value.Blocked = reason != null;
                Visuals.Tip(e.Value, Tip(mod, reason));
            }
            foreach (var e in choiceBoxes)
            {
                var mod = e.Value.Mod;
                string required = Catalog.RequiredBy(e.Key, current);
                string reason = required != null ? required : e.Value.SelectedIndex > 0 ? null : mod.MusicSource && decoderMissing != null ? decoderMissing : Catalog.BlockReason(e.Key, current);
                e.Value.Block(reason != null);
                Visuals.Tip(e.Value.Control, Tip(mod, reason));
            }
            foreach (var e in allBoxes)
            {
                bool full = e.Value.All(IsFullyOn);
                bool none = !e.Value.Any(IsAnyOn);
                e.Key.CheckState = none ? CheckState.Unchecked : full ? CheckState.Checked : CheckState.Indeterminate;
                // A "Select all" whose mods are all required (S.C.R.E.W. Bugs in Hard mode) cannot switch them off.
                string required = e.Value.Count > 0 && e.Value.All(k => Catalog.RequiredBy(k, current) != null) ? Catalog.RequiredBy(e.Value[0], current) : null;
                e.Key.Blocked = required != null;
                Visuals.Tip(e.Key, required != null ? "Cannot be switched off: " + required : null);
            }
            foreach (var e in modTabs.AllSwitches)
            {
                e.Key.SelectedIndex = ModView.SelectAllPosition(e.Value.Select(k => choiceBoxes[k].Mod.Options[choiceBoxes[k].SelectedIndex].Position));
            }
            UpdateOneTimeBlock(current);
            string pending = PendingText(current);
            SetStatus(pending ?? "", Visuals.Warning);
            applyButton.IsEnabled = pending != null;
            restoreButton.IsEnabled = game.State != DllState.Original || game.ModAssemblyPresent || game.MonoIsRuntime;
            resetButton.IsEnabled = current.AnyMod || saved.AnyMod;
        }

        // The sign after the name of a mod that a lock rule (ModInfo.Rule) locks, limits, or keeps
        // on: a stopwatch for Time trial, the level's sign for Hard mode (fire for Hard, explosion
        // for Hard+); red and struck through while the mod
        // is locked, red while only some of its values are allowed, green with a "!" while it is kept on; the tooltip names the reason.
        // Hidden otherwise (the older ModInfo.Requires pairs have no sign).
        void UpdateTrialSigns(ModSettings current)
        {
            foreach (var e in modTabs.TrialSigns)
            {
                ModInfo locker = Catalog.LockedBy(e.Key, current);
                ModInfo limiter = locker == null ? Catalog.LimitedBy(e.Key, current) : null;
                ModInfo required = Catalog.LockRequiredBy(e.Key, current);
                ModInfo by = locker ?? limiter ?? required;
                e.Value.Visibility = by != null ? Visibility.Visible : Visibility.Collapsed;
                if (by == null) { continue; }
                e.Value.Shape = by.Rule.Sign != ModLockSign.HardLevel ? Icons.Trial
                    : string.Equals(current.Choice(by), by.Options[by.Options.Count - 1].Value, StringComparison.OrdinalIgnoreCase) ? Icons.HardPlus : Icons.Hard;  // the last option is the top level, Hard+
                e.Value.Mark = locker != null ? IconMark.Struck : limiter != null ? IconMark.None : IconMark.Required;
                if (locker != null) { e.Value.Foreground = Visuals.Red; Visuals.Tip(e.Value, "Not allowed while " + locker.Name + " is on."); }
                else if (limiter != null) { e.Value.Foreground = Visuals.Red; Visuals.Tip(e.Value, "Only some settings are allowed while " + limiter.Name + " is on."); }
                else { e.Value.Foreground = Visuals.ForestGreen; Visuals.Tip(e.Value, "Required by " + required.Name + "."); }
            }
        }

        // A switch's tooltip only says why it is blocked; the warning text is on the warning sign.
        static string Tip(ModInfo mod, string blockReason)
        {
            if (blockReason == null) { return null; }
            return (mod.Inverted ? "Cannot be switched off: " : "Not possible because ") + blockReason;
        }

        // What Apply would change, or null when the game already matches the selection.
        string PendingText(ModSettings current)
        {
            if (portPending) { return "Port to city waits for Apply."; }
            return ModsPendingText(current);
        }

        string ModsPendingText(ModSettings current) => GameStatusText.ModsPending(current, saved, game, modAssemblySource);

        void ShowGame(GameFolder updated)
        {
            game = updated;
            bool current = GameStatusText.ModAssemblyCurrent(game, modAssemblySource);
            AppLog.Log(Level.Info, "game " + game.Dir + ": " + game.State + ", mod file " + (game.ModAssemblyPresent ? (current ? "up to date" : "different") : "not installed")
                + ", original " + (game.OriginalSource ?? "not found")
                + ", mono.dll " + (game.MonoIsOriginal ? "original" : game.MonoIsRuntime ? "rebuilt runtime" : game.MonoHash == null ? "missing" : "unknown " + game.MonoHash));
            folderValue.Text = AppPaths.Short(game.Dir);
            // Every state but Unsupported identifies game 1.0 (hash of the original, of this patch,
            // or an original found for a changed file).
            versionValue.Text = "Jalopy 1.0 (identified by its Assembly-UnityScript.dll), supported";
            storeValue.Text = game.BuildInfo ?? "unknown store";
            gameFileValue.Text = GameStatusText.GameFile(game);
            modFileValue.Text = GameStatusText.ModFile(game, modAssemblySource);
            // Not installed black, up to date green, a different version orange.
            SetBrush(modFileValue, !game.ModAssemblyPresent ? null : current ? Visuals.Green : Visuals.Orange);
            backupValue.Text = GameStatusText.Backup(paths, game);
            settingsValue.Text = AppPaths.Short(paths.Root);
            savesValue.Text = AppPaths.Short(paths.SaveDir) + (Directory.Exists(paths.SaveDir) ? "" : " (not found)");
            UpdateControls();
        }

        async Task<bool> Reinspect()
        {
            try { ShowGame(GameFolder.Inspect(game.Dir, paths)); return true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                AppLog.Log(Level.Error, "game folder could not be read: " + e.Message);
                await Msg("Game folder", "The game folder could not be read:\n" + e.Message, icon: MsgIcon.Error);
                return false;
            }
        }

        async Task<bool> GameNotRunning()
        {
            if (!gameRunning()) { return true; }
            AppLog.Log(Level.Info, "refused: Jalopy is running");
            await Msg("Jalopy is running", "Quit the game first.");
            return false;
        }

        async Task<bool> Apply()
        {
            if (!await GameNotRunning() || !await Reinspect()) { return false; }
            var current = Current();
            // Checked again here in case the switches were changed by other means.
            var violations = Catalog.Violations(current);
            if (violations.Count > 0)
            {
                AppLog.Log(Level.Warn, "Apply refused, mods cannot be combined: " + string.Join("; ", violations));
                await Msg("Apply", "These mods cannot be combined:\n- " + string.Join("\n- ", violations), icon: MsgIcon.Error);
                return false;
            }
            string radio = RadioProblem(current);
            if (radio != null)
            {
                AppLog.Log(Level.Warn, "Apply refused: " + radio);
                await Msg("Apply", radio, icon: MsgIcon.Error);
                return false;
            }
            if (!File.Exists(modAssemblySource))
            {
                AppLog.Log(Level.Error, "Apply refused: " + modAssemblySource + " is missing");
                await Msg("Apply", PatchInfo.GameFilesFolder + "\\" + AppInfo.ModAssemblySourceFile + " is missing in the app's folder. Unpack the whole package again.", icon: MsgIcon.Error);
                return false;
            }
            if (portPending)
            {
                string done = await RunOneTimeActions();
                if (done == null) { return false; }
                // Only the port was pending: the game files stay as they are.
                if (ModsPendingText(current) == null)
                {
                    SetStatus(done, Visuals.DarkGreen);
                    return true;
                }
            }
            AppLog.Log(Level.Info, "Apply: " + Selection(current));
            string status = !current.AnyMod ? "No mod selected: the original game files are back."
                : HardModeMarker.StartsReset(saved, current) ? "Applied. Hard mode resets the game when it is started next."
                : "Applied. The changes take effect at the next game start.";
            return await Run("Apply", () => Installer.Apply(game, current, Catalog, paths, modAssemblySource, runtimeSource), () => saved = current, status);
        }

        // All mods off at once: writes mods.ini, leaves the game files as they
        // are; with all keys off the patched game behaves like the original.
        async Task ResetMods()
        {
            if (!await GameNotRunning()) { return; }
            if (await Msg("Reset", "Switch all mods off now?",
                MsgButtons.OkCancel, MsgIcon.Question) != MsgResult.Ok) { return; }
            updating = true;
            foreach (var e in boxes) { e.Value.Checked = ((ModInfo)e.Value.Tag).Inverted; }
            foreach (var e in choiceBoxes) { e.Value.SelectedIndex = 0; }
            updating = false;
            var current = Current();
            // Time trial or Hard mode switched on again asks again: Hard mode resets the save.
            RememberLockLevels(current);
            AppLog.Log(Level.Info, "Reset: all mods off");
            await Run("Reset", () => HardModeMarker.SaveSettings(current, Catalog, paths), () => saved = current, "All mods are off.");
        }

        async Task RestoreOriginal()
        {
            if (!await GameNotRunning() || !await Reinspect()) { return; }
            if (await Msg("Restore original", "Remove the mods from the game?\nYour mod selection is kept for the next Apply.",
                MsgButtons.OkCancel, MsgIcon.Question) != MsgResult.Ok) { return; }
            AppLog.Log(Level.Info, "Restore original");
            await Run("Restore original", () => Installer.Restore(game, paths), null, "The original game files are back.");
        }

        // Runs a change of the game files or settings in the background with the window's
        // content disabled (the dialog layer above it stays usable for an error).
        async Task<bool> Run(string title, Action action, Action onSuccess, string done)
        {
            Mouse.OverrideCursor = Cursors.Wait;
            windowBody.IsEnabled = false;
            changing = true;
            try
            {
                try { await Task.Run(action); } finally { changing = false; }
                onSuccess?.Invoke();
                AppLog.Log(Level.Info, "done: " + done);
                AppLog.Debug = saved.DebugMessages;
                return true;
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                AppLog.Log(Level.Error, "failed: " + e);
                Mouse.OverrideCursor = null;
                await Msg(title, e.Message, icon: MsgIcon.Error);
                done = null;
                return false;
            }
            finally
            {
                windowBody.IsEnabled = true;
                Mouse.OverrideCursor = null;
                await Reinspect();
                if (done != null && pendingLabel.Text.Length == 0) { SetStatus(done, Visuals.DarkGreen); }
            }
        }

        async Task StartGame()
        {
            if (gameRunning())
            {
                await Msg("Start game", "Jalopy is already running.");
                return;
            }
            if (applyButton.IsEnabled)
            {
                var answer = await Msg("Start game", "Apply the changes before starting the game?", MsgButtons.YesNoCancel, MsgIcon.Question);
                if (answer == MsgResult.Cancel) { return; }
                if (answer == MsgResult.Yes && !await Apply()) { return; }
            }
            try
            {
                Process.Start(new ProcessStartInfo(game.ExePath) { WorkingDirectory = game.Dir, UseShellExecute = true });
                AppLog.Log(Level.Info, "game started: " + game.ExePath);
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is FileNotFoundException)
            {
                AppLog.Log(Level.Error, "game could not be started: " + e.Message);
                await Msg("Start game", "Jalopy could not be started:\n" + e.Message, icon: MsgIcon.Error);
            }
        }

        async Task DeleteLogs()
        {
            int count = paths.LogFiles().Length;
            if (count == 0)
            {
                await Msg("Delete the log files", "There are no log files.");
                return;
            }
            if (await Msg("Delete the log files", "Delete " + count + " log file(s) in\n" + paths.LogDir + "?", MsgButtons.OkCancel, MsgIcon.Question) != MsgResult.Ok) { return; }
            int deleted = paths.DeleteLogFiles();
            AppLog.Log(Level.Info, "deleted " + deleted + " of " + count + " log files");
            if (deleted < count)
            {
                await Msg("Delete the log files", (count - deleted) + " log file(s) could not be deleted; a running game keeps its file open.");
            }
        }

        // Asks GitHub for the latest release in the background (UpdateCheck: 10 s at most, silent on
        // any failure); a newer one shows its link at App Version and a dot at the entry App.
        internal async void StartUpdateCheck()
        {
            var release = await Task.Run(() => UpdateCheck.NewerRelease(UpdateCheck.CurrentVersion(typeof(AppInfo).Assembly)));
            if (release != null) { ShowUpdate(release); }
        }

        internal void ShowUpdate(ReleaseInfo release)
        {
            var link = new Hyperlink(new Run(release.Version + " available")) { NavigateUri = new Uri(release.Url) };
            link.RequestNavigate += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
                catch (System.ComponentModel.Win32Exception) { }
                e.Handled = true;
            };
            updateLink.Inlines.Clear();
            updateLink.Inlines.Add(link);
            updateLink.Visibility = Visibility.Visible;
            updateDot.Visibility = Visibility.Visible;
            Visuals.Tip(updateDot, "A new release is available: " + release.Version);
        }

        // For the Windows tests: whether the update marker is shown.
        internal bool UpdateShown => updateLink.Visibility == Visibility.Visible;

        async Task OpenFolder(string dir)
        {
            if (!Directory.Exists(dir))
            {
                await Msg("Open folder", "The folder does not exist (yet):\n" + dir);
                return;
            }
            try { Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception e)
            {
                await Msg("Open folder", "The folder could not be opened:\n" + e.Message, icon: MsgIcon.Error);
            }
        }

        async Task ChangeFolder()
        {
            var chosen = await GameFolderDialog.Ask(paths, this, initial: false);
            if (chosen != null) { ShowGame(chosen); }
        }
    }
}
