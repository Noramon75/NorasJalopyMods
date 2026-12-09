using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // The mod tabs of the main window, built from the catalog: one tab per ModTab with mods (a tab
    // without mods is not shown), a group per category with its note and "Select all" (the group
    // Bugs: one switch "S.C.R.E.W. Bugs" for all fixes and a bug symbol that opens the list of
    // them by area, BugsDialog), and per mod
    // its control (switch, three-way switch, drop-down list, or switch with list) with warning
    // sign, trophy, "?", and description. The form keeps the selection logic and reads the state
    // of the controls through Boxes, AllBoxes, and Choices.
    internal sealed class ModTabs
    {
        internal const string WarningSign = "⚠";
        const string WarningMark = " ⚠";
        const string TrophySign = "\U0001F3C6";
        internal const string ConflictSign = "\u2694";
        const string MayPrevent = "May prevent: ";
        const string Helps = "Helps: ";
        const int ChoiceWidth = 150;

        // A mod with options: a drop-down list or a three-way switch (ThreeWaySwitch).
        internal sealed class Choice
        {
            public ModInfo Mod;
            public Control Control;
            public Func<int> Get;
            public Action<int> Set;
            public Action<bool> Block;
            public int SelectedIndex { get { return Get(); } set { Set(value); } }
        }

        internal readonly Dictionary<string, ToggleSwitch> Boxes = new Dictionary<string, ToggleSwitch>(StringComparer.OrdinalIgnoreCase);
        // "Select all" switches of categories with several mods, with the keys they switch.
        internal readonly Dictionary<ToggleSwitch, List<string>> AllBoxes = new Dictionary<ToggleSwitch, List<string>>();
        // "Select all" of categories whose mods are all three-way switches (ModViewCategory.ThreeWayAll):
        // a three-way switch itself, with the keys it sets.
        internal readonly Dictionary<ThreeWaySwitch, List<string>> AllSwitches = new Dictionary<ThreeWaySwitch, List<string>>();
        // The three positions of such a "Select all": the game's, at least some, full.
        static readonly ModOption[] AllPositions =
        {
            new ModOption("0", "", 0, SwitchTone.Off), new ModOption("1", "", 1, SwitchTone.Partial), new ModOption("2", "", 2, SwitchTone.On),
        };
        // Mods with options: a drop-down list, first entry = the game's default (mod off).
        internal readonly Dictionary<string, Choice> Choices = new Dictionary<string, Choice>(StringComparer.OrdinalIgnoreCase);
        // The music source of Own radio music (ModInfo.MusicSource), or null.
        internal MusicSourcePanel MusicSource;

        readonly Form owner;
        readonly ModCatalog catalog;
        readonly ToolTip tips;
        readonly Action changed;
        readonly Action<List<string>> toggleAll;
        readonly Action<List<string>, int> setAll;

        // changed: a mod's control changed; toggleAll: a "Select all" was clicked (with its keys);
        // setAll: a three-way "Select all" was set to a position (with its keys).
        internal ModTabs(Form owner, ModCatalog catalog, ToolTip tips, Action changed, Action<List<string>> toggleAll, Action<List<string>, int> setAll)
        {
            this.owner = owner;
            this.catalog = catalog;
            this.tips = tips;
            this.changed = changed;
            this.toggleAll = toggleAll;
            this.setAll = setAll;
        }

        Font Font => owner.Font;

        Font nameFont;

        // The mods' names, larger than the descriptions below them (7/6 of the window's font: 10.5
        // pt next to 9 pt), so a name stands out and its switch (ToggleSwitch.TrackSize) fits it.
        internal Font NameFont => nameFont ?? (nameFont = new Font(Font.FontFamily, Font.SizeInPoints * 7f / 6f, Font.Style));

        // The pages of the view (ModView); extraGroup gives a group to add at the end of a tab, or null.
        internal IEnumerable<TabPage> Build(Func<ModTab, Control> extraGroup)
        {
            foreach (var viewTab in new ModView(catalog).Tabs)
            {
                // The tab control leaves an "&" out when it measures a tab's width (as a mnemonic
                // prefix) but draws it ("Stability & Fix"), so the tab would end right after the text;
                // a trailing space gives back the usual margin ("&&" draws the same and is measured the same).
                string tabText = viewTab.Title.Contains("&") ? viewTab.Title + " " : viewTab.Title;
                var page = new TabPage(tabText) { Padding = new Padding(6), UseVisualStyleBackColor = true };
                var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
                foreach (var viewCategory in viewTab.Categories)
                {
                    string category = viewCategory.Name;
                    // A GroupBox treats "&" as a mnemonic prefix ("Border & routes"), so it is doubled.
                    var group = new GroupBox { Text = category.Replace("&", "&&"), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowOnly, Padding = new Padding(8, 4, 8, 4) };
                    var inner = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Dock = DockStyle.Fill };
                    var inCategory = viewCategory.Mods;
                    if (viewCategory.Note != null)
                    {
                        inner.Controls.Add(new Label { Text = viewCategory.Note, AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 3, 3, 6) });
                    }
                    if (viewCategory.SelectAllKeys.Count > 0 && viewCategory.Mods.All(viewTab.IsSwitchless))
                    {
                        AddBugs(inner, viewCategory);
                        group.Controls.Add(inner);
                        flow.Controls.Add(group);
                        continue;
                    }
                    if (viewCategory.ThreeWayAll)
                    {
                        var keys = viewCategory.SelectAllKeys.ToList();
                        var all3 = new ThreeWaySwitch("Select all", AllPositions, true) { Margin = new Padding(3, 3, 3, 6), Font = new Font(NameFont, FontStyle.Bold) };
                        all3.Picked += (s, e) => setAll(keys, all3.SelectedIndex);
                        AllSwitches[all3] = keys;
                        inner.Controls.Add(all3);
                    }
                    else if (viewCategory.SelectAllKeys.Count > 0)
                    {
                        var keys = viewCategory.SelectAllKeys.ToList();
                        // Bold, so it stands out from the mods.
                        var all = new ToggleSwitch { Text = "Select all", AutoCheck = false, ThreeState = true, Margin = new Padding(3, 3, 3, 6), Font = new Font(NameFont, FontStyle.Bold) };
                        all.Click += (s, e) => toggleAll(keys);
                        AllBoxes[all] = keys;
                        inner.Controls.Add(all);
                    }
                    foreach (var mod in inCategory)
                    {
                        // Shown below the mod it goes with (AddMusic).
                        if (mod.OnlyWith != null) { continue; }
                        // A line before each keep-one group (Road, Weather); it stretches to the
                        // column's widest switch.
                        if (viewCategory.StartsBlock(mod))
                        {
                            inner.Controls.Add(new Label { AutoSize = false, Height = 1, Anchor = AnchorStyles.Left | AnchorStyles.Right, BackColor = SystemColors.ControlDark, Margin = new Padding(3, 6, 3, 6) });
                        }
                        if (mod.HasOptions)
                        {
                            AddChoice(inner, mod, inCategory);
                            continue;
                        }
                        AddSwitch(inner, mod);
                    }
                    group.Controls.Add(inner);
                    flow.Controls.Add(group);
                }
                Control extra = extraGroup(viewTab.Tab);
                if (extra != null) { flow.Controls.Add(extra); }
                flow.SizeChanged += (s, e) => FillWidth(flow);
                page.Controls.Add(flow);
                yield return page;
            }
        }

        // The category Bugs: the one switch for all fixes (it is a "Select all" for the form's logic),
        // the bug symbol, and the description. Each fix keeps a switch that holds its state for the
        // form's logic but is not shown; the bug symbol opens the list of the fixes (BugsDialog).
        void AddBugs(FlowLayoutPanel inner, ModViewCategory category)
        {
            var keys = category.SelectAllKeys.ToList();
            var all = new ToggleSwitch { Text = ModView.BugsName, AutoCheck = false, ThreeState = true, Margin = Padding.Empty, Font = new Font(NameFont, FontStyle.Bold) };
            all.Click += (s, e) => toggleAll(keys);
            AllBoxes[all] = keys;
            foreach (var mod in category.Mods)
            {
                var box = new ToggleSwitch { Text = mod.Name, Font = NameFont, Tag = mod };
                box.CheckedChanged += (s, e) => changed();
                Boxes[mod.Key] = box;
            }
            var line = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false, Margin = new Padding(3, 3, 3, 0) };
            line.Controls.Add(all);
            var bugs = new BugButton { AccessibleName = "List of the bug fixes", Height = all.GetPreferredSize(Size.Empty).Height, Margin = new Padding(0, 0, 3, 0), TabStop = true };
            tips.SetToolTip(bugs, "List of the bug fixes");
            // Built once with the tab: the list only shows the catalog, its state is the switch's.
            var dialog = BugsDialog(category.Mods);
            bugs.Tag = dialog;
            bugs.Click += (s, e) => dialog.ShowDialog(owner);
            line.Controls.Add(bugs);
            inner.Controls.Add(line);
            inner.Controls.Add(new Label
            {
                Text = ModView.BugsDescription,
                AutoSize = true, ForeColor = SystemColors.GrayText,
                Margin = new Padding(3 + ToggleSwitch.TextIndent(NameFont), 0, 3, 6),
            });
        }

        // The list of the fixes, one box per area of the game (ModView.FixGroups) as the tabs show
        // their categories: each fix with its name, signs, "?", and description, without a switch.
        Form BugsDialog(IEnumerable<ModInfo> fixes)
        {
            var dialog = new Form
            {
                Text = ModView.BugsName, Font = Font, StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false,
                MinimizeBox = false, MaximizeBox = false, FormBorderStyle = FormBorderStyle.Sizable, Icon = owner.Icon,
                Size = new Size(owner.Width * 9 / 10, owner.Height * 9 / 10), MinimumSize = new Size(400, 300),
            };
            // The list looks like the tabs: their light background, and the margin outside the
            // scrolling panel, since AutoScroll leaves a panel's bottom padding out of the scroll range
            // and so cut off the last box's bottom line.
            var pane = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6), BackColor = SystemColors.Window };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            // A form gives the focus to its first selectable control, here the first "?" (in the box
            // Car, since no Save fix has help), and the panel scrolled to it; the anchor at the top
            // takes the focus instead, so the list opens at its start.
            var anchor = new FocusAnchor();
            flow.Controls.Add(anchor);
            dialog.Shown += (s, e) => { dialog.ActiveControl = anchor; flow.AutoScrollPosition = Point.Empty; };
            foreach (var area in ModView.FixGroups(fixes))
            {
                var group = new GroupBox { Text = ModView.GroupTitle(area.Key), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowOnly, Padding = new Padding(8, 4, 8, 4) };
                var inner = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Dock = DockStyle.Fill };
                foreach (var mod in area.Value)
                {
                    bool described = !string.IsNullOrEmpty(mod.Description);
                    var name = new Label { Text = mod.Name, Font = NameFont, AutoSize = true, Margin = new Padding(3, 3, 3, described ? 0 : 6) };
                    inner.Controls.Add(WithHelp(name, mod, dialog));
                    if (described)
                    {
                        inner.Controls.Add(new Label { Text = mod.Description, AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 0, 3, 6) });
                    }
                }
                group.Controls.Add(inner);
                flow.Controls.Add(group);
            }
            var close = new Button { Text = "Close", DialogResult = DialogResult.OK, AutoSize = true, Anchor = AnchorStyles.Right };
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(6) };
            bottom.Controls.Add(close);
            dialog.AcceptButton = close;
            dialog.CancelButton = close;
            flow.SizeChanged += (s, e) => FillWidth(flow);
            pane.Controls.Add(flow);
            dialog.Controls.Add(pane);
            dialog.Controls.Add(bottom);
            return dialog;
        }

        // The switch, followed by the warning sign (its text in the sign's own tooltip), the
        // crossed swords of conflicting mods, the trophy, and a "?" that shows the mod's help text
        // (for example the default keys).
        Control WithHelp(Control box, ModInfo mod, IWin32Window helpOwner = null)
        {
            var conflicts = catalog.ConflictsWith(mod.Key);
            if (!mod.Warning && conflicts.Count == 0 && string.IsNullOrEmpty(mod.Help) && string.IsNullOrEmpty(mod.Achievements)) { return box; }
            var line = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false, Margin = box.Margin };
            box.Margin = Padding.Empty;
            line.Controls.Add(box);
            // The signs and the "?" take the switch's height and centre their glyph: the warning sign
            // and the trophy come from a fallback font with taller lines, which made the line higher
            // than the switch and left a gap above the description.
            int height = box.GetPreferredSize(Size.Empty).Height;
            if (mod.Warning)
            {
                var warning = Sign(new Label { Text = WarningSign, ForeColor = Color.DarkGoldenrod, Cursor = Cursors.Help }, height);
                tips.SetToolTip(warning, mod.WarningText);
                line.Controls.Add(warning);
            }
            if (conflicts.Count > 0)
            {
                // Crossed swords: the mod cannot be selected together with the named ones (both
                // directions of ModInfo.Conflicts), shown before a conflict blocks a switch.
                var swords = Sign(new Label { Text = ConflictSign, ForeColor = Color.DimGray, Cursor = Cursors.Help, Font = new Font("Segoe UI Symbol", Font.Size) }, height);
                tips.SetToolTip(swords, "Not together with:\n" + string.Join("\n", conflicts.Select(c => c.Key.Name + ": " + c.Value)));
                line.Controls.Add(swords);
            }
            if (!string.IsNullOrEmpty(mod.Achievements))
            {
                // Trophy: red when the mod prevents or endangers achievements, orange when it may
                // prevent them under a condition, green when it helps to get them
                // (ModInfo.Achievements); the tooltip names them.
                Color tone = mod.Achievements.StartsWith(Helps, StringComparison.Ordinal) ? Color.ForestGreen
                    : mod.Achievements.StartsWith(MayPrevent, StringComparison.Ordinal) ? Color.DarkOrange : Color.Firebrick;
                var trophy = Sign(new Label { Text = TrophySign, ForeColor = tone, Cursor = Cursors.Help, Font = new Font("Segoe UI Symbol", Font.Size) }, height);
                tips.SetToolTip(trophy, mod.Achievements);
                line.Controls.Add(trophy);
            }
            if (!string.IsNullOrEmpty(mod.Help))
            {
                Button help = HelpButton(mod.Name, mod.Help, helpOwner);
                help.Height = height;
                line.Controls.Add(help);
            }
            return line;
        }

        // A sign after the name: its own width, the given height, the glyph centred.
        static Label Sign(Label label, int height)
        {
            Size size = label.GetPreferredSize(Size.Empty);
            label.AutoSize = false;
            label.Size = new Size(size.Width, height);
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.Margin = new Padding(0, 0, 3, 0);
            return label;
        }

        // A flat, transparent button with blue text instead of a link: the bare "?" was hard to hit;
        // the button's whole area reacts.
        internal Button HelpButton(string name, string text, IWin32Window helpOwner = null)
        {
            var help = new Button
            {
                Text = "?", AccessibleName = "Help for " + name, Size = new Size(26, 24), Margin = new Padding(0, 0, 3, 0),
                Padding = Padding.Empty, FlatStyle = FlatStyle.Flat, BackColor = Color.Transparent, UseVisualStyleBackColor = false,
                ForeColor = Color.FromArgb(0, 102, 204), Font = new Font(Font, FontStyle.Bold), Cursor = Cursors.Hand, TabStop = true,
            };
            help.FlatAppearance.BorderSize = 0;
            help.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 0, 102, 204);
            help.FlatAppearance.MouseDownBackColor = Color.FromArgb(80, 0, 102, 204);
            tips.SetToolTip(help, "Help");
            help.Click += (s, e) => MessageBox.Show(helpOwner ?? owner, text, name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return help;
        }

        // An on/off mod: the switch, its signs and "?", and its description below.
        void AddSwitch(FlowLayoutPanel inner, ModInfo mod)
        {
            bool described = !string.IsNullOrEmpty(mod.Description);
            var box = new ToggleSwitch
            {
                Text = mod.Name, Font = NameFont,
                // Without a description line the switch keeps the gap below itself.
                Tag = mod, Margin = new Padding(3, 3, 3, described ? 0 : 6),
            };
            box.CheckedChanged += (s, e) => changed();
            Boxes[mod.Key] = box;
            inner.Controls.Add(WithHelp(box, mod));
            if (described)
            {
                // The warning text is in the tooltip only.
                inner.Controls.Add(Description(mod.Description));
            }
        }

        // The grey line below a switch, aligned with its text.
        Label Description(string text) => new Label
        {
            Text = text,
            AutoSize = true, ForeColor = SystemColors.GrayText,
            Margin = new Padding(3 + ToggleSwitch.TextIndent(NameFont), 0, 3, 6),
        };

        void AddChoice(FlowLayoutPanel inner, ModInfo mod, IList<ModInfo> inCategory)
        {
            if (mod.MusicSource)
            {
                AddMusic(inner, mod, inCategory);
                return;
            }
            if (mod.SwitchWithList)
            {
                AddSwitchWithList(inner, mod);
                return;
            }
            if (mod.ThreeWay)
            {
                bool described = !string.IsNullOrEmpty(mod.Description);
                var sw = new ThreeWaySwitch(mod.Name, mod.Options) { Font = NameFont, Tag = mod, Margin = new Padding(3, 3, 3, described ? 0 : 6) };
                sw.SelectedIndexChanged += (s, e) => changed();
                Choices[mod.Key] = new Choice { Mod = mod, Control = sw, Get = () => sw.SelectedIndex, Set = i => sw.SelectedIndex = i, Block = b => sw.Blocked = b };
                inner.Controls.Add(WithHelp(sw, mod));
                if (described)
                {
                    inner.Controls.Add(new Label
                    {
                        Text = mod.Description,
                        AutoSize = true, ForeColor = SystemColors.GrayText,
                        Margin = new Padding(3 + ToggleSwitch.TextIndent(NameFont), 0, 3, 6),
                    });
                }
                return;
            }
            var row = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false, Margin = new Padding(0, 3, 3, 0) };
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = ChoiceWidth, Tag = mod, Margin = new Padding(3, 0, 6, 0) };
            foreach (var o in mod.Options) { combo.Items.Add(o.Label); }
            combo.SelectedIndex = 0;
            combo.SelectedIndexChanged += (s, e) => changed();
            var name = new Label { Text = mod.Name + (mod.Warning ? WarningMark : ""), Font = NameFont, AutoSize = true, Margin = new Padding(0, 3, 3, 0) };
            row.Controls.Add(combo);
            row.Controls.Add(name);
            var description = new Label
            {
                Text = mod.Description,
                AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3 + ChoiceWidth + 6, 0, 3, 6),
            };
            Choices[mod.Key] = new Choice { Mod = mod, Control = combo, Get = () => combo.SelectedIndex, Set = i => combo.SelectedIndex = i, Block = b => combo.Enabled = !b };
            inner.Controls.Add(row);
            inner.Controls.Add(description);
        }

        // Own radio music (ModInfo.MusicSource): its options are game music, own music shuffled, and own
        // music in order, shown as two switches like on/off mods: the mod (game or own music) and
        // Shuffle below it, usable while the first is on and keeping its state while it is off. Then
        // the mods usable only with it (ModInfo.OnlyWith, Uncle knows it all) and the music source.
        void AddMusic(FlowLayoutPanel inner, ModInfo mod, IList<ModInfo> inCategory)
        {
            int indent = ToggleSwitch.TextIndent(NameFont);
            int shuffleIndex = mod.Options.ToList().FindIndex(o => o.Value == "shuffle");
            int listIndex = mod.Options.ToList().FindIndex(o => o.Value == "list");
            // The switches carry no ModInfo tag: they are not on/off mods of their own.
            var sw = new ToggleSwitch { Text = mod.Name, Font = NameFont, Margin = new Padding(3, 3, 3, 0) };
            var shuffle = new ToggleSwitch { Text = "Shuffle", Font = NameFont, Checked = true, Enabled = false, Margin = new Padding(3, 3, 3, 0) };
            bool blocked = false;
            sw.CheckedChanged += (s, e) => { shuffle.Enabled = sw.Checked && !blocked; changed(); };
            shuffle.CheckedChanged += (s, e) => { if (sw.Checked) { changed(); } };
            Choices[mod.Key] = new Choice
            {
                Mod = mod, Control = sw,
                Get = () => !sw.Checked ? 0 : shuffle.Checked ? shuffleIndex : listIndex,
                Set = i => { if (i > 0) { shuffle.Checked = i == shuffleIndex; } sw.Checked = i > 0; },
                Block = b => { blocked = b; sw.Blocked = b; shuffle.Enabled = sw.Checked && !b; },
            };
            inner.Controls.Add(WithHelp(sw, mod));
            inner.Controls.Add(Description(mod.Description));
            inner.Controls.Add(shuffle);
            inner.Controls.Add(Description("On: a new random order; off: the order of the playlist or folder, going on where it stopped."));
            foreach (var with in inCategory.Where(m => m.OnlyWith == mod.Key)) { AddSwitch(inner, with); }
            MusicSource = new MusicSourcePanel(tips, indent);
            inner.Controls.Add(MusicSource);
        }

        // A switch plus a drop-down list (Fixed time of day): off = the game (option
        // 0), on = the option chosen in the list. The list holds options 1..n, is usable only while
        // the switch is on, and keeps its choice while the switch is off.
        void AddSwitchWithList(FlowLayoutPanel inner, ModInfo mod)
        {
            bool described = !string.IsNullOrEmpty(mod.Description);
            var row = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false, Margin = new Padding(3, 3, 3, described ? 0 : 6) };
            // The switch carries no ModInfo tag: it is not an on/off mod of its own.
            var sw = new ToggleSwitch { Text = mod.Name, Font = NameFont, AutoSize = true, Margin = new Padding(0, 3, 6, 0) };
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 80, Tag = mod, Margin = new Padding(0, 0, 3, 0), Enabled = false };
            foreach (var o in mod.Options.Skip(1)) { combo.Items.Add(o.Label); }
            // The mod's default option until the player picks another one.
            combo.SelectedIndex = Math.Max(0, mod.DefaultIndex - 1);
            bool blocked = false;
            sw.CheckedChanged += (s, e) => { combo.Enabled = sw.Checked && !blocked; changed(); };
            combo.SelectedIndexChanged += (s, e) => { if (sw.Checked) { changed(); } };
            row.Controls.Add(WithHelp(sw, mod));
            row.Controls.Add(combo);
            Choices[mod.Key] = new Choice
            {
                Mod = mod, Control = combo,
                Get = () => sw.Checked ? combo.SelectedIndex + 1 : 0,
                Set = i =>
                {
                    if (i > 0) { combo.SelectedIndex = i - 1; }
                    sw.Checked = i > 0;
                },
                Block = b => { blocked = b; sw.Enabled = !b; combo.Enabled = sw.Checked && !b; },
            };
            inner.Controls.Add(row);
            if (described)
            {
                inner.Controls.Add(new Label
                {
                    Text = mod.Description,
                    AutoSize = true, ForeColor = SystemColors.GrayText,
                    Margin = new Padding(3 + ToggleSwitch.TextIndent(NameFont), 0, 3, 6),
                });
            }
        }

        // Category boxes span the tab's width (room for a scroll bar is kept, so the width does not
        // jump when one appears); descriptions wrap inside them.
        static void FillWidth(FlowLayoutPanel flow)
        {
            int width = flow.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6;
            if (width < 200) { return; }
            flow.SuspendLayout();
            foreach (Control c in flow.Controls)
            {
                if (!(c is GroupBox group)) { continue; }
                group.MinimumSize = new Size(width, 0);
                group.MaximumSize = new Size(width, 0);
                foreach (Control inner in group.Controls)
                {
                    foreach (Control item in inner.Controls)
                    {
                        if (item is Label label) { label.MaximumSize = new Size(width - label.Margin.Left - group.Padding.Horizontal - 12, 0); }
                    }
                }
            }
            flow.ResumeLayout();
        }

        // An invisible 1 x 1 control that can hold the focus, at the top of a scrolling list
        // (BugsDialog). Not a button, so Enter still goes to the form's accept button.
        internal sealed class FocusAnchor : Control
        {
            internal FocusAnchor()
            {
                SetStyle(ControlStyles.Selectable, true);
                TabStop = true;
                Size = new Size(1, 1);
                Margin = Padding.Empty;
            }
        }
    }
}
