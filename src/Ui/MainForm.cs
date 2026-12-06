using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // Main window (fixed 800x800): the game folder and its state in the tab Game (with Restore
    // original and the save folder), the mods in their tabs (ModView: Stability & Fix, QoL, Economy while it
    // has mods, Cheat, Graphics, Sound), then About,
    // the debug switches and the buttons Apply, Reset, and Start game below, and a status line at the bottom.
    internal sealed class MainForm : Form
    {
        static readonly ModCatalog Catalog = ModCatalog.Current;

        readonly AppPaths paths;
        readonly string modAssemblySource = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Program.ModAssemblySourceFile);
        // The rebuilt Mono runtime that Apply installs (docs/mono-runtime.md).
        readonly string runtimeSource = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, PatchInfo.RuntimePackageFolder, PatchInfo.MonoDllName);
        readonly ModTabs modTabs;
        Dictionary<string, ToggleSwitch> boxes => modTabs.Boxes;
        Dictionary<ToggleSwitch, List<string>> allBoxes => modTabs.AllBoxes;
        Dictionary<string, ModTabs.Choice> choiceBoxes => modTabs.Choices;
        readonly ToolTip tips = new ToolTip { AutoPopDelay = 20000, InitialDelay = 300, ReshowDelay = 100 };
        // Values on the Game tab.
        readonly Label folderValue = NewValue();
        readonly Label versionValue = NewValue();
        readonly Label steamValue = NewValue();
        readonly Label gameFileValue = NewValue();
        readonly Label modFileValue = NewValue();
        readonly Label backupValue = NewValue();
        readonly Label settingsValue = NewValue();
        readonly Label savesValue = NewValue();
        // Active mods per tab under Settings; the last line is the total.
        readonly FlowLayoutPanel modsValue = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(15, 0, 3, 8) };
        // The status line (StatusStrip at the bottom): what Apply would change, or the result of the last action.
        readonly ToolStripStatusLabel pendingLabel = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DarkGoldenrod };
        readonly ToggleSwitch debugBox = new ToggleSwitch { Text = "Debug messages & logs (for testing)" };
        readonly Button deleteLogsButton = IconButton(GlyphDelete, "Delete the log files");
        readonly ToggleSwitch moreDetailsBox = new ToggleSwitch { Text = "More details" };
        readonly Button applyButton = new Button { Text = "Apply", Size = new Size(110, 30) };
        readonly Button resetButton = new Button { Text = "Reset", Size = new Size(110, 30) };
        readonly Button restoreButton = IconButton(GlyphRestore, "Restore original");
        readonly Button startButton = new Button { Text = "Start game", Size = new Size(110, 30) };
        GameFolder game;
        ModSettings saved;
        bool updating;

        public MainForm(AppPaths paths, GameFolder game)
        {
            this.paths = paths;
            this.game = game;
            Text = Program.Title;
            Font = SystemFonts.MessageBoxFont;
            Icon = Program.AppIcon;
            AutoScaleMode = AutoScaleMode.Font;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(800, 800);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;

            modTabs = new ModTabs(this, Catalog, tips, SelectionChanged, ToggleAll, SetAll);
            BuildLayout();
            LoadSelection();
            ShowGame(game);
            // Create every tab's controls now, so switching tabs does not flicker.
            Load += (s, e) => CreateHandles(this);
        }

        void BuildLayout()
        {
            // Tab order: Game, the mod tabs in ModView's order, About. A tab without mods (Economy)
            // is not shown.
            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildGameTab());
            tabs.TabPages.Add(BuildModTab());
            foreach (var page in modTabs.Build(tab => tab == ModTab.Cheats ? BuildOneTimeGroup() : null)) { tabs.TabPages.Add(page); }
            SetUpMusicSource();

            tabs.TabPages.Add(BuildAboutTab());

            // Footer: the debug switches on the left, Apply and Reset beside them
            // with Start game below Reset; the status line is a StatusStrip below.
            var footer = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Padding = new Padding(10, 6, 10, 8) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 2; i++) { footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); }
            debugBox.CheckedChanged += (s, e) => { moreDetailsBox.Enabled = debugBox.Checked; SelectionChanged(); };
            moreDetailsBox.CheckedChanged += (s, e) => SelectionChanged();
            tips.SetToolTip(moreDetailsBox, "Also logs what repeats while playing, such as the wear and drain of No Wear and No Drain, to the log file and the screen.");
            tips.SetToolTip(debugBox, "Logs more: the mods' debug lines go to the log file and on the screen, and the log file also gets " +
                "everything the game logs itself. Without it the log file of each game start (folder logs of the settings folder) has only what the mods did and what went wrong.");
            tips.SetToolTip(deleteLogsButton, "Delete the log files");
            deleteLogsButton.Click += (s, e) => DeleteLogs();
            var debugRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            debugBox.Margin = new Padding(3, 4, 0, 0);
            debugRow.Controls.Add(debugBox);
            debugRow.Controls.Add(deleteLogsButton);
            footer.Controls.Add(debugRow, 0, 0);
            footer.Controls.Add(applyButton, 1, 0);
            footer.Controls.Add(resetButton, 2, 0);
            // Directly below the debug switch.
            moreDetailsBox.AutoSize = true;
            moreDetailsBox.Margin = new Padding(3, 6, 0, 2);
            footer.Controls.Add(moreDetailsBox, 0, 1);
            footer.Controls.Add(startButton, 2, 1);
            var status = new StatusStrip { SizingGrip = false, Font = Font };
            status.Items.Add(pendingLabel);
            tips.SetToolTip(applyButton, "Installs the selected mods. They take effect at the next game start.");
            tips.SetToolTip(resetButton, "Switches all mods off now. The game stays prepared for the mods, so switching them on again needs only Apply.");
            tips.SetToolTip(restoreButton, "Restore original: puts the original game files back (Assembly-UnityScript.dll and mono.dll) and removes the mods from the game. The selection is kept.");
            tips.SetToolTip(startButton, "Starts Jalopy.");
            applyButton.Click += (s, e) => Apply();
            resetButton.Click += (s, e) => ResetMods();
            restoreButton.Click += (s, e) => RestoreOriginal();
            startButton.Click += (s, e) => StartGame();

            // Docked from the last added: the status strip at the very bottom, the footer above it.
            Controls.Add(tabs);
            Controls.Add(footer);
            Controls.Add(status);
            AcceptButton = applyButton;
        }

        // The one-time actions on the save (Reset story, Port to city): buttons instead of switches,
        // each with a warning sign, a "?", and a question before it marks the action. Not mods: no
        // mods.ini key, not counted under Mods active. A click only marks the action; Apply does it
        // (the change cannot be undone after that), and a second click drops the mark.
        GroupBox BuildOneTimeGroup()
        {
            var group = new GroupBox { Text = "One time actions", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowOnly, Padding = new Padding(8, 4, 8, 4) };
            var inner = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Dock = DockStyle.Fill };

            var reset = IconButton(GlyphRewind, "Reset story");
            reset.Click += (s, e) => ResetStory();
            AddOneTimeAction(inner, reset, storyName, null,
                "The button marks the reset; Apply does it. Then the uncle is back when the game is loaded next, and his story can be played again from home: the save is also put at home in Berlin, as the pause menu's \"save and return home\" does. The diary keeps its stamps. With Port to city the reset comes first, and the story starts again in the chosen town.\n\nThe whole save is backed up in the settings folder (save-backups) before it changes.",
                "Lets you play the uncle's story again from home: he is back and the game starts in Berlin. The diary keeps its stamps.");

            foreach (var town in CityPort.Towns) { portTown.Items.Add(town); }
            portTown.SelectedIndex = 0;
            var port = IconButton(GlyphLocation, "Port to city");
            port.Click += (s, e) => PortToCity();
            AddOneTimeAction(inner, port, portName, portTown,
                "The button marks the port to the town in the list; Apply does it. When the game is loaded next, you wake up in that town's motel with the car in front, as after a night there, and the trip goes on away from home. Car, money, inventory, and diary stay; the uncle is there unless his story is over. Needs a save past the uncle's tutorial at home.\n\nThe letters of the towns skipped are not shown on this trip. The uncle's farewell comes in the night in Istanbul after a drive from Malko Tarnovo.\n\nAchievements: the story letters, the shop achievements of a country, and Purist can be earned without the whole trip.\n\nThe whole save is backed up in the settings folder (save-backups) before it changes.",
                "Moves the save once to the town chosen: the game starts in its motel, with the car in front.");

            group.Controls.Add(inner);
            return group;
        }

        // A row of button, name, optional list, warning sign, and "?", with the description below.
        void AddOneTimeAction(FlowLayoutPanel inner, Button button, Label name, Control list, string help, string description)
        {
            var row = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false, Margin = new Padding(0, 3, 3, 0) };
            button.Margin = new Padding(0, 0, 6, 0);
            tips.SetToolTip(button, button.AccessibleName);
            var warning = new Label { Text = ModTabs.WarningSign, AutoSize = true, Margin = new Padding(0, 7, 3, 0), ForeColor = Color.DarkGoldenrod, Cursor = Cursors.Help };
            tips.SetToolTip(warning, "Changes your save game. The whole save is backed up in the settings folder (save-backups) first.");
            row.Controls.Add(button);
            // The action's name in the mods' name font, a little higher for its taller line.
            name.Font = modTabs.NameFont;
            name.Margin = new Padding(0, 5, 3, 0);
            row.Controls.Add(name);
            if (list != null) { row.Controls.Add(list); }
            row.Controls.Add(warning);
            var helpButton = modTabs.HelpButton(button.AccessibleName, help);
            helpButton.Margin = new Padding(0, 3, 3, 0);
            row.Controls.Add(helpButton);
            inner.Controls.Add(row);
            inner.Controls.Add(new Label
            {
                Text = description,
                AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3 + button.Width + 6, 0, 3, 6),
            });
        }

        readonly Label storyName = new Label { Text = "Reset story", AutoSize = true, Margin = new Padding(0, 7, 3, 0) };
        readonly Label portName = new Label { Text = "Port to city", AutoSize = true, Margin = new Padding(0, 7, 3, 0) };
        // The town (index = routeLevel); locked while the port is marked, so Apply ports to the
        // town the question named.
        readonly ComboBox portTown = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Margin = new Padding(0, 3, 6, 0), AccessibleName = "Town" };
        bool storyResetPending;
        bool portPending;

        void ResetStory()
        {
            if (storyResetPending)
            {
                SetStoryResetPending(false);
                return;
            }
            // Short on purpose; the details are in the "?".
            if (MessageBox.Show(this, "Reset the uncle's story on Apply? Are you sure?\nThe save is moved home to Berlin; this cannot be undone after Apply.",
                "Reset story", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            SetStoryResetPending(true);
        }

        void SetStoryResetPending(bool pending)
        {
            storyResetPending = pending;
            storyName.Text = pending ? "Reset story (on Apply)" : "Reset story";
            storyName.Font = new Font(Font, pending ? FontStyle.Bold : FontStyle.Regular);
            UpdateControls();
        }

        void PortToCity()
        {
            if (portPending)
            {
                SetPortPending(false);
                return;
            }
            if (MessageBox.Show(this, "Port the save to " + portTown.Text + " on Apply? Are you sure?\nThis cannot be undone after Apply.",
                "Port to city", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            SetPortPending(true);
        }

        void SetPortPending(bool pending)
        {
            portPending = pending;
            portTown.Enabled = !pending;
            portName.Text = pending ? "Port to city (on Apply)" : "Port to city";
            portName.Font = new Font(Font, pending ? FontStyle.Bold : FontStyle.Regular);
            UpdateControls();
        }

        // Part of Apply: Reset story first, then Port to city (OneTimeActions). Returns the status
        // text, or null when the save could not be changed (Apply then stops).
        string RunOneTimeActions()
        {
            string town = portTown.Text;
            try
            {
                var outcome = OneTimeActions.Run(AppPaths.SaveGameDir, paths.SaveBackupDir, DateTime.Now, storyResetPending, portPending ? portTown.SelectedIndex : (int?)null);
                AppLog.Log(Level.Info, "one-time actions: reset story " + (outcome.Reset?.ToString() ?? "-") + ", port to city " + (outcome.Port?.ToString() ?? "-") + (portPending ? " (" + town + ")" : ""));
                if (outcome.Reset == StoryReset.Result.NotFinished)
                {
                    MessageBox.Show(this, "The story is not finished in this save; it was not reset.", "Reset story", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (outcome.Reset == StoryReset.Result.ResetNotHome)
                {
                    MessageBox.Show(this, "The story is reset, but the save could not be moved home.", "Reset story", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                if (outcome.Port == CityPort.Result.TutorialNotDone)
                {
                    MessageBox.Show(this, "The save is not past the uncle's tutorial at home; it was not ported.", "Port to city", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (outcome.Port == CityPort.Result.UnknownRouteLevel)
                {
                    MessageBox.Show(this, "The save's route entry is missing or has an unknown form; it was not ported.", "Port to city", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                MessageBox.Show(this, "The save could not be changed:\n" + e.Message, "One time actions", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        // Small icon buttons on the tab Game keep its rows the height of one text line;
        // the glyphs are from Segoe MDL2 Assets (Windows 10 and 11), the tooltip names the action.
        const string GlyphSelect = "\uE838";    // FolderOpen (choose another game folder)
        const string GlyphRestore = "\uE7A7";   // Undo
        const string GlyphOpen = "\uE8B7";      // Folder
        const string GlyphDelete = "\uE74D";    // Delete
        const string GlyphRewind = "\uEB9E";    // Rewind
        const string GlyphLocation = "\uE81D";  // Location
        const string GlyphEditSave = "\uE70F";  // Edit (the save editor)
        internal const string GlyphPlaylist = "\uE90B";  // MusicInfo (Own radio music: choose a playlist)
        internal const string GlyphFolder = GlyphOpen;
        internal const string GlyphSearch = "\uE721";    // Search (Own radio music: read the source again)

        // Flat and transparent like the "?" buttons, black glyph; high enough that
        // the glyph is not cut off at the bottom.
        internal static Button IconButton(string glyph, string name)
        {
            var button = new Button
            {
                Text = glyph, AccessibleName = name, Font = new Font("Segoe MDL2 Assets", 10f), Size = new Size(30, 28),
                FlatStyle = FlatStyle.Flat, Margin = new Padding(6, 0, 0, 0), Padding = Padding.Empty,
                BackColor = Color.Transparent, ForeColor = Color.Black, UseVisualStyleBackColor = false, Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter,
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 0, 0, 0);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(80, 0, 0, 0);
            return button;
        }

        // A value below its bold title (more room for long paths).
        static Label NewValue() => new Label { AutoSize = true, Margin = new Padding(15, 0, 3, 8), MaximumSize = new Size(690, 0) };

        // The tab About: what the app is, how it works, and its license.
        TabPage BuildAboutTab()
        {
            var page = new TabPage("About") { Padding = new Padding(12), UseVisualStyleBackColor = true };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            const int width = 720;
            Label Para(string text, Font font = null, int top = 0) => new Label
            {
                Text = text, AutoSize = true, MaximumSize = new Size(width, 0), Margin = new Padding(3, top, 3, 6), Font = font ?? Font, UseMnemonic = false,
            };
            Label Head(string text) => Para(text, new Font(Font, FontStyle.Bold), 10);
            // A list item: the wrapped lines start below the text, not below the bullet.
            Control Bullet(string text)
            {
                var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(3, 0, 3, 4) };
                var mark = new Label { Text = "•", AutoSize = true, Margin = new Padding(0, 0, 2, 0) };
                row.Controls.Add(mark);
                row.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(width - 20, 0), Margin = Padding.Empty, UseMnemonic = false });
                return row;
            }
            // Shortened: no title line, no "How it works", no "Have fun".
            flow.Controls.Add(Para("A mod collection for Jalopy, game version 1.0 (Steam: Properties > Betas > original_jalopy): " +
                "quality-of-life tweaks, cheats, and a few graphics options, switched on and off in this app."));
            flow.Controls.Add(Head("Use at your own risk"));
            flow.Controls.Add(Para("The mods change the game's code. Back up your saves (folder button on the tab Game) before you use them."));
            flow.Controls.Add(Head("Good to know"));
            flow.Controls.Add(Bullet("Save before trying a mod with a warning sign (" + ModTabs.WarningSign + "); hover the sign to see why."));
            flow.Controls.Add(Bullet("Every game start writes a log file to the folder logs of the settings folder. \"Debug messages & logs\" logs more and also shows the lines on the screen, handy to see that a mod works; \"More details\" adds what repeats while playing."));
            flow.Controls.Add(Bullet("Saves stay loadable without the mods. What a cheat did in the game (money, repaired parts) stays in the save."));
            flow.Controls.Add(Bullet("Only game version 1.0 is supported; the app checks the game file before it changes anything and keeps a backup of the original."));
            flow.Controls.Add(Head("License"));
            flow.Controls.Add(Para("MIT License, see LICENSE.txt. An unofficial fan project, not connected to the makers of Jalopy. " +
                "The game file is patched with Mono.Cecil (MIT License, Jb Evain), see THIRD-PARTY-NOTICES.txt."));
            page.Controls.Add(flow);
            return page;
        }

        // The tab Game: the game, its files, and the save. The mod collection's own state is on the
        // tab Mod.
        TabPage BuildGameTab()
        {
            var select = IconButton(GlyphSelect, "Select another game folder");
            select.Click += (s, e) => ChangeFolder();
            tips.SetToolTip(select, "Choose another Jalopy folder.");
            var openSaves = IconButton(GlyphOpen, "Open the save folder");
            tips.SetToolTip(openSaves, "Opens the folder with your save games in Explorer.");
            openSaves.Click += (s, e) => OpenFolder(AppPaths.SaveGameDir);
            var editSave = IconButton(GlyphEditSave, "Open the save editor");
            tips.SetToolTip(editSave, "Shows the values of your save game and lets you change them.");
            editSave.Click += (s, e) => OpenSaveEditor();
            var saveActions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            saveActions.Controls.Add(editSave);
            saveActions.Controls.Add(openSaves);
            return InfoTab("Game", new (string, Control, string, Control)?[]
            {
                ("Game version", versionValue, "Identified by the SHA-256 of Assembly-UnityScript.dll; only game version 1.0 is supported.", null),
                ("Steam", steamValue, "Build and branch from Steam's app manifest, for information.", null),
                ("Game folder", folderValue, "The Jalopy folder the app works on (the one with Jalopy.exe).", select),
                ("Save folder", savesValue, "The game's own save folder; the save editor shows and changes its values.", saveActions),
                ("Game file", gameFileValue, "State of Jalopy_Data\\Managed\\Assembly-UnityScript.dll: original or patched for the mods.", null),
            });
        }

        // The save editor works on the game's save folder; editing needs a game folder identified
        // as game 1.0 (its save values are the ones the editor knows).
        void OpenSaveEditor()
        {
            using (var editor = new SaveEditorForm(AppPaths.SaveGameDir, paths.SaveBackupDir, game.Dir, game.State != DllState.Unsupported, Installer.GameRunning))
            {
                editor.ShowDialog(this);
            }
        }

        // The tab Mod: what the mod collection installs and keeps. Restore original sits at the
        // backup it uses.
        TabPage BuildModTab()
        {
            var openSettings = IconButton(GlyphOpen, "Open the settings folder");
            tips.SetToolTip(openSettings, "Opens the folder with mods.ini and the backups in Explorer.");
            openSettings.Click += (s, e) => OpenFolder(paths.Root);
            return InfoTab("Mod", new (string, Control, string, Control)?[]
            {
                ("Mod file", modFileValue, "NorasJalopyMods.Game.dll next to the game file, compared with the one that came with this app.", null),
                ("Backup", backupValue, "The app's copies of the original game files, used by Restore original.", restoreButton),
                ("Settings", settingsValue, "Folder with mods.ini (the mod selection the game reads at its start), app.ini, and the backups.", openSettings),
                ("Mods active", modsValue, "Mods set differently from the game, per tab, as selected in the app now (Apply installs them). A mod with several settings counts once.", null),
            });
        }

        // A tab of rows: each title in bold with its value below and an optional icon button on the
        // right; null marks a separator line.
        TabPage InfoTab(string text, (string Title, Control Value, string Tip, Control Action)?[] rows)
        {
            // AutoScroll: a scroll bar when the rows are taller than the page (larger Windows scaling,
            // more tabs under Mods active), as the mod tabs have.
            var page = new TabPage(text) { Padding = new Padding(12), UseVisualStyleBackColor = true, AutoScroll = true };
            var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            int r = 0;
            foreach (var entry in rows)
            {
                if (entry == null)
                {
                    var line = new Label { AutoSize = false, Height = 1, Dock = DockStyle.Fill, BackColor = SystemColors.ControlDark, Margin = new Padding(3, 4, 3, 10) };
                    table.Controls.Add(line, 0, r);
                    table.SetColumnSpan(line, 2);
                    r++;
                    continue;
                }
                var row = entry.Value;
                var title = new Label { Text = row.Title, AutoSize = true, Margin = new Padding(3, 2, 3, 2), Font = new Font(Font, FontStyle.Bold) };
                tips.SetToolTip(title, row.Tip);
                table.Controls.Add(title, 0, r);
                table.Controls.Add(row.Value, 0, r + 1);
                if (row.Action != null)
                {
                    row.Action.Anchor = AnchorStyles.Right;
                    table.Controls.Add(row.Action, 1, r);
                    table.SetRowSpan(row.Action, 2);
                }
                r += 2;
            }
            page.Controls.Add(table);
            return page;
        }

        static void CreateHandles(Control c)
        {
            var unused = c.Handle;
            foreach (Control child in c.Controls) { CreateHandles(child); }
        }

        void LoadSelection()
        {
            try
            {
                saved = ModSettings.Load(paths.ModSettingsFile, Catalog);
                AppLog.Debug = saved.DebugMessages;
                AppLog.Log(Level.Info, "mod settings loaded: " + Selection(saved));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                AppLog.Log(Level.Warn, "mod settings could not be read: " + e.Message);
                saved = new ModSettings(Enumerable.Empty<string>(), false);
                MessageBox.Show(this, "The mod settings could not be read:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            updating = true;
            foreach (var e in boxes) { e.Value.Checked = saved.Selected.Contains(e.Key) != ((ModInfo)e.Value.Tag).Inverted; }
            foreach (var e in choiceBoxes)
            {
                var mod = e.Value.Mod;
                e.Value.SelectedIndex = Math.Max(0, mod.Options.ToList().FindIndex(o => o.Value == saved.Choice(mod)));
            }
            debugBox.Checked = saved.DebugMessages;
            moreDetailsBox.Checked = saved.MoreDetails;
            moreDetailsBox.Enabled = saved.DebugMessages;
            updating = false;
        }

        // For the app log: the mods set differently from the game, and the debug switches.
        string Selection(ModSettings s)
        {
            var active = Catalog.Mods.Where(s.IsActive).Select(m => m.HasOptions ? m.Key + "=" + s.Choice(m) : m.Key).ToList();
            return active.Count + " mods" + (active.Count > 0 ? " (" + string.Join(", ", active) + ")" : "")
                + (s.DebugMessages ? ", debug messages" : "") + (s.MoreDetails ? ", more details" : "");
        }

        // Whether the mods.ini key of a switch is set (an inverted switch is off then).
        static bool KeySet(ToggleSwitch box) => box.Checked != ((ModInfo)box.Tag).Inverted;

        ModSettings Current() => new ModSettings(boxes.Where(b => KeySet(b.Value)).Select(b => b.Key), debugBox.Checked,
            choiceBoxes.Where(c => c.Value.SelectedIndex > 0).ToDictionary(c => c.Key, c => c.Value.Mod.Options[c.Value.SelectedIndex].Value),
            moreDetailsBox.Checked);

        // One line per tab with mods ("QoL: 3 / 25"), then the total in italics. The
        // "Select all" switches are not mods and do not count.
        void UpdateModCounts(ModSettings current)
        {
            var lines = new List<(string Text, bool Total)>();
            int active = 0, total = 0;
            foreach (var tab in ModView.Order)
            {
                var mods = Catalog.Mods.Where(m => m.Tab == tab).ToList();
                if (mods.Count == 0) { continue; }
                int on = mods.Count(current.IsActive);
                lines.Add((ModView.Title(tab) + ": " + on + " / " + mods.Count, false));
                active += on;
                total += mods.Count;
            }
            lines.Add(("Total: " + active + " / " + total, true));
            modsValue.SuspendLayout();
            while (modsValue.Controls.Count < lines.Count)
            {
                modsValue.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 0, 3, 2), UseMnemonic = false });
            }
            for (int i = 0; i < lines.Count; i++)
            {
                var label = (Label)modsValue.Controls[i];
                label.Text = lines[i].Text;
                if (lines[i].Total && !label.Font.Italic) { label.Font = new Font(Font, FontStyle.Italic); }
            }
            modsValue.ResumeLayout();
        }

        void SelectionChanged()
        {
            if (updating) { return; }
            ConfirmLocks();
            UpdateControls();
        }

        // A mod with ModInfo.Locks (Time trial) switched on, or Debug messages & logs switched off
        // under it, while some of the mods it locks are on:
        // Yes turns those off, No switches the mod off again. While it is on, UpdateControls keeps
        // the locked ones blocked (ModCatalog.BlockReason).
        void ConfirmLocks()
        {
            var current = Current();
            foreach (var mod in Catalog.Mods.Where(m => m.Locks.Count > 0).ToList())
            {
                if (!current.IsActive(mod)) { continue; }
                var on = Catalog.LockedOn(mod.Key, current.Selected, current.DebugMessages);
                if (on.Count == 0) { continue; }
                bool yes = MessageBox.Show(this, ModCatalog.LockQuestion(mod, on, 8), mod.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
                AppLog.Log(Level.Info, mod.Key + " switched on with " + string.Join(", ", on.Select(m => m.Key)) + ": " + (yes ? "those turned off" : "switched off again"));
                updating = true;
                if (yes) { foreach (var m in on) { SetOff(m); } } else { SetOff(mod); }
                updating = false;
                current = Current();
            }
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
        void ToggleAll(List<string> keys)
        {
            var current = Current();
            bool allOn = keys.All(k => IsFullyOn(k) || Catalog.BlockReason(k, current.Selected, current.DebugMessages) != null);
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
                bool free = (isChoice && choice.SelectedIndex > 0) || Catalog.BlockReason(k, Current().Selected, debugBox.Checked) == null;
                if (!free) { continue; }
                if (isChoice) { choice.SelectedIndex = ModView.OnIndex(choice.Mod); } else { boxes[k].Checked = true; }
            }
            updating = false;
            ConfirmLocks();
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
                if (index > 0 && choice.SelectedIndex == 0 && Catalog.BlockReason(k, Current().Selected, debugBox.Checked) != null) { continue; }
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
            foreach (var e in boxes)
            {
                var mod = (ModInfo)e.Value.Tag;
                string required = Catalog.RequiredBy(e.Key, current);
                if (required != null)
                {
                    e.Value.Blocked = true;
                    tips.SetToolTip(e.Value, "Cannot be switched off: " + required);
                    continue;
                }
                string reason = KeySet(e.Value) ? null : Catalog.BlockReason(e.Key, current.Selected, current.DebugMessages);
                e.Value.Blocked = reason != null;
                tips.SetToolTip(e.Value, Tip(mod, reason));
            }
            foreach (var e in choiceBoxes)
            {
                var mod = e.Value.Mod;
                string reason = e.Value.SelectedIndex > 0 ? null : mod.MusicSource && decoderMissing != null ? decoderMissing : Catalog.BlockReason(e.Key, current.Selected, current.DebugMessages);
                e.Value.Block(reason != null);
                tips.SetToolTip(e.Value.Control, Tip(mod, reason));
            }
            foreach (var e in allBoxes)
            {
                bool full = e.Value.All(IsFullyOn);
                bool none = !e.Value.Any(IsAnyOn);
                e.Key.CheckState = none ? CheckState.Unchecked : full ? CheckState.Checked : CheckState.Indeterminate;
            }
            foreach (var e in modTabs.AllSwitches)
            {
                e.Key.SelectedIndex = ModView.SelectAllPosition(e.Value.Select(k => choiceBoxes[k].Mod.Options[choiceBoxes[k].SelectedIndex].Position));
            }
            string pending = PendingText(current);
            pendingLabel.Text = pending ?? "";
            pendingLabel.ForeColor = Color.DarkGoldenrod;
            applyButton.Enabled = pending != null;
            restoreButton.Enabled = game.State != DllState.Original || game.ModAssemblyPresent;
            resetButton.Enabled = current.AnyMod || saved.AnyMod;
        }

        // Own radio music (ModInfo.MusicSource): null when Windows can decode MP3, else why the mod
        // cannot be switched on. Asked once at the start.
        readonly string decoderMissing = RadioMusic.DecoderMissing();
        bool readingSource;

        // The music source below Own radio music: the saved source and the tracks of the list written
        // for the game.
        void SetUpMusicSource()
        {
            var panel = modTabs.MusicSource;
            if (panel == null) { return; }
            string source = RadioMusic.LoadSource(paths);
            int tracks = RadioMusic.ListedTracks(paths);
            if (decoderMissing != null) { panel.Show(source, decoderMissing, true); }
            else if (source == null) { panel.Show(null, "No source chosen yet.", false); }
            else { panel.Show(source, tracks == 1 ? "1 track in the list." : tracks + " tracks in the list.", tracks == 0); }
            panel.Read += (s, chosen) => ReadMusicSource(chosen);
        }

        // Reads a playlist or folder in the background (a network drive can take a while), then
        // writes the track list for the game and saves the source in app.ini.
        void ReadMusicSource(string source)
        {
            var panel = modTabs.MusicSource;
            readingSource = true;
            panel.Busy(true);
            UpdateControls();
            AppLog.Log(Level.Info, "radio source: reading " + source);
            System.Threading.Tasks.Task.Factory.StartNew(() => RadioMusic.Read(paths, source)).ContinueWith(t =>
            {
                readingSource = false;
                panel.Busy(false);
                if (t.Exception != null)
                {
                    string message = t.Exception.GetBaseException().Message;
                    AppLog.Log(Level.Warn, "radio source could not be read: " + message);
                    panel.Show(panel.Source, "Could not be read: " + message, true);
                }
                else
                {
                    try { RadioMusic.SaveSource(paths, source); }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { AppLog.Log(Level.Warn, "app.ini could not be written: " + e.Message); }
                    string summary = RadioMusic.Summary(t.Result);
                    string formats = RadioMusic.FormatsLeftOut(t.Result);
                    AppLog.Log(Level.Info, "radio source: " + summary + (formats.Length > 0 ? " Formats left out: " + formats : ""));
                    panel.Show(source, summary, t.Result.Tracks.Count == 0);
                }
                UpdateControls();
            }, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
        }

        // Why Apply cannot install the selection because of Own radio music, or null.
        string RadioProblem(ModSettings current)
        {
            var mod = Catalog.Mods.FirstOrDefault(m => m.MusicSource);
            if (mod == null || !current.IsActive(mod)) { return null; }
            if (decoderMissing != null) { return mod.Name + ": " + decoderMissing; }
            if (readingSource) { return mod.Name + ": the source is still being read."; }
            if (RadioMusic.ListedTracks(paths) == 0) { return mod.Name + " has no tracks: choose a playlist or a folder with MP3, WAV, or OGG files."; }
            return null;
        }

        // A switch's tooltip only says why it is blocked; the warning text is
        // on the warning sign.
        static string Tip(ModInfo mod, string blockReason)
        {
            if (blockReason == null) { return null; }
            return (mod.Inverted ? "Cannot be switched off: " : "Not possible because ") + blockReason;
        }

        // What Apply would change, or null when the game already matches the selection.
        string PendingText(ModSettings current)
        {
            if (storyResetPending && portPending) { return "Reset story and Port to city wait for Apply."; }
            if (storyResetPending) { return "Reset story waits for Apply."; }
            if (portPending) { return "Port to city waits for Apply."; }
            return ModsPendingText(current);
        }

        string ModsPendingText(ModSettings current)
        {
            if (!current.SameAs(saved)) { return "Changes not applied yet."; }
            if (current.AnyMod && game.State != DllState.Patched) { return "The selected mods are not installed in the game."; }
            if (current.AnyMod && !ModAssemblyCurrent()) { return "The mod file in the game differs from this app's; Apply updates it."; }
            // Patched with all mods off is fine (Reset), as long as the mod file the hooks call is there.
            if (!current.AnyMod && game.State == DllState.Modified) { return "The game is modified although no mod is selected."; }
            if (!current.AnyMod && game.State == DllState.Patched && !ModAssemblyCurrent()) { return "The game is prepared for mods, but the mod file is missing or differs; Apply puts the original back."; }
            return null;
        }

        // "up to date" when byte for byte the same as this app's; otherwise "different version" with
        // the installed one in brackets (VersionText.OfFile: product version and, for a package build,
        // its build number; "2.x" when it cannot be read). The mod file of the debug console build
        // (NorasJalopyMods-dev.exe) is marked as such in both.
        string ModFileText()
        {
            if (!game.ModAssemblyPresent) { return "not installed"; }
            string installed = VersionText.Unknown;
            bool debug = false;
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(game.ModAssemblyPath);
                installed = VersionText.OfFile(info.ProductVersion, info.FileVersion, info.Comments);
                debug = VersionText.IsDebug(info.Comments);
            }
            catch (IOException) { }
            if (ModAssemblyCurrent()) { return debug ? "up to date, " + VersionText.DebugDescription : "up to date"; }
            return "different version (" + installed + ")";
        }

        bool ModAssemblyCurrent()
        {
            try { return game.ModAssemblyPresent && Hashes.Sha256File(game.ModAssemblyPath) == Hashes.Sha256File(modAssemblySource); }
            catch (IOException) { return false; }
        }

        void ShowGame(GameFolder updated)
        {
            game = updated;
            AppLog.Log(Level.Info, "game " + game.Dir + ": " + game.State + ", mod file " + (game.ModAssemblyPresent ? (ModAssemblyCurrent() ? "up to date" : "different") : "not installed")
                + ", original " + (game.OriginalSource ?? "not found")
                + ", mono.dll " + (game.MonoIsOriginal ? "original" : game.MonoIsRuntime ? "rebuilt runtime" : game.MonoHash == null ? "missing" : "unknown " + game.MonoHash));
            folderValue.Text = AppPaths.Short(game.Dir);
            // Every state but Unsupported identifies game 1.0 (hash of the original, of this patch,
            // or an original found for a changed file).
            versionValue.Text = "Jalopy 1.0 (identified by its Assembly-UnityScript.dll), supported";
            steamValue.Text = game.BuildInfo ?? "not in a Steam library";
            gameFileValue.Text = GameFileText();
            modFileValue.Text = ModFileText();
            // Not installed black, up to date green, a different version orange.
            modFileValue.ForeColor = !game.ModAssemblyPresent ? SystemColors.ControlText
                : ModAssemblyCurrent() ? Color.Green : Color.DarkOrange;
            backupValue.Text = BackupText();
            settingsValue.Text = AppPaths.Short(paths.Root);
            savesValue.Text = AppPaths.Short(AppPaths.SaveGameDir) + (Directory.Exists(AppPaths.SaveGameDir) ? "" : " (not found)");
            UpdateControls();
        }

        string GameFileText()
        {
            switch (game.State)
            {
                case DllState.Original: return "original, no mods installed";
                case DllState.Patched: return game.MonoIsRuntime ? "mods installed (patched by this app version, with the rebuilt Mono runtime)" : "mods installed (patched by this app version)";
                case DllState.Modified: return "changed by another version of this app or another tool; Apply replaces it, Restore original brings back the original";
                default: return "not supported";
            }
        }

        string BackupText()
        {
            string own = Path.Combine(paths.BackupDir(game.Dir), PatchInfo.GameDllName);
            if (game.OriginalSource == null) { return "no original found; Restore original is not possible"; }
            if (string.Equals(game.OriginalSource, own, StringComparison.OrdinalIgnoreCase)) { return AppPaths.Short(Path.GetDirectoryName(own)); }
            if (string.Equals(game.OriginalSource, game.DllPath, StringComparison.OrdinalIgnoreCase)) { return "none yet; the first Apply saves the original"; }
            return "original found at " + AppPaths.Short(game.OriginalSource) + "; the first Apply saves a copy";
        }

        bool Reinspect()
        {
            try { ShowGame(GameFolder.Inspect(game.Dir, paths)); return true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                AppLog.Log(Level.Error, "game folder could not be read: " + e.Message);
                MessageBox.Show(this, "The game folder could not be read:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        bool GameNotRunning()
        {
            if (!Installer.GameRunning()) { return true; }
            AppLog.Log(Level.Info, "refused: Jalopy is running");
            MessageBox.Show(this, "Jalopy is running. Quit the game first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        bool Apply()
        {
            if (!GameNotRunning() || !Reinspect()) { return false; }
            var current = Current();
            // Checked again here in case the check boxes were changed by other means.
            var violations = Catalog.Violations(current.Selected, current.DebugMessages);
            if (violations.Count > 0)
            {
                AppLog.Log(Level.Warn, "Apply refused, mods cannot be combined: " + string.Join("; ", violations));
                MessageBox.Show(this, "These mods cannot be combined:\n\n" + string.Join("\n", violations), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            string radio = RadioProblem(current);
            if (radio != null)
            {
                AppLog.Log(Level.Warn, "Apply refused: " + radio);
                MessageBox.Show(this, radio, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            if (!File.Exists(modAssemblySource))
            {
                AppLog.Log(Level.Error, "Apply refused: " + modAssemblySource + " is missing");
                MessageBox.Show(this, Program.ModAssemblySourceFile + " is missing next to the app. Unpack the whole package again.", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            if (storyResetPending || portPending)
            {
                string done = RunOneTimeActions();
                if (done == null) { return false; }
                // Only one-time actions were pending: the game files stay as they are.
                if (ModsPendingText(current) == null)
                {
                    pendingLabel.Text = done;
                    pendingLabel.ForeColor = Color.DarkGreen;
                    return true;
                }
            }
            AppLog.Log(Level.Info, "Apply: " + Selection(current));
            return Run(() => Installer.Apply(game, current, Catalog, paths, modAssemblySource, runtimeSource), () => saved = current,
                current.AnyMod ? "Applied. The changes take effect at the next game start." : "No mod selected: the original game files are back.");
        }

        // All mods off at once: writes mods.ini, leaves the game files as they
        // are; with all keys off the patched game behaves like the original.
        void ResetMods()
        {
            if (MessageBox.Show(this, "Switch all mods off now?\nThe game stays prepared for the mods; switch them on again and press Apply to use them.",
                Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) { return; }
            updating = true;
            foreach (var e in boxes) { e.Value.Checked = ((ModInfo)e.Value.Tag).Inverted; }
            foreach (var e in choiceBoxes) { e.Value.SelectedIndex = 0; }
            updating = false;
            var current = Current();
            AppLog.Log(Level.Info, "Reset: all mods off");
            Run(() => current.Save(paths.ModSettingsFile, Catalog), () => saved = current, "All mods are off.");
        }

        void RestoreOriginal()
        {
            if (!GameNotRunning() || !Reinspect()) { return; }
            if (MessageBox.Show(this, "Put the original game files back and remove the mods from the game?\nYour mod selection is kept for the next Apply.",
                Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) { return; }
            AppLog.Log(Level.Info, "Restore original");
            Run(() => Installer.Restore(game, paths), null, "The original game files are back.");
        }

        bool Run(Action action, Action onSuccess, string done)
        {
            UseWaitCursor = true;
            Enabled = false;
            try
            {
                action();
                onSuccess?.Invoke();
                AppLog.Log(Level.Info, "done: " + done);
                AppLog.Debug = saved.DebugMessages;
                return true;
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                AppLog.Log(Level.Error, "failed: " + e);
                MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                done = null;
                return false;
            }
            finally
            {
                Enabled = true;
                UseWaitCursor = false;
                Reinspect();
                if (done != null && pendingLabel.Text.Length == 0) { pendingLabel.Text = done; pendingLabel.ForeColor = Color.DarkGreen; }
            }
        }

        void StartGame()
        {
            if (Installer.GameRunning())
            {
                MessageBox.Show(this, "Jalopy is already running.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (applyButton.Enabled)
            {
                var answer = MessageBox.Show(this, "Apply the changes before starting the game?", Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (answer == DialogResult.Cancel) { return; }
                if (answer == DialogResult.Yes && !Apply()) { return; }
            }
            try
            {
                Process.Start(new ProcessStartInfo(game.ExePath) { WorkingDirectory = game.Dir, UseShellExecute = true });
                AppLog.Log(Level.Info, "game started: " + game.ExePath);
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is FileNotFoundException)
            {
                AppLog.Log(Level.Error, "game could not be started: " + e.Message);
                MessageBox.Show(this, "Jalopy could not be started:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void DeleteLogs()
        {
            int count = paths.LogFiles().Length;
            if (count == 0)
            {
                MessageBox.Show(this, "There are no log files.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, "Delete " + count + " log file(s) in\n" + paths.LogDir + "?", Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) { return; }
            int deleted = paths.DeleteLogFiles();
            AppLog.Log(Level.Info, "deleted " + deleted + " of " + count + " log files");
            if (deleted < count)
            {
                MessageBox.Show(this, (count - deleted) + " log file(s) could not be deleted; a running game keeps its file open.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        void OpenFolder(string dir)
        {
            if (!Directory.Exists(dir))
            {
                MessageBox.Show(this, "The folder does not exist (yet):\n" + dir, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception e)
            {
                MessageBox.Show(this, "The folder could not be opened:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void ChangeFolder()
        {
            var chosen = Program.AskForGame(paths, this, initial: false);
            if (chosen != null) { ShowGame(chosen); }
        }
    }
}
