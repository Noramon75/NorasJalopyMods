using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods
{
    // How the catalog is grouped for display: tabs in a fixed order (a tab without mods is left
    // out), in each tab one category per game entity, and per category its note and the keys a
    // "Select all" switches; the fixes switched together (ModCatalog.FixKeys) are one category
    // "Bugs" whose one switch is "S.C.R.E.W. Bugs" and which lists them by area of the game
    // (FixGroups). Categories and the mods in them are in alphabetical order, except the pinned
    // mods, which come first with their category (Pre-compile: a setting for the whole game's
    // code), the keep-one groups (Road, Weather), which come last in their category, each as
    // a block of its own, and the mods usable only with another one (ModInfo.OnlyWith), which
    // follow that one. The app's mod tabs are built from it; the game's menus use the same.
    public sealed class ModView
    {
        public static readonly ModTab[] Order = { ModTab.BigMods, ModTab.Fix, ModTab.QualityOfLife, ModTab.Economy, ModTab.Cheats, ModTab.Graphics, ModTab.Sound };

        static readonly string[] Pinned = { ModKeys.PreCompile };

        // The fixes switched together (ModCatalog.FixKeys) form one category of their own, whatever
        // game entity each fixes. Switching a fix shows nothing in the game, so the category has a
        // single switch (BugsName) and lists the fixes by area (FixGroups, the app's bug list).
        public const string FixesCategory = "Bugs";

        // The fixes' one switch: the initials of the five areas in their order (FixGroup).
        public const string BugsName = "S.C.R.E.W. Bugs";

        public const string BugsDescription = "Fixes bugs of the game, all together. The bug symbol lists them by area: Save, Car, Remaining, Economy, World.";

        // The heading of an area in the bug list.
        public static string GroupTitle(FixGroup group)
        {
            switch (group)
            {
                case FixGroup.Save: return "Save, menus, and story";
                case FixGroup.Car: return "Car, driving, and parts";
                case FixGroup.Remaining: return "Remaining";
                case FixGroup.Economy: return "Economy, items, and motel";
                case FixGroup.World: return "World, routes, and borders";
                default: return group.ToString();
            }
        }

        // The fixes by area in the order S, C, R, E, W, each area's fixes alphabetical; an area
        // without a fix is left out.
        public static List<KeyValuePair<FixGroup, List<ModInfo>>> FixGroups(IEnumerable<ModInfo> fixes)
        {
            var list = fixes.ToList();
            var groups = new List<KeyValuePair<FixGroup, List<ModInfo>>>();
            foreach (FixGroup group in new[] { FixGroup.Save, FixGroup.Car, FixGroup.Remaining, FixGroup.Economy, FixGroup.World })
            {
                var inGroup = list.Where(m => m.Group == group).OrderBy(m => m.Name, Alphabetical).ToList();
                if (inGroup.Count > 0) { groups.Add(new KeyValuePair<FixGroup, List<ModInfo>>(group, inGroup)); }
            }
            return groups;
        }

        // Notes shown at the top of a category, by tab and category (none at present).
        static readonly Dictionary<string, string> CategoryNotes = new Dictionary<string, string>();

        static string NoteKey(ModTab tab, string category) => tab + "/" + category;

        static readonly StringComparer Alphabetical = StringComparer.OrdinalIgnoreCase;

        // inGame: the view of the in-game mod menus, without the mods set in the app only
        // (ModInfo.AppOnly). debugBuild: the debug console build, which also shows the mods marked
        // ModInfo.DebugOnly.
        public ModView(ModCatalog catalog, bool inGame = false, bool debugBuild = false)
        {
            Tabs = new List<ModViewTab>();
            foreach (ModTab tab in Order)
            {
                var mods = catalog.Mods.Where(m => m.Tab == tab && !(inGame && m.AppOnly) && (debugBuild || !m.DebugOnly)).ToList();
                if (mods.Count == 0) { continue; }
                var categories = new List<ModViewCategory>();
                // A mod usable only with another one of the tab (ModInfo.OnlyWith) is listed in that
                // one's category, right after it (FollowersAfter).
                Func<ModInfo, ModInfo> leader = m => m.OnlyWith == null ? null : mods.FirstOrDefault(o => string.Equals(o.Key, m.OnlyWith, StringComparison.OrdinalIgnoreCase));
                Func<ModInfo, string> categoryOf = m =>
                {
                    var with = leader(m);
                    if (with != null) { m = with; }
                    return catalog.IsBundledFix(m.Key) ? FixesCategory : m.Category;
                };
                var names = mods.Select(categoryOf).Distinct()
                    .OrderBy(c => mods.Any(m => categoryOf(m) == c && IsPinned(m)) ? 0 : 1)
                    .ThenBy(c => c, Alphabetical);
                foreach (var name in names)
                {
                    var inCategory = mods.Where(m => categoryOf(m) == name)
                        .OrderBy(m => IsPinned(m) ? 0 : 1).ThenBy(m => m.KeepOne == null ? "" : GroupName(m), Alphabetical)
                        .ThenBy(m => m.KeepOne == null ? 0 : m.Order).ThenBy(m => m.Name, Alphabetical).ToList();
                    inCategory = FollowersAfter(inCategory, leader);
                    string note;
                    CategoryNotes.TryGetValue(NoteKey(tab, name), out note);
                    // On/off mods and three-way mods with an "on" option (Scrapyard parts: all slots), so a
                    // category with one of each gets a "Select all" too. Inverted switches and keep-one
                    // groups (Weather, Road) are left out: "all on" means something else for them, and so
                    // are mods usable only with another one (ModInfo.OnlyWith).
                    var keys = inCategory.Where(m => (!m.HasOptions || OnIndex(m) > 0) && !m.Inverted && m.KeepOne == null && m.OnlyWith == null).Select(m => m.Key).ToList();
                    if (keys.Count <= 1) { keys = new List<string>(); }
                    categories.Add(new ModViewCategory(name, note, inCategory, keys));
                }
                // The fixes have no switch of their own; their category's "Select all" switches them.
                var fixes = catalog.FixKeys.Where(k => mods.Any(m => string.Equals(m.Key, k, StringComparison.OrdinalIgnoreCase))).ToList();
                Tabs.Add(new ModViewTab(tab, Title(tab), categories, fixes));
            }
        }

        static bool IsPinned(ModInfo mod) => Pinned.Contains(mod.Key, StringComparer.OrdinalIgnoreCase);

        // The sorted mods with each mod usable only with another one moved right after that one,
        // keeping their sorted order among themselves.
        static List<ModInfo> FollowersAfter(List<ModInfo> sorted, Func<ModInfo, ModInfo> leader)
        {
            var result = new List<ModInfo>();
            foreach (var m in sorted)
            {
                var with = leader(m);
                if (with != null && sorted.Contains(with)) { continue; }
                result.Add(m);
                result.AddRange(sorted.Where(f => leader(f) == m));
            }
            return result;
        }

        // A keep-one group's name: its switches' common name prefix ("Road: Good" gives "Road").
        public static string GroupName(ModInfo mod)
        {
            int colon = mod.Name.IndexOf(':');
            return colon > 0 ? mod.Name.Substring(0, colon) : mod.Name;
        }

        // The name of a switch in the app, where a keep-one group has a heading: without the group's
        // prefix ("Bad" for "Road: Bad"). The in-game menus show the full name.
        public static string Label(ModInfo mod)
        {
            if (mod.KeepOne == null) { return mod.Name; }
            string group = GroupName(mod);
            return mod.Name.Length > group.Length + 2 && mod.Name.StartsWith(group + ": ", StringComparison.Ordinal) ? mod.Name.Substring(group.Length + 2) : mod.Name;
        }

        public IList<ModViewTab> Tabs { get; }

        public static string Title(ModTab tab)
        {
            switch (tab)
            {
                case ModTab.BigMods: return "Big Mods";
                case ModTab.Fix: return "Stability & Fix";
                case ModTab.QualityOfLife: return "QoL";
                case ModTab.Cheats: return "Cheat";
                default: return tab.ToString();
            }
        }

        // The index of a three-way mod's "on" option (its right position), -1 when it has none.
        public static int OnIndex(ModInfo mod) => mod.Options.ToList().FindIndex(o => o.Tone == SwitchTone.On);

        // The index of a three-way mod's option at a position (0 left, 1 middle, 2 right), -1 when
        // it has none.
        public static int PositionIndex(ModInfo mod, int position) => mod.Options.ToList().FindIndex(o => o.Position == position);

        // The position a three-way "Select all" shows for the positions of its mods: left when all
        // are left, right when all are right, else the middle (all in the middle, or mixed).
        public static int SelectAllPosition(IEnumerable<int> positions)
        {
            var list = positions.ToList();
            if (list.Count > 0 && list.All(p => p == 0)) { return 0; }
            if (list.Count > 0 && list.All(p => p == 2)) { return 2; }
            return 1;
        }
    }

    public sealed class ModViewTab
    {
        public ModViewTab(ModTab tab, string title, IList<ModViewCategory> categories, IList<string> selectAllKeys)
        {
            Tab = tab; Title = title; Categories = categories; SelectAllKeys = selectAllKeys;
        }

        public ModTab Tab { get; }
        public string Title { get; }
        public IList<ModViewCategory> Categories { get; }
        // The mods without a switch of their own, which their category's "Select all" switches all
        // together (the fixes); empty when the tab has none.
        public IList<string> SelectAllKeys { get; }

        public bool IsSwitchless(ModInfo mod) => SelectAllKeys.Contains(mod.Key, StringComparer.OrdinalIgnoreCase);
    }

    public sealed class ModViewCategory
    {
        public ModViewCategory(string name, string note, IList<ModInfo> mods, IList<string> selectAllKeys)
        {
            Name = name; Note = note; Mods = mods; SelectAllKeys = selectAllKeys;
        }

        public string Name { get; }
        // Shown at the top of the category, or null.
        public string Note { get; }
        public IList<ModInfo> Mods { get; }
        // The keys a "Select all" switches; empty when the category has none.
        public IList<string> SelectAllKeys { get; }
        // Whether a separator line goes before the mod: it starts a keep-one group (Road, Weather)
        // and is not the category's first mod.
        public bool StartsBlock(ModInfo mod)
        {
            int i = Mods.IndexOf(mod);
            return i > 0 && mod.KeepOne != null && Mods[i - 1].KeepOne != mod.KeepOne;
        }
        // The heading of a keep-one group ("Road") for the mod that starts it, else null.
        public string GroupHeading(ModInfo mod)
        {
            int i = Mods.IndexOf(mod);
            return i >= 0 && mod.KeepOne != null && (i == 0 || Mods[i - 1].KeepOne != mod.KeepOne) ? ModView.GroupName(mod) : null;
        }
        // Every mod of the category is a three-way switch (Shop stock): its "Select all" has the
        // same three positions.
        public bool ThreeWayAll => SelectAllKeys.Count > 0 && Mods.All(m => m.ThreeWay);
    }
}
