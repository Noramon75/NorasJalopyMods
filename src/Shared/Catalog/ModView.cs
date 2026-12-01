using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods
{
    // How the catalog is grouped for display: tabs in a fixed order (a tab without mods is left
    // out), in each tab one category per game entity, and per category its note and the keys a
    // "Select all" switches. Categories and the mods in them are in alphabetical order, except the
    // pinned mods, which come first with their category (Pre-compile: it is what to look for when
    // the game crashes). The app's mod tabs are built from it; the game's menus use the same.
    public sealed class ModView
    {
        public static readonly ModTab[] Order = { ModTab.Fix, ModTab.QualityOfLife, ModTab.Economy, ModTab.Cheats, ModTab.Graphics, ModTab.Sound };

        static readonly string[] Pinned = { ModKeys.PreCompile };

        // Notes shown at the top of a category, by tab and category.
        static readonly Dictionary<string, string> CategoryNotes = new Dictionary<string, string>
        {
            [NoteKey(ModTab.Cheats, "World")] = "The Weather switches choose which weather can occur when the game rolls the weather.",
        };

        static string NoteKey(ModTab tab, string category) => tab + "/" + category;

        static readonly StringComparer Alphabetical = StringComparer.OrdinalIgnoreCase;

        public ModView(ModCatalog catalog)
        {
            Tabs = new List<ModViewTab>();
            foreach (ModTab tab in Order)
            {
                var mods = catalog.Mods.Where(m => m.Tab == tab).ToList();
                if (mods.Count == 0) { continue; }
                var categories = new List<ModViewCategory>();
                var names = mods.Select(m => m.Category).Distinct()
                    .OrderBy(c => mods.Any(m => m.Category == c && IsPinned(m)) ? 0 : 1)
                    .ThenBy(c => c, Alphabetical);
                foreach (var name in names)
                {
                    var inCategory = mods.Where(m => m.Category == name)
                        .OrderBy(m => IsPinned(m) ? 0 : 1).ThenBy(m => m.Name, Alphabetical).ToList();
                    string note;
                    CategoryNotes.TryGetValue(NoteKey(tab, name), out note);
                    // On/off mods and three-way mods with an "on" option (Scrapyard parts: all slots), so a
                    // category with one of each gets a "Select all" too. Inverted switches and keep-one
                    // groups (Weather) are left out: "all on" means something else for them.
                    var keys = inCategory.Where(m => (!m.HasOptions || OnIndex(m) > 0) && !m.Inverted && m.KeepOne == null).Select(m => m.Key).ToList();
                    if (keys.Count <= 1) { keys = new List<string>(); }
                    categories.Add(new ModViewCategory(name, note, inCategory, keys));
                }
                Tabs.Add(new ModViewTab(tab, Title(tab), categories));
            }
        }

        static bool IsPinned(ModInfo mod) => Pinned.Contains(mod.Key, StringComparer.OrdinalIgnoreCase);

        public IList<ModViewTab> Tabs { get; }

        public static string Title(ModTab tab)
        {
            switch (tab)
            {
                case ModTab.Fix: return "Stability & Fix";
                case ModTab.QualityOfLife: return "QoL";
                case ModTab.Cheats: return "Cheat";
                default: return tab.ToString();
            }
        }

        // The index of a three-way mod's "on" option (its right position), -1 when it has none.
        public static int OnIndex(ModInfo mod) => mod.Options.ToList().FindIndex(o => o.Tone == SwitchTone.On);
    }

    public sealed class ModViewTab
    {
        public ModViewTab(ModTab tab, string title, IList<ModViewCategory> categories) { Tab = tab; Title = title; Categories = categories; }
        public ModTab Tab { get; }
        public string Title { get; }
        public IList<ModViewCategory> Categories { get; }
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
    }
}
