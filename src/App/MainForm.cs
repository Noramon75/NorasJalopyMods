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
    // Main window: game folder and state, the mods in the tabs Quality of Life, Cheats, and
    // Economy, and the buttons Apply, Restore original, and Start game.
    internal sealed class MainForm : Form
    {
        const string WarningMark = " ⚠";
        static readonly ModCatalog Catalog = ModCatalog.Current;

        readonly AppPaths paths;
        readonly string modAssemblySource = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, PatchInfo.ModAssemblyFile);
        readonly Dictionary<string, ToggleSwitch> boxes = new Dictionary<string, ToggleSwitch>(StringComparer.OrdinalIgnoreCase);
        // "Select all" switches of categories with several mods, with the keys they switch.
        readonly Dictionary<ToggleSwitch, List<string>> allBoxes = new Dictionary<ToggleSwitch, List<string>>();
        readonly ToolTip tips = new ToolTip { AutoPopDelay = 20000, InitialDelay = 300, ReshowDelay = 100 };
        readonly Label folderLabel = new Label { AutoSize = false, AutoEllipsis = true };
        readonly Label stateLabel = new Label { AutoSize = false };
        readonly Label pendingLabel = new Label { AutoSize = false, ForeColor = Color.DarkGoldenrod };
        readonly ToggleSwitch debugBox = new ToggleSwitch { Text = "Show mod messages in the game (for testing)" };
        readonly Button applyButton = new Button { Text = "Apply", Size = new Size(110, 30) };
        readonly Button restoreButton = new Button { Text = "Restore original", Size = new Size(130, 30) };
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
            ClientSize = new Size(660, 700);
            MinimumSize = new Size(560, 480);
            DoubleBuffered = true;

            BuildLayout();
            LoadSelection();
            ShowGame(game);
            // Create every tab's controls now, so switching tabs does not flicker.
            Load += (s, e) => CreateHandles(this);
        }

        void BuildLayout()
        {
            var header = new TableLayoutPanel { Dock = DockStyle.Top, Height = 86, ColumnCount = 2, Padding = new Padding(10, 8, 10, 0) };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            folderLabel.Dock = DockStyle.Fill;
            stateLabel.Dock = DockStyle.Fill;
            var change = new Button { Text = "Change...", AutoSize = true };
            change.Click += (s, e) => ChangeFolder();
            header.Controls.Add(folderLabel, 0, 0);
            header.Controls.Add(change, 1, 0);
            header.Controls.Add(stateLabel, 0, 1);
            header.SetColumnSpan(stateLabel, 2);
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

            var tabs = new TabControl { Dock = DockStyle.Fill };
            foreach (ModTab tab in Enum.GetValues(typeof(ModTab)))
            {
                var page = new TabPage(TabTitle(tab)) { Padding = new Padding(6), UseVisualStyleBackColor = true };
                var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
                var mods = Catalog.Mods.Where(m => m.Tab == tab).ToList();
                if (mods.Count == 0)
                {
                    flow.Controls.Add(new Label { Text = "No mods in this tab yet.", AutoSize = true, Margin = new Padding(6) });
                }
                foreach (var category in mods.Select(m => m.Category).Distinct())
                {
                    var group = new GroupBox { Text = category, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowOnly, MinimumSize = new Size(590, 0), Padding = new Padding(8, 4, 8, 4) };
                    var inner = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Dock = DockStyle.Fill };
                    var keys = mods.Where(m => m.Category == category).Select(m => m.Key).ToList();
                    if (keys.Count > 1)
                    {
                        var all = new ToggleSwitch { Text = "Select all", AutoCheck = false, ThreeState = true, Margin = new Padding(3, 3, 3, 6) };
                        all.Click += (s, e) => ToggleAll(keys);
                        tips.SetToolTip(all, "Switches all mods of " + category + " on or off.");
                        allBoxes[all] = keys;
                        inner.Controls.Add(all);
                    }
                    foreach (var mod in mods.Where(m => m.Category == category))
                    {
                        var box = new ToggleSwitch
                        {
                            Text = mod.Name + (mod.Warning ? WarningMark : "") + (mod.Deluxe ? " [deluxe]" : ""),
                            Tag = mod, Margin = new Padding(3, 3, 3, 0),
                        };
                        box.CheckedChanged += (s, e) => SelectionChanged();
                        var description = new Label
                        {
                            Text = mod.Description + (mod.Warning ? "\n⚠ " + mod.WarningText : ""),
                            AutoSize = true, MaximumSize = new Size(560 - ToggleSwitch.TextIndent(Font), 0), ForeColor = SystemColors.GrayText,
                            Margin = new Padding(3 + ToggleSwitch.TextIndent(Font), 0, 3, 6),
                        };
                        boxes[mod.Key] = box;
                        inner.Controls.Add(box);
                        inner.Controls.Add(description);
                    }
                    group.Controls.Add(inner);
                    flow.Controls.Add(group);
                }
                page.Controls.Add(flow);
                tabs.TabPages.Add(page);
            }

            var footer = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 104, ColumnCount = 4, Padding = new Padding(10, 6, 10, 10) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) { footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); }
            debugBox.CheckedChanged += (s, e) => SelectionChanged();
            tips.SetToolTip(debugBox, "Shows a short line on the screen (and in output_log.txt) whenever a mod acts.");
            pendingLabel.Dock = DockStyle.Fill;
            footer.Controls.Add(debugBox, 0, 0);
            footer.SetColumnSpan(debugBox, 4);
            footer.Controls.Add(pendingLabel, 0, 1);
            footer.Controls.Add(applyButton, 1, 1);
            footer.Controls.Add(restoreButton, 2, 1);
            footer.Controls.Add(startButton, 3, 1);
            tips.SetToolTip(applyButton, "Installs the selected mods. They take effect at the next game start.");
            tips.SetToolTip(restoreButton, "Puts the original game file back and removes the mods from the game. The selection is kept.");
            tips.SetToolTip(startButton, "Starts Jalopy.");
            applyButton.Click += (s, e) => Apply();
            restoreButton.Click += (s, e) => RestoreOriginal();
            startButton.Click += (s, e) => StartGame();

            Controls.Add(tabs);
            Controls.Add(header);
            Controls.Add(footer);
            AcceptButton = applyButton;
        }

        static string TabTitle(ModTab tab) => tab == ModTab.QualityOfLife ? "Quality of Life" : tab.ToString();

        static void CreateHandles(Control c)
        {
            var unused = c.Handle;
            foreach (Control child in c.Controls) { CreateHandles(child); }
        }

        void LoadSelection()
        {
            try { saved = ModSettings.Load(paths.ModSettingsFile, Catalog); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                saved = new ModSettings(Enumerable.Empty<string>(), false);
                MessageBox.Show(this, "The mod settings could not be read:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            updating = true;
            foreach (var e in boxes) { e.Value.Checked = saved.Selected.Contains(e.Key); }
            debugBox.Checked = saved.DebugMessages;
            updating = false;
        }

        ModSettings Current() => new ModSettings(boxes.Where(b => b.Value.Checked).Select(b => b.Key), debugBox.Checked);

        void SelectionChanged()
        {
            if (updating) { return; }
            UpdateControls();
        }

        // All on unless all selectable ones are on already, then all off. Mods are switched one by
        // one, so a mod blocked by one switched on before stays off.
        void ToggleAll(List<string> keys)
        {
            var current = Current().Selected;
            bool allOn = keys.All(k => boxes[k].Checked || Catalog.BlockReason(k, current) != null);
            updating = true;
            foreach (string k in keys)
            {
                if (allOn) { boxes[k].Checked = false; continue; }
                if (!boxes[k].Checked && Catalog.BlockReason(k, Current().Selected) == null) { boxes[k].Checked = true; }
            }
            updating = false;
            UpdateControls();
        }

        // Conflicting mods are disabled while a conflicting one is selected; the tooltip says why.
        void UpdateControls()
        {
            var current = Current();
            foreach (var e in boxes)
            {
                var mod = (ModInfo)e.Value.Tag;
                string reason = e.Value.Checked ? null : Catalog.BlockReason(e.Key, current.Selected);
                e.Value.Enabled = reason == null;
                string tip = mod.Description + (mod.Warning ? "\n⚠ " + mod.WarningText : "");
                if (reason != null) { tip = "Not possible because " + reason + "\n\n" + tip; }
                tips.SetToolTip(e.Value, tip);
            }
            foreach (var e in allBoxes)
            {
                int on = e.Value.Count(k => boxes[k].Checked);
                e.Key.CheckState = on == 0 ? CheckState.Unchecked : on == e.Value.Count ? CheckState.Checked : CheckState.Indeterminate;
            }
            string pending = PendingText(current);
            pendingLabel.Text = pending ?? "";
            pendingLabel.ForeColor = Color.DarkGoldenrod;
            applyButton.Enabled = pending != null;
            restoreButton.Enabled = game.State != DllState.Original || game.ModAssemblyPresent;
        }

        // What Apply would change, or null when the game already matches the selection.
        string PendingText(ModSettings current)
        {
            if (!current.SameAs(saved)) { return "Changes not applied yet."; }
            if (current.AnyMod && game.State != DllState.Patched) { return "The selected mods are not installed in the game."; }
            if (current.AnyMod && !ModAssemblyCurrent()) { return "The mod file in the game is from another app version."; }
            if (!current.AnyMod && game.State != DllState.Original) { return "The game is modified although no mod is selected."; }
            return null;
        }

        bool ModAssemblyCurrent()
        {
            try { return game.ModAssemblyPresent && Hashes.Sha256File(game.ModAssemblyPath) == Hashes.Sha256File(modAssemblySource); }
            catch (IOException) { return false; }
        }

        void ShowGame(GameFolder updated)
        {
            game = updated;
            folderLabel.Text = "Game folder: " + game.Dir;
            string version = "Jalopy 1.0" + (game.BuildInfo != null ? " (" + game.BuildInfo + ")" : "");
            stateLabel.Text = version + "\n" + StateText();
            UpdateControls();
        }

        string StateText()
        {
            switch (game.State)
            {
                case DllState.Original: return "State: original game files, no mods installed.";
                case DllState.Patched: return "State: mods installed." + (game.OriginalSource == null ? " No backup of the original found; Restore original is not possible." : "");
                case DllState.Modified: return "State: changed by an older mod version or another tool. Apply replaces it; Restore original brings back the original.";
                default: return "State: not supported.";
            }
        }

        bool Reinspect()
        {
            try { ShowGame(GameFolder.Inspect(game.Dir, paths)); return true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                MessageBox.Show(this, "The game folder could not be read:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        bool GameNotRunning()
        {
            if (!Installer.GameRunning()) { return true; }
            MessageBox.Show(this, "Jalopy is running. Quit the game first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        bool Apply()
        {
            if (!GameNotRunning() || !Reinspect()) { return false; }
            var current = Current();
            // Checked again here in case the check boxes were changed by other means.
            var violations = Catalog.Violations(current.Selected);
            if (violations.Count > 0)
            {
                MessageBox.Show(this, "These mods cannot be combined:\n\n" + string.Join("\n", violations), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            if (!File.Exists(modAssemblySource))
            {
                MessageBox.Show(this, PatchInfo.ModAssemblyFile + " is missing next to the app. Unpack the whole package again.", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return Run(() => Installer.Apply(game, current, Catalog, paths, modAssemblySource), () => saved = current,
                current.AnyMod ? "Applied. The changes take effect at the next game start." : "No mod selected: the original game files are back.");
        }

        void RestoreOriginal()
        {
            if (!GameNotRunning() || !Reinspect()) { return; }
            if (MessageBox.Show(this, "Put the original game file back and remove the mods from the game?\nYour mod selection is kept for the next Apply.",
                Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) { return; }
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
                return true;
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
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
            try { Process.Start(new ProcessStartInfo(game.ExePath) { WorkingDirectory = game.Dir, UseShellExecute = true }); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is FileNotFoundException)
            {
                MessageBox.Show(this, "Jalopy could not be started:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void ChangeFolder()
        {
            var chosen = Program.AskForGame(paths, this, initial: false);
            if (chosen != null) { ShowGame(chosen); }
        }
    }
}
