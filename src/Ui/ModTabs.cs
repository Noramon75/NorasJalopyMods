using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // The mod tabs of the main window, built from the catalog: one page per ModTab with mods (a tab
    // without mods is not shown), a group per category with its note and "Select all" (the group
    // Bugs: one switch "S.C.R.E.W. Bugs" for all fixes and a bug symbol that opens the list of
    // them by area), and per mod its control (switch, three-way switch, drop-down list, or switch
    // with list) with warning sign, trophy, "?", and description. The window keeps the selection
    // logic and reads the state of the controls through Boxes, AllBoxes, and Choices.
    internal sealed class ModTabs
    {
        const string MayPrevent = "May prevent: ";
        const string Helps = "Helps: ";
        const double ChoiceWidth = 150;

        // A page of the view: the tab, its title, and its content.
        internal sealed class Page
        {
            public ModTab Tab;
            public string Title;
            public FrameworkElement Content;
            // The groups of the tab without the scroll viewer, for a page that embeds them (Debug).
            public Panel Body;
        }

        // A mod with options: a drop-down list or a three-way switch (ThreeWaySwitch).
        internal sealed class Choice
        {
            public ModInfo Mod;
            public FrameworkElement Control;
            public Func<int> Get;
            public Action<int> Set;
            public Action<bool> Block;
            public int SelectedIndex { get { return Get(); } set { Set(value); } }
        }

        // The lock signs of the mods that a lock rule can lock, limit, or require (ModCatalog.MayLock), by key.
        internal readonly Dictionary<string, IconView> TrialSigns = new Dictionary<string, IconView>(StringComparer.OrdinalIgnoreCase);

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
        // The music source of Radio plays your own music (ModInfo.MusicSource), or null.
        internal MusicSourcePanel MusicSource;

        readonly Window owner;
        readonly ModCatalog catalog;
        readonly Action changed;
        readonly Action<List<string>> toggleAll;
        readonly Action<List<string>, int> setAll;

        // Shows the mods of the debug console build (ModInfo.DebugOnly).
        readonly bool debugBuild;

        // changed: a mod's control changed; toggleAll: a "Select all" was clicked (with its keys);
        // setAll: a three-way "Select all" was set to a position (with its keys); debugBuild: the
        // debug console build, which shows the mods marked ModInfo.DebugOnly.
        internal ModTabs(Window owner, ModCatalog catalog, Action changed, Action<List<string>> toggleAll, Action<List<string>, int> setAll, bool debugBuild)
        {
            this.debugBuild = debugBuild;
            this.owner = owner;
            this.catalog = catalog;
            this.changed = changed;
            this.toggleAll = toggleAll;
            this.setAll = setAll;
        }

        // The pages of the view (ModView); extraGroup gives a group to add at the end of a tab, or null.
        internal IEnumerable<Page> Build(Func<ModTab, FrameworkElement> extraGroup)
        {
            foreach (var viewTab in new ModView(catalog, debugBuild: debugBuild).Tabs)
            {
                var list = new StackPanel();
                foreach (var viewCategory in viewTab.Categories)
                {
                    var group = new GroupBox(viewCategory.Name);
                    var inner = group.Body;
                    var inCategory = viewCategory.Mods;
                    if (viewCategory.Note != null)
                    {
                        inner.Children.Add(Visuals.Text(viewCategory.Note, Visuals.BaseFontSize, brush: Visuals.GrayText, margin: new Thickness(3, 3, 3, 6)));
                    }
                    if (viewCategory.SelectAllKeys.Count > 0 && viewCategory.Mods.All(viewTab.IsSwitchless))
                    {
                        AddBugs(inner, viewCategory);
                        list.Children.Add(group);
                        continue;
                    }
                    if (viewCategory.ThreeWayAll)
                    {
                        var keys = viewCategory.SelectAllKeys.ToList();
                        var all3 = new ThreeWaySwitch("Select all", AllPositions, true) { Margin = new Thickness(3, 3, 3, 6), FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Left };
                        all3.Picked += (s, e) => setAll(keys, all3.SelectedIndex);
                        AllSwitches[all3] = keys;
                        inner.Children.Add(all3);
                    }
                    else if (viewCategory.SelectAllKeys.Count > 0)
                    {
                        var keys = viewCategory.SelectAllKeys.ToList();
                        // Bold, so it stands out from the mods.
                        var all = new ToggleSwitch { Text = "Select all", AutoCheck = false, Margin = new Thickness(3, 3, 3, 6), FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Left };
                        all.Click += (s, e) => toggleAll(keys);
                        AllBoxes[all] = keys;
                        inner.Children.Add(all);
                    }
                    foreach (var mod in inCategory)
                    {
                        // Shown below Radio plays your own music with its other controls (AddMusic).
                        if (mod.OnlyWith != null && catalog.Find(mod.OnlyWith).MusicSource) { continue; }
                        // A line before each keep-one group (Road, Weather).
                        if (viewCategory.StartsBlock(mod)) { inner.Children.Add(Visuals.Rule(new Thickness(3, 6, 3, 6))); }
                        string heading = viewCategory.GroupHeading(mod);
                        if (heading != null) { inner.Children.Add(Visuals.Text(heading, Visuals.SubHeaderFontSize, FontWeights.SemiBold, margin: new Thickness(3, 0, 3, 4))); }
                        if (mod.HasOptions)
                        {
                            AddChoice(inner, mod, inCategory);
                            continue;
                        }
                        AddSwitch(inner, mod);
                    }
                    list.Children.Add(group);
                }
                FrameworkElement extra = extraGroup(viewTab.Tab);
                if (extra != null) { list.Children.Add(extra); }
                yield return new Page { Tab = viewTab.Tab, Title = viewTab.Title, Content = Scrolling(list), Body = list };
            }
            // The mods the release build does not show still get their switch, outside every page,
            // so the window's rules switch them as they switch the shown ones (a lock rule's
            // requirements, ModInfo.OnlyWith) and the selection writes them.
            foreach (var mod in catalog.Mods.Where(m => m.DebugOnly && !debugBuild && !m.HasOptions)) { AddSwitch(new StackPanel(), mod); }
        }

        // A page that scrolls when its content is taller than the window.
        internal static FrameworkElement Scrolling(FrameworkElement content)
        {
            content.Margin = new Thickness(12, 10, 12, 10);
            return new ScrollViewer { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        }

        static ToggleSwitch NewSwitch(string text, FontWeight? weight = null) =>
            new ToggleSwitch { Text = text, FontWeight = weight ?? FontWeights.Normal, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };

        // The category Bugs: the one switch for all fixes (it is a "Select all" for the window's logic),
        // the bug symbol, and the description. Each fix keeps a switch that holds its state for the
        // window's logic but is not shown; the bug symbol opens the list of the fixes.
        void AddBugs(StackPanel inner, ModViewCategory category)
        {
            var keys = category.SelectAllKeys.ToList();
            var all = NewSwitch(ModView.BugsName, FontWeights.Bold);
            all.AutoCheck = false;
            all.Margin = new Thickness(0);
            all.Click += (s, e) => toggleAll(keys);
            AllBoxes[all] = keys;
            foreach (var mod in category.Mods)
            {
                var box = NewSwitch(mod.Name);
                box.Tag = mod;
                box.CheckedChanged += (s, e) => changed();
                Boxes[mod.Key] = box;
            }
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(3, 3, 3, 0) };
            line.Children.Add(all);
            if (keys.Count > 0 && catalog.MayLock(keys[0]))
            {
                // Lock sign of the whole bundle (Hard mode requires it), kept under the first fix's key:
                // the fixes go together, so one fix stands for all (UpdateTrialSigns).
                var sign = Visuals.Sign(Icons.Trial, Visuals.Red, null);
                sign.Visibility = Visibility.Collapsed;
                TrialSigns[keys[0]] = sign;
                line.Children.Add(sign);
            }
            var bugs = new Button { Content = new IconView(Icons.Bugs, Visuals.SignSize) { Foreground = Visuals.Blue }, Width = 26, Height = 24, Margin = new Thickness(6, 0, 3, 0), VerticalAlignment = VerticalAlignment.Center, Style = (Style)Application.Current.FindResource("BlueFlatButton") };
            AutomationProperties.SetName(bugs, "List of the bug fixes");
            Visuals.Tip(bugs, "List of the bug fixes");
            // Built when opened: the list only shows the catalog, its state is the switch's.
            bugs.Click += async (s, e) => await BugsDialog(category.Mods).Show<object>(owner);
            line.Children.Add(bugs);
            inner.Children.Add(line);
            inner.Children.Add(Visuals.Description(ModView.BugsDescription, SwitchBase.TextIndent));
        }

        // The list of the fixes, one box per area of the game (ModView.FixGroups) as the tabs show
        // their categories: each fix with its name, signs, "?", and description, without a switch.
        internal Dialog BugsDialog(IEnumerable<ModInfo> fixes)
        {
            var list = new StackPanel();
            foreach (var area in ModView.FixGroups(fixes))
            {
                var group = new GroupBox(ModView.GroupTitle(area.Key));
                foreach (var mod in area.Value)
                {
                    bool described = !string.IsNullOrEmpty(mod.Description);
                    var name = Visuals.Text(mod.Name, Visuals.NameFontSize, margin: new Thickness(3, 3, 3, described ? 0 : 6), wrap: false);
                    name.VerticalAlignment = VerticalAlignment.Center;
                    group.Body.Children.Add(WithHelp(name, mod));
                    if (described) { group.Body.Children.Add(Visuals.Description(mod.Description, 0)); }
                }
                list.Children.Add(group);
            }
            return new Dialog(ModView.BugsName, Icons.Bugs) { Content = list };
        }

        // The control, followed by the stopwatch of a mod Time trial locks or requires, the warning sign (its text in the sign's own tooltip), the
        // crossed swords of conflicting mods, the trophy, and a "?" that shows the mod's help text
        // (for example the default keys).
        FrameworkElement WithHelp(FrameworkElement box, ModInfo mod)
        {
            var conflicts = catalog.ConflictsWith(mod.Key, debugBuild);
            bool trial = catalog.MayLock(mod.Key);
            if (!mod.Warning && conflicts.Count == 0 && string.IsNullOrEmpty(mod.Help) && string.IsNullOrEmpty(mod.Achievements) && !trial) { return box; }
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = box.Margin };
            box.Margin = new Thickness(0);
            line.Children.Add(box);
            if (trial)
            {
                // Lock sign: a lock rule locks the mod off or keeps it on; set and shown by UpdateTrialSigns.
                var sign = Visuals.Sign(Icons.Trial, Visuals.Red, null);
                sign.Visibility = Visibility.Collapsed;
                TrialSigns[mod.Key] = sign;
                line.Children.Add(sign);
            }
            if (mod.Warning) { line.Children.Add(Visuals.Sign(Icons.Warning, Visuals.Warning, mod.WarningText)); }
            if (conflicts.Count > 0)
            {
                // Crossed swords: the mod cannot be selected together with the named ones (both
                // directions of ModInfo.Conflicts), shown before a conflict blocks a switch.
                line.Children.Add(Visuals.Sign(Icons.Conflict, Visuals.DimGray,
                    "Not together with:\n" + string.Join("\n", conflicts.Select(c => c.Key.Name + ": " + c.Value))));
            }
            if (!string.IsNullOrEmpty(mod.Achievements))
            {
                // Trophy: red when the mod prevents or endangers achievements, orange when it may
                // prevent them under a condition, green when it helps to get them
                // (ModInfo.Achievements); the tooltip names them.
                Brush tone = mod.Achievements.StartsWith(Helps, StringComparison.Ordinal) ? Visuals.ForestGreen
                    : mod.Achievements.StartsWith(MayPrevent, StringComparison.Ordinal) ? Visuals.Orange : Visuals.Red;
                line.Children.Add(Visuals.Sign(Icons.Trophy, tone, mod.Achievements));
            }
            if (!string.IsNullOrEmpty(mod.Help)) { line.Children.Add(HelpButton(mod.Name, mod.Help)); }
            return line;
        }

        // The blue "?" of a mod or one-time action: opens its help text.
        internal Button HelpButton(string name, string text)
        {
            var help = Visuals.HelpButton(name);
            help.Click += async (s, e) => await MessageBox.Show(owner, name, text);
            return help;
        }

        // An on/off mod: the switch, its signs and "?", and its description below.
        void AddSwitch(StackPanel inner, ModInfo mod)
        {
            bool described = !string.IsNullOrEmpty(mod.Description);
            // Without a description line the switch keeps the gap below itself.
            var box = NewSwitch(ModView.Label(mod));
            box.Tag = mod;
            box.Margin = new Thickness(3, 3, 3, described ? 0 : 6);
            box.CheckedChanged += (s, e) => changed();
            Boxes[mod.Key] = box;
            inner.Children.Add(WithHelp(box, mod));
            // The warning text is in the sign's tooltip only.
            if (described) { inner.Children.Add(Visuals.Description(mod.Description, SwitchBase.TextIndent)); }
        }

        void AddChoice(StackPanel inner, ModInfo mod, IList<ModInfo> inCategory)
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
            if (mod.SwitchPerOption)
            {
                AddOptionSwitches(inner, mod);
                return;
            }
            if (mod.ThreeWay)
            {
                bool described = !string.IsNullOrEmpty(mod.Description);
                var sw = new ThreeWaySwitch(mod.Name, mod.Options) { Tag = mod, Margin = new Thickness(3, 3, 3, described ? 0 : 6), HorizontalAlignment = HorizontalAlignment.Left };
                sw.SelectedIndexChanged += (s, e) => changed();
                Choices[mod.Key] = new Choice { Mod = mod, Control = sw, Get = () => sw.SelectedIndex, Set = i => sw.SelectedIndex = i, Block = b => sw.Blocked = b };
                inner.Children.Add(WithHelp(sw, mod));
                if (described) { inner.Children.Add(Visuals.Description(mod.Description, SwitchBase.TextIndent)); }
                return;
            }
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 3, 0) };
            var combo = new ComboBox { Width = ChoiceWidth, Tag = mod, Margin = new Thickness(3, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, ItemsSource = mod.Options.Select(o => o.Label).ToList() };
            combo.SelectedIndex = 0;
            combo.SelectionChanged += (s, e) => changed();
            var name = Visuals.Text(mod.Name, Visuals.NameFontSize, wrap: false);
            name.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(combo);
            row.Children.Add(name);
            if (mod.Warning) { var sign = Visuals.Sign(Icons.Warning, Visuals.Warning, mod.WarningText); sign.Margin = new Thickness(4, 0, 0, 0); row.Children.Add(sign); }
            Choices[mod.Key] = new Choice { Mod = mod, Control = combo, Get = () => combo.SelectedIndex, Set = i => combo.SelectedIndex = i, Block = b => combo.IsEnabled = !b };
            inner.Children.Add(row);
            inner.Children.Add(Visuals.Description(mod.Description, ChoiceWidth + 8));
        }

        // Radio plays your own music (ModInfo.MusicSource): its options are game music, own music shuffled, and own
        // music in order, shown as two switches like on/off mods: the mod (game or own music) and
        // Shuffle below it, usable while the first is on and keeping its state while it is off. Then
        // the mods usable only with it (ModInfo.OnlyWith, Uncle knows it all) and the music source.
        void AddMusic(StackPanel inner, ModInfo mod, IList<ModInfo> inCategory)
        {
            double indent = SwitchBase.TextIndent;
            int shuffleIndex = mod.Options.ToList().FindIndex(o => o.Value == "shuffle");
            int listIndex = mod.Options.ToList().FindIndex(o => o.Value == "list");
            // The switches carry no ModInfo tag: they are not on/off mods of their own.
            var sw = NewSwitch(mod.Name);
            sw.Margin = new Thickness(3, 3, 3, 0);
            var shuffle = NewSwitch("Shuffle");
            shuffle.Checked = true;
            shuffle.IsEnabled = false;
            shuffle.Margin = new Thickness(3, 3, 3, 0);
            bool blocked = false;
            sw.CheckedChanged += (s, e) => { shuffle.IsEnabled = sw.Checked && !blocked; changed(); };
            shuffle.CheckedChanged += (s, e) => { if (sw.Checked) { changed(); } };
            Choices[mod.Key] = new Choice
            {
                Mod = mod, Control = sw,
                Get = () => !sw.Checked ? 0 : shuffle.Checked ? shuffleIndex : listIndex,
                Set = i => { if (i > 0) { shuffle.Checked = i == shuffleIndex; } sw.Checked = i > 0; },
                Block = b => { blocked = b; sw.Blocked = b; shuffle.IsEnabled = sw.Checked && !b; },
            };
            inner.Children.Add(WithHelp(sw, mod));
            inner.Children.Add(Visuals.Description(mod.Description, indent));
            inner.Children.Add(shuffle);
            inner.Children.Add(Visuals.Description("On: a new random order; off: the order of the playlist or folder, going on where it stopped.", indent));
            foreach (var with in inCategory.Where(m => m.OnlyWith == mod.Key)) { AddSwitch(inner, with); }
            MusicSource = new MusicSourcePanel(indent);
            inner.Children.Add(MusicSource);
        }

        // A mod whose options after the game's are competing switches (ModInfo.SwitchPerOption: Hard
        // and Hard+): each option a switch with its own name, description, and "?"; switching one on
        // switches the others off, all off is the game. The lock and conflict signs follow the first
        // switch (they belong to the mod's key), the trophy follows each. The switches carry no
        // ModInfo tag: they are not on/off mods.
        void AddOptionSwitches(StackPanel inner, ModInfo mod)
        {
            var switches = new List<KeyValuePair<int, ToggleSwitch>>();
            var panel = new StackPanel();
            bool setting = false;
            for (int i = 1; i < mod.Options.Count; i++)
            {
                ModOption option = mod.Options[i];
                bool described = !string.IsNullOrEmpty(option.Description);
                var sw = NewSwitch(option.Label);
                sw.Margin = new Thickness(3, 3, 3, described ? 0 : 6);
                sw.CheckedChanged += (s, e) =>
                {
                    if (setting) { return; }
                    if (sw.Checked)
                    {
                        setting = true;
                        foreach (var other in switches) { if (other.Value != sw) { other.Value.Checked = false; } }
                        setting = false;
                    }
                    changed();
                };
                switches.Add(new KeyValuePair<int, ToggleSwitch>(i, sw));
                // The first switch carries the mod's key and so its lock and conflict signs; each its own "?".
                var shown = new ModInfo { Key = i == 1 ? mod.Key : mod.Key + "/" + option.Value, Name = option.Label, Help = option.Help, Achievements = mod.Achievements };
                panel.Children.Add(WithHelp(sw, shown));
                if (described) { panel.Children.Add(Visuals.Description(option.Description, SwitchBase.TextIndent)); }
            }
            Choices[mod.Key] = new Choice
            {
                Mod = mod, Control = panel,
                Get = () => switches.Where(e => e.Value.Checked).Select(e => e.Key).FirstOrDefault(),
                // Like the other controls, a change made from code reports itself once.
                Set = index =>
                {
                    int before = switches.Where(e => e.Value.Checked).Select(e => e.Key).FirstOrDefault();
                    setting = true;
                    foreach (var e in switches) { e.Value.Checked = e.Key == index; }
                    setting = false;
                    if (before != index) { changed(); }
                },
                Block = b => { foreach (var e in switches) { e.Value.Blocked = b; } },
            };
            inner.Children.Add(panel);
        }

        // A switch plus a drop-down list (Time of day fixed): off = the game (option
        // 0), on = the option chosen in the list. The list holds options 1..n, is usable only while
        // the switch is on, and keeps its choice while the switch is off.
        void AddSwitchWithList(StackPanel inner, ModInfo mod)
        {
            bool described = !string.IsNullOrEmpty(mod.Description);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(3, 3, 3, described ? 0 : 6) };
            // The switch carries no ModInfo tag: it is not an on/off mod of its own.
            var sw = NewSwitch(mod.Name);
            sw.Margin = new Thickness(0, 0, 8, 0);
            var combo = new ComboBox { Width = 100, Tag = mod, IsEnabled = false, VerticalAlignment = VerticalAlignment.Center, ItemsSource = mod.Options.Skip(1).Select(o => o.Label).ToList() };
            // The mod's default option until the player picks another one.
            combo.SelectedIndex = Math.Max(0, mod.DefaultIndex - 1);
            bool blocked = false;
            sw.CheckedChanged += (s, e) => { combo.IsEnabled = sw.Checked && !blocked; changed(); };
            combo.SelectionChanged += (s, e) => { if (sw.Checked) { changed(); } };
            row.Children.Add(WithHelp(sw, mod));
            row.Children.Add(combo);
            Choices[mod.Key] = new Choice
            {
                Mod = mod, Control = combo,
                Get = () => sw.Checked ? combo.SelectedIndex + 1 : 0,
                Set = i =>
                {
                    if (i > 0) { combo.SelectedIndex = i - 1; }
                    sw.Checked = i > 0;
                },
                Block = b => { blocked = b; sw.IsEnabled = !b; combo.IsEnabled = sw.Checked && !b; },
            };
            inner.Children.Add(row);
            if (described) { inner.Children.Add(Visuals.Description(mod.Description, SwitchBase.TextIndent)); }
        }
    }
}
