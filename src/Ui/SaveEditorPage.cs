using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // The save editor: the game's save values on the tab "Original values", what the mods keep in
    // the save on "Mod values". Editable values (SaveSchema) get a control limited to their range;
    // the rest is shown as text. Changes stay in memory until Save changes, which writes through
    // SaveWriter (refused while Jalopy runs, a full backup first). Editing needs a game folder
    // identified as game 1.0, since the schema comes from that version's code. The names behind
    // saved IDs (parts, tyres, items, sticker, licence plate) come from the game's data files
    // (GameCatalogue); without them the IDs are shown as numbers. With them the car can be changed
    // too (parts, tyres, extras, sticker, fluids: CarEdit); such a change rebuilds the tab, since it
    // brings other values along. The page reads the save each time it is shown (Refresh), unless it
    // holds changes that are not saved. Reading (the save and the game's catalogue) runs in the
    // background while the page says "Analyzing save ..."; the tabs are built afterwards on the UI thread.
    internal sealed class SaveEditorPage : UserControl
    {
        // The catalogue of the last game folder, kept while the app runs: the data files do not
        // change, and reading them takes a moment.
        static string catalogueDir;
        static GameCatalogue catalogueCache;
        static string catalogueError;
        static readonly object catalogueLock = new object();

        const double LabelWidth = 340;
        const double ValueWidth = 420;
        const double NumberWidth = 130;

        // The page's title in the dialogs.
        static readonly string DialogTitle = AppInfo.Title + " - Save editor";

        readonly string saveDir;
        readonly string backupRoot;
        // The current game folder and whether it is identified as game 1.0; asked at every read, since
        // another folder can be chosen while the app runs.
        readonly Func<KeyValuePair<string, bool>> gameFolder;
        readonly Func<bool> gameRunning;
        bool supported;
        readonly TabControl tabs = new TabControl();
        readonly TabItem originalTab = new TabItem { Header = "Original values" };
        // The cockpit states as read from the folder, to mark the ones changed.
        Dictionary<string, bool> cockpitLoaded = new Dictionary<string, bool>();
        readonly TabItem modTab = new TabItem { Header = "Mod values" };
        readonly TextBlock notice = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, 6, 8, 6) };
        readonly TextBlock problems = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, 0, 8, 6), Foreground = Visuals.Red };
        readonly TextBlock status = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, 0, 8, 0) };
        readonly Button saveButton = new Button { Content = "Save changes", MinWidth = 120, Padding = new Thickness(12, 2, 12, 2) };
        readonly Button discardButton = new Button { Content = "Discard", MinWidth = 100, Padding = new Thickness(12, 2, 12, 2) };
        readonly Button backupButton = new Button { Content = "Back up now", MinWidth = 110, Padding = new Thickness(12, 2, 12, 2) };
        readonly Button restoreButton = new Button { Content = "Restore...", MinWidth = 100, Padding = new Thickness(12, 2, 12, 2) };
        readonly HashSet<string> edited = new HashSet<string>(StringComparer.Ordinal);
        SaveGame save;
        bool building;
        // The newest read; an older one that finishes later is dropped.
        int readId;
        readonly TextBlock analyzing = new TextBlock
        {
            Text = "Analyzing save \u2026", FontSize = Visuals.BaseFontSize * 1.3, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed,
        };
        readonly Grid bottomBar = new Grid { Margin = new Thickness(12, 8, 12, 8) };

        // The read that is running or ran last (completed when the tabs are built); the tests wait for it.
        internal Task Loading { get; private set; } = Task.CompletedTask;

        public const string Warning = SaveValueText.EditorWarning;

        public SaveEditorPage(string saveDir, string backupRoot, Func<KeyValuePair<string, bool>> gameFolder, Func<bool> gameRunning)
        {
            this.saveDir = saveDir;
            this.backupRoot = backupRoot;
            this.gameFolder = gameFolder;
            this.gameRunning = gameRunning;

            tabs.Items.Add(originalTab);
            tabs.Items.Add(modTab);
            saveButton.Click += async (s, e) => await SaveChanges();
            discardButton.Click += (s, e) => Reload("Changes discarded.");
            backupButton.Click += (s, e) => BackUpNow();
            restoreButton.Click += async (s, e) => await RestoreBackup();
            Visuals.Tip(saveButton, "Writes the changes to the save, after a full backup of the save folder.");
            Visuals.Tip(discardButton, "Reads the save again and drops the changes.");
            Visuals.Tip(backupButton, "Copies the whole save folder into the backups (save-backups in the settings folder).");
            Visuals.Tip(restoreButton, "Puts the save folder back to one of the backups.");

            var left = Visuals.Row(8, saveButton, discardButton);
            var right = Visuals.Row(8, backupButton, restoreButton);
            var bottom = bottomBar;
            Visuals.Columns(bottom, "Auto,*,Auto");
            bottom.Children.Add(left);
            Grid.SetColumn(status, 1);
            bottom.Children.Add(status);
            Grid.SetColumn(right, 2);
            bottom.Children.Add(right);
            var warning = Visuals.Text(" " + Warning, Visuals.BaseFontSize, FontWeights.Bold, Visuals.Orange, new Thickness(8, 8, 8, 4));
            warning.Inlines.InsertBefore(warning.Inlines.FirstInline, Visuals.InText(Icons.Warning));
            var top = new StackPanel { Children = { warning, notice, problems } };

            var root = new DockPanel();
            DockPanel.SetDock(top, Dock.Top);
            DockPanel.SetDock(bottom, Dock.Bottom);
            root.Children.Add(top);
            root.Children.Add(bottom);
            var body = new Grid();
            body.Children.Add(tabs);
            body.Children.Add(analyzing);
            root.Children.Add(body);
            Content = root;
        }

        // True while there are changes that are not saved; they stay when the page is left.
        public bool HasUnsavedChanges => edited.Count > 0;

        // Called when the page is shown: reads the save with the current game folder, unless there
        // are unsaved changes, which stay until they are saved or discarded.
        public void Refresh()
        {
            if (edited.Count > 0) { return; }
            Reload(null);
        }

        static GameCatalogue Catalogue => catalogueCache;

        // Runs on a background thread; one read at a time fills the cache.
        static void LoadCatalogue(string gameDir)
        {
            lock (catalogueLock) { LoadCatalogueLocked(gameDir); }
        }

        static void LoadCatalogueLocked(string gameDir)
        {
            if (string.IsNullOrEmpty(gameDir)) { catalogueError = "there is no game folder"; catalogueCache = null; catalogueDir = null; return; }
            if (string.Equals(gameDir, catalogueDir, StringComparison.OrdinalIgnoreCase)) { return; }
            try
            {
                catalogueCache = GameCatalogue.Load(gameDir);
                catalogueError = null;
                AppLog.Log(Level.Info, "save editor: read the game's catalogue from " + AppPaths.Short(gameDir));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException || e is BadImageFormatException)
            {
                catalogueCache = null;
                catalogueError = e.Message;
                AppLog.Log(Level.Warn, "save editor: no catalogue: " + e.Message);
            }
            catalogueDir = gameDir;
        }

        // Reads the save again and rebuilds both tabs: the read runs in the background behind
        // "Analyzing save ...", the tabs are built on the UI thread when it is done. The changes
        // not saved are dropped at once (every caller has saved, discarded, or restored them).
        void Reload(string message)
        {
            edited.Clear();
            Loading = ReloadAsync(message);
        }

        async Task ReloadAsync(string message)
        {
            int id = ++readId;
            var folder = gameFolder();
            tabs.Visibility = Visibility.Hidden;
            analyzing.Visibility = Visibility.Visible;
            bottomBar.IsEnabled = false;
            SaveGame loaded;
            string readError = null;
            try
            {
                loaded = await Task.Run(() =>
                {
                    LoadCatalogue(folder.Key);
                    try { return SaveGame.Load(saveDir); }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        readError = "The save could not be read: " + e.Message;
                        return SaveGame.Empty(saveDir);
                    }
                });
            }
            catch (Exception e)
            {
                AppLog.Log(Level.Error, "save editor: reading failed: " + e);
                loaded = SaveGame.Empty(saveDir);
                readError = "The save could not be read: " + e.Message;
            }
            if (id != readId) { return; }
            save = loaded;
            supported = folder.Value;
            if (readError != null) { message = readError; }
            cockpitLoaded = SaveCockpit.Entries(save).ToDictionary(c => c.Name, c => c.On);
            analyzing.Visibility = Visibility.Collapsed;
            tabs.Visibility = Visibility.Visible;
            bottomBar.IsEnabled = true;
            Build();
            status.Text = message ?? "";
        }

        bool CanEdit => supported && save.Exists && !gameRunning();

        void Build()
        {
            building = true;
            bool running = gameRunning();
            var lines = new List<string>();
            if (!save.Exists) { lines.Add("There is no save yet. Start a game and sleep once; the game saves when you sleep."); }
            else if (!supported) { lines.Add("Read only: the game folder is not identified as game 1.0, whose save values the editor knows."); }
            else if (running) { lines.Add("Read only: Jalopy is running. Close the game to change the save; it would overwrite the changes when it saves."); }
            if (save.Unreadable.Count > 0) { lines.Add("Not readable and left alone: " + string.Join(", ", save.Unreadable)); }
            if (save.Exists && Catalogue == null) { lines.Add("IDs are shown as numbers: the names come from the game's data files, and " + catalogueError + "."); }
            notice.Text = string.Join("\n", lines);
            notice.Visibility = lines.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            IList<string> found = save.Exists ? SaveSchema.Check(save) : new List<string>();
            problems.Text = found.Count == 0 ? "" : "The game may stop loading this save:\n- " + string.Join("\n- ", found);
            problems.Visibility = found.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            var entries = save.Exists ? SaveSchema.EditorEntries(save) : SaveSchema.Entries(save);
            Fill(originalTab, entries.Where(e => !e.Key.IsMod).ToList(), "The save holds no values yet.");
            Fill(modTab, entries.Where(e => e.Key.IsMod).ToList(), "No mod keeps a value in this save. Money with cents, Camera views, and Cockpit settings are saved do once they are on and the game saves.");
            building = false;
            UpdateButtons();
        }

        void UpdateButtons()
        {
            bool edit = CanEdit;
            saveButton.IsEnabled = edit && edited.Count > 0;
            discardButton.IsEnabled = edited.Count > 0;
            backupButton.IsEnabled = save.Exists;
            restoreButton.IsEnabled = supported && !gameRunning() && SaveBackup.List(backupRoot).Count > 0;
        }

        void Fill(TabItem tab, IList<KeyValuePair<SaveField, Es2Record>> entries, string empty)
        {
            var flow = new StackPanel { Margin = new Thickness(6) };
            if (entries.Count == 0) { flow.Children.Add(Visuals.Text(empty, Visuals.BaseFontSize, margin: new Thickness(6, 8, 6, 6))); }
            string group = null;
            bool edit = CanEdit;
            // By group, and inside a group in the schema's order (values the save does not hold, such as
            // stamps not yet earned, among the others; unknown keys last).
            foreach (var entry in entries.OrderBy(e => SaveSchema.Groups.IndexOf(e.Key.Group)).ThenBy(e => FieldOrder(e.Key)))
            {
                if (entry.Key.Group != group)
                {
                    group = entry.Key.Group;
                    flow.Children.Add(Visuals.Text(group, Visuals.BaseFontSize, FontWeights.Bold, margin: new Thickness(3, flow.Children.Count == 0 ? 4 : 14, 3, 4)));
                }
                if (entry.Key.Key == SaveCockpit.Key && entry.Value != null && entry.Key.Matches(entry.Value))
                {
                    foreach (SaveCockpit.Entry state in SaveCockpit.Entries(save)) { flow.Children.Add(CockpitRow(state, edit)); }
                    continue;
                }
                flow.Children.Add(Row(entry.Key, entry.Value, edit));
            }
            // Space below the last row, so it does not end at the edge when scrolled down.
            flow.Children.Add(new Border { Height = 12 });
            tab.Content = new ScrollViewer { Content = flow, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        static int FieldOrder(SaveField field)
        {
            int i = SaveSchema.Fields.IndexOf(field);
            return i < 0 ? int.MaxValue : i;
        }

        // One value: the label on the left, the control or the text on the right.
        FrameworkElement Row(SaveField field, Es2Record record, bool edit)
        {
            var row = new Grid { Margin = new Thickness(3, 2, 3, 2) };
            Visuals.Columns(row, LabelWidth + ",Auto");
            bool trophy = field.Note.IndexOf("achievement", StringComparison.OrdinalIgnoreCase) >= 0;
            var label = new TextBlock
            {
                Text = field.Label, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Top,
                MaxWidth = trophy ? LabelWidth - 36 : LabelWidth - 12,
            };
            if (edited.Contains(field.Key)) { label.FontWeight = FontWeights.Bold; }
            bool byCatalogue = field.NeedsCatalogue && Catalogue != null;
            string note = byCatalogue ? field.CatalogueNote : field.Note;
            string tip = field.Key + (note.Length > 0 ? "\n" + note : "");
            Visuals.Tip(label, tip);
            var labelCell = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top };
            labelCell.Children.Add(label);
            if (trophy)
            {
                // The trophy as on the mod tabs, orange because the value may unlock an achievement.
                var sign = Visuals.Sign(Icons.Trophy, Visuals.Orange, field.Note);
                sign.Margin = new Thickness(4, 0, 0, 0);
                labelCell.Children.Add(sign);
            }
            row.Children.Add(labelCell);
            bool editable = edit && (field.Editable || byCatalogue) && (record == null ? field.OffWhenMissing : field.Matches(record));
            string blocked = editable ? SaveEdit.Blocked(save, field.Key) : null;
            if (blocked != null)
            {
                editable = false;
                tip += "\n" + blocked;
            }
            FrameworkElement value = !editable ? null : byCatalogue ? CarEditor(field, record, label) : Editor(field, record, label);
            IList<string[]> keyRows = value == null && field.Key == SaveSchema.KeyBindingsKey ? SaveSchema.KeyBindingRows(record) : null;
            if (keyRows != null)
            {
                value = KeyTable(keyRows);
                Visuals.Tip(value, tip);
            }
            else if (value == null)
            {
                // Lists wrap over several lines; the row grows with the text.
                bool normal = (field.Editable || byCatalogue) && blocked == null;
                var text = new TextBlock { Text = SaveValueText.Display(Catalogue, save, field, record), TextWrapping = TextWrapping.Wrap, MaxWidth = ValueWidth, VerticalAlignment = VerticalAlignment.Top };
                if (!normal) { text.Foreground = Visuals.GrayText; }
                Visuals.Tip(text, tip);
                value = text;
            }
            else { Visuals.Tip(value, tip); }
            value.VerticalAlignment = VerticalAlignment.Top;
            labelCell.Margin = new Thickness(12, LabelDrop(value), 0, 0);
            Grid.SetColumn(value, 1);
            row.Children.Add(value);
            return row;
        }

        // Labels sit at the top of their row (beside a list of several lines); beside a control that is
        // taller than a line of text the label drops by half the difference to meet its middle.
        static double LabelDrop(FrameworkElement value) => value is TextBlock ? 0 : value is NumberBox || value is ComboBox ? 6 : 3;

        // One cockpit state of Cockpit settings are saved: a switch with its label; the tooltip names the
        // entry in the mod's string and says what on and off mean.
        FrameworkElement CockpitRow(SaveCockpit.Entry state, bool edit)
        {
            var row = new Grid { Margin = new Thickness(3, 2, 3, 2) };
            Visuals.Columns(row, LabelWidth + ",Auto");
            var label = new TextBlock
            {
                Text = state.Label, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Top,
                MaxWidth = LabelWidth - 12,
                FontWeight = cockpitLoaded.TryGetValue(state.Name, out bool was) && was != state.On ? FontWeights.Bold : FontWeights.Normal,
            };
            string tip = SaveCockpit.Key + ": " + state.Name + "\n" + state.Note;
            Visuals.Tip(label, tip);
            var labelCell = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Children = { label } };
            row.Children.Add(labelCell);
            FrameworkElement value;
            if (edit)
            {
                var box = BoolSwitch(state.On);
                box.CheckedChanged += (s, e) =>
                {
                    Edit(SaveCockpit.Key, label, () => SaveCockpit.Set(save, state.Name, box.Checked));
                    label.FontWeight = cockpitLoaded.TryGetValue(state.Name, out bool before) && before != box.Checked ? FontWeights.Bold : FontWeights.Normal;
                };
                value = box;
            }
            else
            {
                value = new TextBlock { Text = state.On ? "on" : "off", Foreground = Visuals.GrayText };
            }
            Visuals.Tip(value, tip);
            value.VerticalAlignment = VerticalAlignment.Top;
            labelCell.Margin = new Thickness(12, LabelDrop(value), 0, 0);
            Grid.SetColumn(value, 1);
            row.Children.Add(value);
            return row;
        }

        // The key bindings as a small table: action, first key, second key.
        static FrameworkElement KeyTable(IList<string[]> rows)
        {
            var table = new Grid();
            Visuals.Columns(table, "150,115,115");
            string[] header = { "Action", "1st key", "2nd key" };
            for (int r = 0; r <= rows.Count; r++) { table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); }
            for (int c = 0; c < 3; c++)
            {
                var head = Visuals.Text(header[c], Visuals.BaseFontSize, FontWeights.Bold, Visuals.GrayText);
                Grid.SetColumn(head, c);
                table.Children.Add(head);
            }
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    var cell = Visuals.Text(rows[r][c], Visuals.BaseFontSize, brush: Visuals.GrayText);
                    Grid.SetColumn(cell, c);
                    Grid.SetRow(cell, r + 1);
                    table.Children.Add(cell);
                }
            }
            return table;
        }

        static NumberBox Number(decimal min, decimal max, decimal value, int decimals, decimal increment) =>
            new NumberBox(min, max, value, decimals, increment) { Width = NumberWidth, HorizontalAlignment = HorizontalAlignment.Left };

        static ToggleSwitch BoolSwitch(bool on) => new ToggleSwitch { Text = "", Checked = on, FontSize = Visuals.BaseFontSize, HorizontalAlignment = HorizontalAlignment.Left };

        // The control of an editable value, or null when the saved value is outside the range
        // the control can show (then it is shown as text and listed as a problem).
        FrameworkElement Editor(SaveField field, Es2Record record, TextBlock label)
        {
            switch (field.Kind)
            {
                case SaveKind.Bool:
                {
                    var box = BoolSwitch(record != null && record.AsBool());
                    box.CheckedChanged += (s, e) => Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, box.Checked));
                    return box;
                }
                case SaveKind.Int when field.Key == SaveSchema.CentsKey:
                {
                    var cents = Number(0, 99, SaveEdit.Cents(save), 0, 1);
                    label.Text = "Cents of the money";
                    cents.ValueChanged += (s, e) => { Edit(field.Key, label, () => SaveEdit.SetCents(save, (int)cents.Value)); };
                    return cents;
                }
                case SaveKind.Int when field.Choices.Count > 0:
                {
                    int offset = double.IsNaN(field.Min) ? 0 : (int)field.Min;
                    int index = record.AsInt() - offset;
                    if (index < 0 || index >= field.Choices.Count) { return null; }
                    var list = new ComboBox { Width = NumberWidth, ItemsSource = field.Choices.ToList(), HorizontalAlignment = HorizontalAlignment.Left };
                    list.SelectedIndex = index;
                    list.SelectionChanged += (s, e) => { if (list.SelectedIndex >= 0) { Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, list.SelectedIndex + offset)); } };
                    return list;
                }
                case SaveKind.Int:
                {
                    int v = record.AsInt();
                    if (field.CheckRange(v) != null) { return null; }
                    var number = Number((decimal)field.Min, (decimal)field.Max, v, 0, 1);
                    number.ValueChanged += (s, e) => { Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, (int)number.Value)); };
                    return number;
                }
                case SaveKind.Float:
                {
                    float v = record.AsFloat();
                    if (field.CheckRange(v) != null) { return null; }
                    int decimals = field.Max <= 10 ? 3 : 1;
                    // A condition goes up to the durability of the fitted part or tyre, when the
                    // catalogue knows it (a higher saved value stays selectable).
                    double max = Catalogue == null ? double.NaN : CarEdit.MaxCondition(save, Catalogue, field.Key);
                    max = double.IsNaN(max) || max > field.Max ? field.Max : Math.Max(max, v);
                    var number = Number((decimal)field.Min, (decimal)max, Math.Round((decimal)v, decimals), decimals, field.Max <= 10 ? 0.1m : 1m);
                    number.ValueChanged += (s, e) => { Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, (float)number.Value)); };
                    return number;
                }
                case SaveKind.Color:
                {
                    // A colour picker (the swatch opens its panel); the code beside it is only shown.
                    Es2Color c = record.AsColor();
                    var picker = new ColorSwatch(ToColor(c));
                    var code = new TextBlock { Text = SaveValueText.Hex(c), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                    picker.ColorChanged += (s, e) =>
                    {
                        var n = picker.Color;
                        c = new Es2Color(n.R / 255f, n.G / 255f, n.B / 255f, c.A);
                        code.Text = SaveValueText.Hex(c);
                        Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, c));
                    };
                    return new StackPanel { Orientation = Orientation.Horizontal, Children = { picker, code } };
                }
                default: return null;
            }
        }

        // The control of a value changed with the catalogue (CarEdit), or null to show it as text.
        FrameworkElement CarEditor(SaveField field, Es2Record record, TextBlock label)
        {
            GameCatalogue cat = Catalogue;
            IList<CarEdit.Choice> choices = CarEdit.Choices(save, cat, field.Key);
            if (choices != null)
            {
                int current = record.AsInt();
                if (field.Key.EndsWith("CompoundID", StringComparison.Ordinal))
                {
                    // Only a fitted tyre has a compound; 0 loads as soft.
                    Es2Record tyre = save.Get(field.Key.Substring(0, 2) + "WheelID");
                    if (tyre == null || !tyre.IsSingle || tyre.Type != Es2ValueType.Int32 || tyre.AsInt() <= 0) { return null; }
                    if (current == 0) { current = 1; }
                }
                int index = choices.ToList().FindIndex(c => !c.IsHeading && c.Value == current);
                if (index < 0) { return null; }
                ComboBox list;
                if (choices.Any(c => c.IsHeading))
                {
                    // The part lists: the parts under a heading per tier, which cannot be chosen.
                    var grouped = new HeadingComboBox { Width = NumberWidth, HorizontalAlignment = HorizontalAlignment.Left };
                    foreach (CarEdit.Choice c in choices)
                    {
                        if (c.IsHeading) { grouped.AddHeading(c.Text); } else { grouped.AddEntry(c.Text); }
                    }
                    list = grouped;
                    grouped.SelectedIndex = index;
                    grouped.EntryChanged += (s, e) => CarChange(() => CarEdit.Choose(save, cat, field.Key, choices[grouped.SelectedIndex].Value));
                }
                else
                {
                    list = new ComboBox { Width = NumberWidth, ItemsSource = choices.Select(c => c.Text).ToList(), HorizontalAlignment = HorizontalAlignment.Left };
                    list.SelectedIndex = index;
                    list.SelectionChanged += (s, e) =>
                    {
                        CarEdit.Choice chosen = list.SelectedIndex >= 0 ? choices[list.SelectedIndex] : null;
                        if (chosen != null && !chosen.IsHeading) { CarChange(() => CarEdit.Choose(save, cat, field.Key, chosen.Value)); }
                    };
                }
                list.MaxDropDownHeight = 420;
                return list;
            }
            switch (field.Kind)
            {
                case SaveKind.Bool:
                {
                    string extra = field.Key.Substring(0, field.Key.Length - "Installed".Length);
                    var box = BoolSwitch(CarEdit.ExtraFitted(save, extra));
                    box.CheckedChanged += async (s, e) =>
                    {
                        if (building) { return; }
                        if (!box.Checked && extra == "roofRack" && InventoryValues.HasItems(save, "roof")
                            && await MessageBox.Show(Window.GetWindow(this), "All items on the roof rack are deleted with it. Take the roof rack off?", DialogTitle, MsgButtons.YesNo, MsgIcon.Warning) != MsgResult.Yes)
                        {
                            building = true;
                            box.Checked = true;
                            building = false;
                            return;
                        }
                        CarChange(() => CarEdit.SetExtra(save, cat, extra, box.Checked));
                    };
                    return box;
                }
                case SaveKind.Int:
                case SaveKind.Float:
                {
                    // Fuel, water and battery charge up to what the fitted part holds.
                    double capacity = CarEdit.Capacity(save, cat, field.Key);
                    if (double.IsNaN(capacity)) { return null; }
                    double v = field.Kind == SaveKind.Int ? record.AsInt() : record.AsFloat();
                    if (double.IsNaN(v) || v < 0) { return null; }
                    int decimals = field.Kind == SaveKind.Int ? 0 : 2;
                    var number = Number(0, (decimal)Math.Max(capacity, v), Math.Round((decimal)v, decimals), decimals, decimals == 0 ? 1m : 0.1m);
                    number.ValueChanged += (s, e) => { Edit(field.Key, label, () => CarEdit.SetAmount(save, cat, field.Key, (double)number.Value)); };
                    return number;
                }
                default: return null;
            }
        }

        void Edit(string key, TextBlock label, Action change)
        {
            if (building) { return; }
            try
            {
                change();
                status.Text = "";
            }
            catch (ArgumentException e) { status.Text = e.Message; }
            Recount();
            label.FontWeight = edited.Contains(key) ? FontWeights.Bold : FontWeights.Normal;
            UpdateButtons();
        }

        // A change of the car brings other values along (condition, capacity, weight, items on the
        // roof rack), so the tab is built again once the control's event is over, at the same
        // scroll position.
        void CarChange(Action change)
        {
            if (building) { return; }
            try
            {
                change();
                status.Text = "";
            }
            catch (ArgumentException e) { status.Text = e.Message; }
            Dispatcher.BeginInvoke(new Action(Rebuild));
        }

        void Rebuild()
        {
            double y = (originalTab.Content as ScrollViewer)?.VerticalOffset ?? 0;
            Recount();
            Build();
            if (originalTab.Content is ScrollViewer scroll)
            {
                // The new content has no size before its first layout.
                Dispatcher.BeginInvoke(new Action(() => scroll.ScrollToVerticalOffset(y)), DispatcherPriority.Loaded);
            }
        }

        // The changed values: the keys whose record differs from the save as read.
        void Recount()
        {
            edited.Clear();
            edited.UnionWith(save.ChangedKeys());
        }

        async Task SaveChanges()
        {
            if (!CanEdit) { return; }
            IList<string> before = SaveSchema.Check(SaveGame.Load(saveDir));
            IList<string> after = SaveSchema.Check(save);
            var added = after.Except(before).ToList();
            if (added.Count > 0 && await MessageBox.Show(Window.GetWindow(this), "After these changes the game may stop loading the save:\n- " + string.Join("\n- ", added) + "\n\nSave anyway?", DialogTitle, MsgButtons.YesNo, MsgIcon.Warning) != MsgResult.Yes) { return; }
            try
            {
                SaveWriter.Result result = SaveWriter.Write(save, backupRoot, DateTime.Now, gameRunning);
                AppLog.Log(Level.Info, "save editor: wrote " + string.Join(", ", result.Written) + ", backup " + result.Backup);
                Reload("Saved (" + result.Written.Count + " files). Backup: " + Path.GetFileName(result.Backup));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            {
                AppLog.Log(Level.Error, "save editor: " + e.Message);
                await MessageBox.Show(Window.GetWindow(this), "The save was not changed:\n" + e.Message, DialogTitle, MsgButtons.Ok, MsgIcon.Error);
            }
        }

        async void BackUpNow()
        {
            try
            {
                string backup = SaveBackup.Create(saveDir, backupRoot, DateTime.Now);
                SaveBackup.Prune(backupRoot);
                status.Text = "Backed up: " + Path.GetFileName(backup);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                await MessageBox.Show(Window.GetWindow(this), "The backup failed:\n" + e.Message, DialogTitle, MsgButtons.Ok, MsgIcon.Error);
            }
            UpdateButtons();
        }

        async Task RestoreBackup()
        {
            IList<string> backups = SaveBackup.List(backupRoot);
            string selected = DialogHost.ShowModal<string>(new RestoreWindow(backups) { Owner = Window.GetWindow(this) });
            if (selected == null) { return; }
            if (edited.Count > 0 && await MessageBox.Show(Window.GetWindow(this), "Drop the changes that are not saved?", DialogTitle, MsgButtons.YesNo, MsgIcon.Question) != MsgResult.Yes) { return; }
            try
            {
                string before = SaveBackup.Restore(selected, saveDir, backupRoot, DateTime.Now, gameRunning);
                AppLog.Log(Level.Info, "save editor: restored " + selected + ", the state before is in " + before);
                edited.Clear();
                Reload("Restored " + SaveValueText.BackupTitle(selected) + ". The save as it was is backed up in " + Path.GetFileName(before) + ".");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException || e is InvalidDataException)
            {
                await MessageBox.Show(Window.GetWindow(this), "The save was not restored:\n" + e.Message, DialogTitle, MsgButtons.Ok, MsgIcon.Error);
            }
        }

        static Color ToColor(Es2Color c) => Color.FromRgb((byte)SaveValueText.Byte(c.R), (byte)SaveValueText.Byte(c.G), (byte)SaveValueText.Byte(c.B));

        // The list of backups to restore, newest first. The result (DialogHost) is the chosen backup
        // folder, or null.
        sealed class RestoreWindow : Window
        {
            readonly ListBox list = new ListBox { MinHeight = 200 };
            readonly IList<string> backups;

            public RestoreWindow(IList<string> backups)
            {
                this.backups = backups;
                Title = AppInfo.Title + " - Restore the save";
                ResizeMode = ResizeMode.NoResize;
                ShowInTaskbar = false;
                Width = 460;
                SizeToContent = SizeToContent.Height;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
                FontSize = Visuals.BaseFontSize;
                var info = Visuals.Text("Choose the backup to put back. The save as it is now is backed up first.", margin: new Thickness(0, 0, 0, 8));
                list.ItemsSource = backups.Select(SaveValueText.BackupTitle).ToList();
                if (backups.Count > 0) { list.SelectedIndex = 0; }
                var ok = new Button { Content = "Restore", MinWidth = 88, IsDefault = true, Padding = new Thickness(10, 3, 10, 3) };
                ok.Click += (s, e) => DialogHost.Finish(this, list.SelectedIndex >= 0 ? backups[list.SelectedIndex] : null);
                var cancel = new Button { Content = "Cancel", MinWidth = 88, IsCancel = true, Padding = new Thickness(10, 3, 10, 3) };
                cancel.Click += (s, e) => DialogHost.Finish(this, null);
                var buttons = Visuals.Row(8, ok, cancel);
                buttons.HorizontalAlignment = HorizontalAlignment.Right;
                buttons.Margin = new Thickness(0, 12, 0, 0);
                Content = new StackPanel { Margin = new Thickness(16), Children = { info, list, buttons } };
            }
        }
    }
}
