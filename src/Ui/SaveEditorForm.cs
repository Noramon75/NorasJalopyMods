using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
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
    // brings other values along.
    internal sealed class SaveEditorForm : Form
    {
        // The catalogue of the last game folder, kept while the app runs: the data files do not
        // change, and reading them takes a moment.
        static string catalogueDir;
        static GameCatalogue catalogueCache;
        static string catalogueError;

        readonly string saveDir;
        readonly string backupRoot;
        readonly bool supported;
        readonly Func<bool> gameRunning;
        readonly ToolTip tips = new ToolTip { AutoPopDelay = 20000 };
        readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        readonly Label notice = new Label { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 6, 8, 6), MaximumSize = new Size(784, 0) };
        readonly Label problems = new Label { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 0, 8, 6), MaximumSize = new Size(784, 0), ForeColor = Color.Firebrick };
        readonly Label status = new Label { AutoSize = true, Location = new Point(12, 46) };
        readonly Button saveButton = new Button { Text = "Save changes", Size = new Size(120, 28) };
        readonly Button discardButton = new Button { Text = "Discard", Size = new Size(100, 28) };
        readonly Button backupButton = new Button { Text = "Back up now", Size = new Size(110, 28) };
        readonly Button restoreButton = new Button { Text = "Restore...", Size = new Size(100, 28) };
        readonly Button closeButton = new Button { Text = "Close", Size = new Size(100, 28), DialogResult = DialogResult.Cancel };
        readonly HashSet<string> edited = new HashSet<string>(StringComparer.Ordinal);
        SaveGame save;
        bool building;

        public const string Warning = "Wrong values can break your save, and changed values can unlock achievements you have not earned. "
            + "The app backs up the whole save before every change (Restore puts a backup back).";

        public SaveEditorForm(string saveDir, string backupRoot, string gameDir, bool supported, Func<bool> gameRunning)
        {
            LoadCatalogue(gameDir);
            this.saveDir = saveDir;
            this.backupRoot = backupRoot;
            this.supported = supported;
            this.gameRunning = gameRunning;
            Text = Program.Title + " - Save editor";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = SystemFonts.MessageBoxFont;
            Icon = Program.AppIcon;
            ClientSize = new Size(800, 760);

            tabs.TabPages.Add(new TabPage("Original values") { UseVisualStyleBackColor = true });
            tabs.TabPages.Add(new TabPage("Mod values") { UseVisualStyleBackColor = true });
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 72 };
            saveButton.Location = new Point(12, 10);
            discardButton.Location = new Point(138, 10);
            backupButton.Location = new Point(456, 10);
            restoreButton.Location = new Point(572, 10);
            closeButton.Location = new Point(688, 10);
            saveButton.Click += (s, e) => SaveChanges();
            discardButton.Click += (s, e) => Reload("Changes discarded.");
            backupButton.Click += (s, e) => BackUpNow();
            restoreButton.Click += (s, e) => RestoreBackup();
            tips.SetToolTip(saveButton, "Writes the changes to the save, after a full backup of the save folder.");
            tips.SetToolTip(discardButton, "Reads the save again and drops the changes.");
            tips.SetToolTip(backupButton, "Copies the whole save folder into the backups (save-backups in the settings folder).");
            tips.SetToolTip(restoreButton, "Puts the save folder back to one of the backups.");
            bottom.Controls.AddRange(new Control[] { saveButton, discardButton, backupButton, restoreButton, closeButton, status });
            var warning = new Label
            {
                Text = "⚠ " + Warning, Dock = DockStyle.Top, AutoSize = true, MaximumSize = new Size(784, 0),
                Padding = new Padding(8, 8, 8, 4), ForeColor = Color.DarkOrange, Font = new Font(Font, FontStyle.Bold),
            };
            Controls.Add(tabs);
            Controls.Add(problems);
            Controls.Add(notice);
            Controls.Add(warning);
            Controls.Add(bottom);
            CancelButton = closeButton;
            FormClosing += (s, e) =>
            {
                if (edited.Count > 0 && MessageBox.Show(this, "Drop the changes that are not saved?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { e.Cancel = true; }
            };
            Reload(null);
        }

        static GameCatalogue Catalogue => catalogueCache;

        static void LoadCatalogue(string gameDir)
        {
            if (string.IsNullOrEmpty(gameDir)) { catalogueError = "there is no game folder"; catalogueCache = null; catalogueDir = null; return; }
            if (string.Equals(gameDir, catalogueDir, StringComparison.OrdinalIgnoreCase)) { return; }
            Cursor.Current = Cursors.WaitCursor;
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

        // Reads the save again and rebuilds both tabs.
        void Reload(string message)
        {
            try { save = SaveGame.Load(saveDir); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                save = SaveGame.Empty(saveDir);
                message = "The save could not be read: " + e.Message;
            }
            edited.Clear();
            Build();
            status.Text = message ?? "";
        }

        bool CanEdit => supported && save.Exists && !gameRunning();

        void Build()
        {
            building = true;
            bool running = gameRunning();
            var lines = new List<string> { "Save folder: " + AppPaths.Short(saveDir) };
            if (!save.Exists) { lines.Add("There is no save yet. Start a game and sleep once; the game saves when you sleep."); }
            else if (!supported) { lines.Add("Read only: the game folder is not identified as game 1.0, whose save values the editor knows."); }
            else if (running) { lines.Add("Read only: Jalopy is running. Close the game to change the save; it would overwrite the changes when it saves."); }
            if (save.Unreadable.Count > 0) { lines.Add("Not readable and left alone: " + string.Join(", ", save.Unreadable)); }
            if (save.Exists && Catalogue == null) { lines.Add("IDs are shown as numbers: the names come from the game's data files, and " + catalogueError + "."); }
            notice.Text = string.Join("\n", lines);
            IList<string> found = save.Exists ? SaveSchema.Check(save) : new List<string>();
            problems.Text = found.Count == 0 ? "" : "The game may stop loading this save:\n- " + string.Join("\n- ", found);
            problems.Visible = found.Count > 0;

            var entries = save.Exists ? SaveSchema.EditorEntries(save) : SaveSchema.Entries(save);
            Fill(tabs.TabPages[0], entries.Where(e => !e.Key.IsMod).ToList(), "The save holds no values yet.");
            Fill(tabs.TabPages[1], entries.Where(e => e.Key.IsMod).ToList(), "No mod keeps a value in this save. Money with cents and Camera views do once they are on and the game saves.");
            building = false;
            UpdateButtons();
        }

        void UpdateButtons()
        {
            bool edit = CanEdit;
            saveButton.Enabled = edit && edited.Count > 0;
            discardButton.Enabled = edited.Count > 0;
            backupButton.Enabled = save.Exists;
            restoreButton.Enabled = supported && !gameRunning() && SaveBackup.List(backupRoot).Count > 0;
            saveButton.Text = edited.Count > 0 ? "Save changes (" + edited.Count + ")" : "Save changes";
        }

        void Fill(TabPage page, IList<KeyValuePair<SaveField, Es2Record>> entries, string empty)
        {
            page.SuspendLayout();
            foreach (Control old in page.Controls.Cast<Control>().ToList()) { old.Dispose(); }
            page.Controls.Clear();
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(6) };
            if (entries.Count == 0) { flow.Controls.Add(new Label { Text = empty, AutoSize = true, Margin = new Padding(6, 8, 6, 6) }); }
            string group = null;
            bool edit = CanEdit;
            // By group, and inside a group in the schema's order (values the save does not hold, such as
            // stamps not yet earned, among the others; unknown keys last).
            foreach (var entry in entries.OrderBy(e => SaveSchema.Groups.IndexOf(e.Key.Group)).ThenBy(e => FieldOrder(e.Key)))
            {
                if (entry.Key.Group != group)
                {
                    group = entry.Key.Group;
                    flow.Controls.Add(new Label { Text = group, AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, flow.Controls.Count == 0 ? 4 : 14, 3, 4) });
                }
                flow.Controls.Add(Row(entry.Key, entry.Value, edit));
            }
            // Space below the last row, so it does not end at the edge when scrolled down.
            flow.Controls.Add(new Panel { Size = new Size(1, 12), Margin = Padding.Empty });
            page.Controls.Add(flow);
            page.ResumeLayout();
        }

        static int FieldOrder(SaveField field)
        {
            int i = SaveSchema.Fields.IndexOf(field);
            return i < 0 ? int.MaxValue : i;
        }

        // One value: the label on the left, the control or the text on the right.
        Control Row(SaveField field, Es2Record record, bool edit)
        {
            // The row has the form's font before its controls are added, so a number field or a list
            // takes its final height at once and the row can grow to it (larger fonts and scaling).
            var row = new Panel { Size = new Size(740, 26), Margin = new Padding(3, 1, 3, 1), Font = Font };
            bool trophy = field.Note.IndexOf("achievement", StringComparison.OrdinalIgnoreCase) >= 0;
            var label = new Label { Text = field.Label, AutoSize = false, Location = new Point(12, 4), Size = new Size(330, 20), AutoEllipsis = true };
            if (edited.Contains(field.Key)) { label.Font = new Font(Font, FontStyle.Bold); }
            bool byCatalogue = field.NeedsCatalogue && Catalogue != null;
            string note = byCatalogue ? field.CatalogueNote : field.Note;
            string tip = field.Key + (note.Length > 0 ? "\n" + note : "");
            tips.SetToolTip(label, tip);
            row.Controls.Add(label);
            if (trophy)
            {
                // The trophy as on the mod tabs: Segoe UI Symbol (the default font has no such sign),
                // orange because the value may unlock an achievement.
                int x = 12 + Math.Min(300, TextRenderer.MeasureText(field.Label, Font).Width) + 2;
                var sign = new Label { Text = "\U0001F3C6", AutoSize = true, Location = new Point(x, 2), ForeColor = Color.DarkOrange, Cursor = Cursors.Help, Font = new Font("Segoe UI Symbol", Font.Size) };
                tips.SetToolTip(sign, field.Note);
                row.Controls.Add(sign);
                sign.BringToFront();
            }
            bool editable = edit && (field.Editable || byCatalogue) && (record == null ? field.OffWhenMissing : field.Matches(record));
            string blocked = editable ? SaveEdit.Blocked(save, field.Key) : null;
            if (blocked != null)
            {
                editable = false;
                tip += "\n" + blocked;
            }
            Control value = !editable ? null : byCatalogue ? CarEditor(field, record, label) : Editor(field, record, label);
            IList<string[]> keyRows = value == null && field.Key == SaveSchema.KeyBindingsKey ? SaveSchema.KeyBindingRows(record) : null;
            if (keyRows != null)
            {
                value = KeyTable(keyRows);
                tips.SetToolTip(value, tip);
            }
            else if (value == null)
            {
                // Lists wrap over several lines; the row grows with the text, so the next row
                // follows without a gap or an overlap.
                string shown = Display(save, field, record);
                // The label measures itself (with the form's font, before it has a parent), so the
                // height fits the way it draws its lines; a few pixels spare for the last line.
                var text = new Label { Text = shown, AutoSize = false, Font = Font, Location = new Point(350, 4), ForeColor = (field.Editable || byCatalogue) && blocked == null ? SystemColors.ControlText : SystemColors.GrayText };
                int preferred = text.GetPreferredSize(new Size(ValueWidth, 0)).Height;
                int height = preferred > TextRenderer.MeasureText("Ag", Font).Height * 3 / 2 ? preferred + 4 : 20;
                text.Size = new Size(ValueWidth, height);
                tips.SetToolTip(text, tip);
                value = text;
            }
            else { SetTip(value, tip); }
            row.Controls.Add(value);
            row.Height = Math.Max(row.Height, value.Bottom + 2);
            return row;
        }

        // The key bindings as a small table: action, first key, second key.
        Control KeyTable(IList<string[]> rows)
        {
            var table = new Panel { Location = new Point(350, 4), Font = Font };
            int line = TextRenderer.MeasureText("Ag", Font).Height + 2;
            int[] x = { 0, 150, 265 };
            string[] header = { "Action", "1st key", "2nd key" };
            var bold = new Font(Font, FontStyle.Bold);
            for (int c = 0; c < 3; c++) { table.Controls.Add(new Label { Text = header[c], Location = new Point(x[c], 0), AutoSize = true, Font = bold, ForeColor = SystemColors.GrayText }); }
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    table.Controls.Add(new Label { Text = rows[r][c], Location = new Point(x[c], (r + 1) * line), AutoSize = true, ForeColor = SystemColors.GrayText });
                }
            }
            table.Size = new Size(ValueWidth, (rows.Count + 1) * line + 4);
            return table;
        }

        const int ValueWidth = 380;
        const int NumberWidth = 120;

        void SetTip(Control control, string tip)
        {
            tips.SetToolTip(control, tip);
            foreach (Control child in control.Controls) { tips.SetToolTip(child, tip); }
        }

        // Numbers as the number fields show them: with the thousands separator and the decimal
        // sign of the user's culture; list items are parted by the culture's list separator,
        // since a comma may be the decimal sign.
        static string Display(SaveGame save, SaveField field, Es2Record record)
        {
            if (record == null) { return "false"; }
            // An ID by its name; a list of IDs with one element per line.
            string named = Catalogue?.Describe(save, field.Key, record);
            if (named != null) { return named; }
            if (field.Choices.Count > 0 && field.Matches(record) && field.Kind == SaveKind.Int)
            {
                int v = record.AsInt() - (double.IsNaN(field.Min) ? 0 : (int)field.Min);
                if (v >= 0 && v < field.Choices.Count) { return field.Choices[v]; }
            }
            try
            {
                CultureInfo culture = CultureInfo.CurrentCulture;
                string comma = culture.TextInfo.ListSeparator + " ";
                switch (record.Type)
                {
                    case Es2ValueType.Int32 when record.IsSingle: return record.AsInt().ToString("N0", culture);
                    case Es2ValueType.Single when record.IsSingle: return record.AsFloat().ToString("#,##0.###", culture);
                    case Es2ValueType.Int32 when record.IsList: return "[" + string.Join(comma, record.AsIntList().Select(v => v.ToString("N0", culture))) + "]";
                    case Es2ValueType.Single when record.IsList: return "[" + string.Join(comma, record.AsFloatList().Select(v => v.ToString("#,##0.###", culture))) + "]";
                    case Es2ValueType.Color when record.IsSingle: return Hex(record.AsColor());
                }
            }
            catch (InvalidDataException) { }
            return record.Describe();
        }

        // The control of an editable value, or null when the saved value is outside the range
        // the control can show (then it is shown as text and listed as a problem).
        Control Editor(SaveField field, Es2Record record, Label label)
        {
            var at = new Point(350, 1);
            switch (field.Kind)
            {
                case SaveKind.Bool:
                {
                    var box = new ToggleSwitch { Location = new Point(350, 2), AutoSize = true, Checked = record != null && record.AsBool(), Text = "" };
                    box.CheckedChanged += (s, e) => Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, box.Checked));
                    return box;
                }
                case SaveKind.Int when field.Key == SaveSchema.CentsKey:
                {
                    var cents = new NumericUpDown { Location = at, Width = NumberWidth, Minimum = 0, Maximum = 99, Value = SaveEdit.Cents(save) };
                    label.Text = "Cents of the money";
                    cents.ValueChanged += (s, e) => Edit(field.Key, label, () => SaveEdit.SetCents(save, (int)cents.Value));
                    return cents;
                }
                case SaveKind.Int when field.Choices.Count > 0:
                {
                    int offset = double.IsNaN(field.Min) ? 0 : (int)field.Min;
                    int index = record.AsInt() - offset;
                    if (index < 0 || index >= field.Choices.Count) { return null; }
                    var list = new ComboBox { Location = at, Width = NumberWidth, DropDownStyle = ComboBoxStyle.DropDownList };
                    list.Items.AddRange(field.Choices.Cast<object>().ToArray());
                    // As narrow as the number fields; the open list is as wide as its longest entry.
                    list.DropDownWidth = Math.Max(NumberWidth, field.Choices.Max(c => TextRenderer.MeasureText(c, Font).Width) + SystemInformation.VerticalScrollBarWidth + 8);
                    list.SelectedIndex = index;
                    list.SelectedIndexChanged += (s, e) => Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, list.SelectedIndex + offset));
                    return list;
                }
                case SaveKind.Int:
                {
                    int v = record.AsInt();
                    if (field.CheckRange(v) != null) { return null; }
                    var number = new NumericUpDown { Location = at, Width = NumberWidth, Minimum = (decimal)field.Min, Maximum = (decimal)field.Max, Value = v, ThousandsSeparator = true };
                    number.ValueChanged += (s, e) => Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, (int)number.Value));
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
                    var number = new NumericUpDown
                    {
                        Location = at, Width = NumberWidth, DecimalPlaces = decimals, ThousandsSeparator = true, Increment = field.Max <= 10 ? 0.1m : 1m,
                        Minimum = (decimal)field.Min, Maximum = (decimal)max, Value = Math.Round((decimal)v, decimals),
                    };
                    number.ValueChanged += (s, e) => Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, (float)number.Value));
                    return number;
                }
                case SaveKind.Color:
                {
                    // A small box in the colour opens the colour dialog; the code beside it is
                    // only shown, not typed.
                    Es2Color c = record.AsColor();
                    var box = new Panel { Location = new Point(0, 2), Size = new Size(36, 18), BorderStyle = BorderStyle.FixedSingle, BackColor = ToColor(c), Cursor = Cursors.Hand };
                    var code = new Label { Location = new Point(44, 3), AutoSize = true, Text = Hex(c) };
                    box.Click += (s, e) =>
                    {
                        using (var dialog = new ColorDialog { FullOpen = true, Color = ToColor(c) })
                        {
                            if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                            c = new Es2Color(dialog.Color.R / 255f, dialog.Color.G / 255f, dialog.Color.B / 255f, c.A);
                            box.BackColor = ToColor(c);
                            code.Text = Hex(c);
                            Edit(field.Key, label, () => SaveEdit.Set(save, field.Key, c));
                        }
                    };
                    var pair = new Panel { Location = at, Size = new Size(ValueWidth, 22) };
                    pair.Controls.Add(box);
                    pair.Controls.Add(code);
                    return pair;
                }
                default: return null;
            }
        }

        // The control of a value changed with the catalogue (CarEdit), or null to show it as text.
        Control CarEditor(SaveField field, Es2Record record, Label label)
        {
            GameCatalogue cat = Catalogue;
            var at = new Point(350, 1);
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
                    var grouped = new HeadingComboBox { Location = at, Width = NumberWidth };
                    foreach (CarEdit.Choice c in choices)
                    {
                        if (c.IsHeading) { grouped.AddHeading(c.Text); } else { grouped.AddEntry(c.Text); }
                    }
                    grouped.DropDownWidth = Math.Max(NumberWidth, grouped.ListWidth());
                    list = grouped;
                }
                else
                {
                    list = new ComboBox { Location = at, Width = NumberWidth, DropDownStyle = ComboBoxStyle.DropDownList };
                    list.Items.AddRange(choices.Select(c => (object)c.Text).ToArray());
                    list.DropDownWidth = Math.Max(NumberWidth, choices.Max(c => TextRenderer.MeasureText(c.Text, Font).Width) + SystemInformation.VerticalScrollBarWidth + 8);
                }
                list.MaxDropDownItems = 20;
                list.SelectedIndex = index;
                list.SelectedIndexChanged += (s, e) =>
                {
                    CarEdit.Choice chosen = list.SelectedIndex >= 0 ? choices[list.SelectedIndex] : null;
                    if (chosen != null && !chosen.IsHeading) { CarChange(() => CarEdit.Choose(save, cat, field.Key, chosen.Value)); }
                };
                return list;
            }
            switch (field.Kind)
            {
                case SaveKind.Bool:
                {
                    string extra = field.Key.Substring(0, field.Key.Length - "Installed".Length);
                    var box = new ToggleSwitch { Location = new Point(350, 2), AutoSize = true, Checked = CarEdit.ExtraFitted(save, extra), Text = "" };
                    box.CheckedChanged += (s, e) =>
                    {
                        if (building) { return; }
                        if (!box.Checked && extra == "roofRack" && InventoryValues.HasItems(save, "roof")
                            && MessageBox.Show(this, "All items on the roof rack are deleted with it. Take the roof rack off?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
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
                    var number = new NumericUpDown
                    {
                        Location = at, Width = NumberWidth, DecimalPlaces = decimals, ThousandsSeparator = true, Increment = decimals == 0 ? 1m : 0.1m,
                        Minimum = 0, Maximum = (decimal)Math.Max(capacity, v), Value = Math.Round((decimal)v, decimals),
                    };
                    number.ValueChanged += (s, e) => Edit(field.Key, label, () => CarEdit.SetAmount(save, cat, field.Key, (double)number.Value));
                    return number;
                }
                default: return null;
            }
        }

        void Edit(string key, Label label, Action change)
        {
            if (building) { return; }
            try
            {
                change();
                status.Text = "";
            }
            catch (ArgumentException e) { status.Text = e.Message; }
            Recount();
            label.Font = edited.Contains(key) ? new Font(Font, FontStyle.Bold) : Font;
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
            BeginInvoke((Action)Rebuild);
        }

        void Rebuild()
        {
            var flow = tabs.TabPages[0].Controls.OfType<FlowLayoutPanel>().FirstOrDefault();
            int y = flow == null ? 0 : -flow.AutoScrollPosition.Y;
            Recount();
            Build();
            flow = tabs.TabPages[0].Controls.OfType<FlowLayoutPanel>().FirstOrDefault();
            if (flow != null) { flow.AutoScrollPosition = new Point(0, y); }
        }

        // The changed values: the keys whose record differs from the save as read.
        void Recount()
        {
            edited.Clear();
            edited.UnionWith(save.ChangedKeys());
        }

        void SaveChanges()
        {
            if (!CanEdit) { return; }
            IList<string> before = SaveSchema.Check(SaveGame.Load(saveDir));
            IList<string> after = SaveSchema.Check(save);
            var added = after.Except(before).ToList();
            if (added.Count > 0 && MessageBox.Show(this, "After these changes the game may stop loading the save:\n- " + string.Join("\n- ", added) + "\n\nSave anyway?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) { return; }
            try
            {
                SaveWriter.Result result = SaveWriter.Write(save, backupRoot, DateTime.Now, gameRunning);
                AppLog.Log(Level.Info, "save editor: wrote " + string.Join(", ", result.Written) + ", backup " + result.Backup);
                Reload("Saved (" + result.Written.Count + " files). Backup: " + Path.GetFileName(result.Backup));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            {
                AppLog.Log(Level.Error, "save editor: " + e.Message);
                MessageBox.Show(this, "The save was not changed:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void BackUpNow()
        {
            try
            {
                string backup = SaveBackup.Create(saveDir, backupRoot, DateTime.Now);
                SaveBackup.Prune(backupRoot);
                status.Text = "Backed up: " + Path.GetFileName(backup);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                MessageBox.Show(this, "The backup failed:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            UpdateButtons();
        }

        void RestoreBackup()
        {
            IList<string> backups = SaveBackup.List(backupRoot);
            using (var dialog = new RestoreForm(backups))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Selected == null) { return; }
                if (edited.Count > 0 && MessageBox.Show(this, "Drop the changes that are not saved?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
                try
                {
                    string before = SaveBackup.Restore(dialog.Selected, saveDir, backupRoot, DateTime.Now, gameRunning);
                    AppLog.Log(Level.Info, "save editor: restored " + dialog.Selected + ", the state before is in " + before);
                    edited.Clear();
                    Reload("Restored " + RestoreForm.Title(dialog.Selected) + ". The save as it was is backed up in " + Path.GetFileName(before) + ".");
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException || e is InvalidDataException)
                {
                    MessageBox.Show(this, "The save was not restored:\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        static string Hex(Es2Color c) => "#" + ToColor(c).R.ToString("X2") + ToColor(c).G.ToString("X2") + ToColor(c).B.ToString("X2");

        static Color ToColor(Es2Color c) => Color.FromArgb(Byte(c.R), Byte(c.G), Byte(c.B));

        static int Byte(float v) => Math.Max(0, Math.Min(255, (int)Math.Round(v * 255)));

        // The list of backups to restore, newest first.
        sealed class RestoreForm : Form
        {
            readonly ListBox list = new ListBox { Location = new Point(12, 36), Size = new Size(396, 200) };
            readonly IList<string> backups;

            public RestoreForm(IList<string> backups)
            {
                this.backups = backups;
                Text = Program.Title + " - Restore the save";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                StartPosition = FormStartPosition.CenterParent;
                AutoScaleMode = AutoScaleMode.Font;
                Font = SystemFonts.MessageBoxFont;
                ClientSize = new Size(420, 290);
                var info = new Label { Text = "Choose the backup to put back. The save as it is now is backed up first.", Location = new Point(12, 10), Size = new Size(396, 22) };
                list.Items.AddRange(backups.Select(Title).Cast<object>().ToArray());
                if (list.Items.Count > 0) { list.SelectedIndex = 0; }
                var ok = new Button { Text = "Restore", Location = new Point(228, 250), Size = new Size(88, 28), DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Cancel", Location = new Point(320, 250), Size = new Size(88, 28), DialogResult = DialogResult.Cancel };
                Controls.AddRange(new Control[] { info, list, ok, cancel });
                AcceptButton = ok;
                CancelButton = cancel;
            }

            public string Selected => list.SelectedIndex >= 0 ? backups[list.SelectedIndex] : null;

            // "2026-12-06_183000" as "2026-12-06 18:30:00"; "first" as the first backup.
            public static string Title(string backup)
            {
                string name = Path.GetFileName(backup);
                if (name == SaveBackup.FirstName) { return "The first backup (before the first change)"; }
                return DateTime.TryParseExact(name.Length >= 17 ? name.Substring(0, 17) : name, "yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime t)
                    ? t.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + (name.Length > 17 ? " (" + name.Substring(17).TrimStart('_') + ")" : "")
                    : name;
            }
        }
    }
}
