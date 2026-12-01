using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods
{
    // How the catalog is grouped for display: tabs in a fixed order (a tab without mods is left
    // out), the categories of each tab in catalog order, and per category its note and the keys a
    // "Select all" switches. The app's mod tabs are built from it; the game's menu uses the same.
    public sealed class ModView
    {
        public static readonly ModTab[] Order = { ModTab.QualityOfLife, ModTab.Economy, ModTab.Cheats, ModTab.Graphics };

        // Notes shown at the top of a category.
        static readonly Dictionary<string, string> CategoryNotes = new Dictionary<string, string>
        {
            ["Weather"] = "Choose which weather can occur when the game rolls the weather.",
        };

        public ModView(ModCatalog catalog)
        {
            Tabs = new List<ModViewTab>();
            foreach (ModTab tab in Order)
            {
                var mods = catalog.Mods.Where(m => m.Tab == tab).ToList();
                if (mods.Count == 0) { continue; }
                var categories = new List<ModViewCategory>();
                foreach (var name in mods.Select(m => m.Category).Distinct())
                {
                    var inCategory = mods.Where(m => m.Category == name).ToList();
                    string note;
                    CategoryNotes.TryGetValue(name, out note);
                    // On/off mods and three-way mods with an "on" option (Scrapyard parts: all slots), so a
                    // category like Parts with one of each gets a "Select all" too.
                    var keys = inCategory.Where(m => !m.HasOptions || OnIndex(m) > 0).Select(m => m.Key).ToList();
                    // No "Select all" where switches are inverted or one must stay on (Weather).
                    if (keys.Count <= 1 || inCategory.Any(m => m.Inverted || m.KeepOne != null)) { keys = new List<string>(); }
                    categories.Add(new ModViewCategory(name, note, inCategory, keys));
                }
                Tabs.Add(new ModViewTab(tab, Title(tab), categories));
            }
        }

        public IList<ModViewTab> Tabs { get; }

        public static string Title(ModTab tab) => tab == ModTab.QualityOfLife ? "Quality of Life" : tab == ModTab.Graphics ? "Graphics & Sound" : tab.ToString();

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
