using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NorasJalopyMods
{
    // What a row of the in-game mod menu holds: a category header, a mod's switch, the hour
    // slider of a switch with a list (Time of day fixed), which takes the row below its switch, or
    // the one switch of the fixes ("S.C.R.E.W. Bugs", ModViewTab.SelectAllKeys), right below their
    // header and instead of a row per fix.
    public enum ModMenuItemKind { Header, Mod, Slider, SelectAll }

    public sealed class ModMenuItem
    {
        public ModMenuItem(ModMenuItemKind kind, string header, ModInfo mod) { Kind = kind; Header = header; Mod = mod; }
        public ModMenuItemKind Kind { get; }
        // The category name of a header (upper case as shown), else null.
        public string Header { get; }
        // The mod of a switch or slider row, else null.
        public ModInfo Mod { get; }
        // Where the row sits, in rows from the top of its column (a header below other rows has
        // a gap above it, so this can be a fraction).
        public float Row { get; internal set; }
    }

    // The in-game mod menus without Unity (AutoPauseModMenu and AutoTitleModMenu build the
    // widgets): how an area of the shared view (ModView) is laid out in pages of columns, what each
    // row says, which rows are blocked and why (the app's rules and texts), and which value a click
    // applies.
    public static class AutoPauseModMenuRules
    {
        public const string On = "On";
        public const string Off = "Off";

        // The gap above a category header that does not start its column, in rows.
        public const float HeaderGap = 0.5f;

        // The tab's categories, each with a header, in columns of at most rows rows (a header below
        // other rows takes HeaderGap more) and pages of at most columns columns. A category starts
        // in a new column when it does not fit in the rest of the current one but fits in a whole
        // one; a category longer than a column goes on in the next one under its header again. A
        // switch and its slider stay together; without sliders (the title screen shows a list as a
        // drop-down in its row) a switch with a list takes one row.
        public static List<List<List<ModMenuItem>>> Pages(ModViewTab tab, int rows, int columns, bool sliders = true)
        {
            if (rows < 3 || columns < 1) { throw new ArgumentException("at least three rows and one column"); }
            var pages = new List<List<List<ModMenuItem>>>();
            List<List<ModMenuItem>> page = null;
            List<ModMenuItem> column = null;
            // The height the column's rows take so far, gaps included.
            float used = 0f;
            Action next = () =>
            {
                if (page == null || page.Count == columns) { page = new List<List<ModMenuItem>>(); pages.Add(page); }
                column = new List<ModMenuItem>();
                page.Add(column);
                used = 0f;
            };
            Action<ModMenuItem> add = item =>
            {
                if (item.Kind == ModMenuItemKind.Header && column.Count > 0) { used += HeaderGap; }
                item.Row = used;
                column.Add(item);
                used += 1f;
            };
            next();
            foreach (ModViewCategory category in tab.Categories)
            {
                // The fixes' category: only its one switch below its header. Switching a fix shows
                // nothing in the game, so the menu does not list them (the app does).
                int all = category.Mods.All(tab.IsSwitchless) ? 1 : 0;
                var units = all == 1 ? new List<List<ModMenuItem>>() : category.Mods.Select(m => Unit(m, sliders)).ToList();
                int need = 1 + all + units.Sum(u => u.Count);
                string header = category.Name.ToUpperInvariant();
                if (column.Count > 0 && used + HeaderGap + need > rows && need <= rows) { next(); }
                if (column.Count > 0 && used + HeaderGap + 1 + all + (units.Count > 0 ? units[0].Count : 0) > rows) { next(); }
                add(new ModMenuItem(ModMenuItemKind.Header, header, null));
                if (all == 1) { add(new ModMenuItem(ModMenuItemKind.SelectAll, null, null)); }
                foreach (var unit in units)
                {
                    if (used + unit.Count > rows)
                    {
                        next();
                        add(new ModMenuItem(ModMenuItemKind.Header, header, null));
                    }
                    foreach (ModMenuItem item in unit) { add(item); }
                }
            }
            return pages;
        }

        static List<ModMenuItem> Unit(ModInfo mod, bool sliders)
        {
            var unit = new List<ModMenuItem> { new ModMenuItem(ModMenuItemKind.Mod, null, mod) };
            if (mod.SwitchWithList && sliders) { unit.Add(new ModMenuItem(ModMenuItemKind.Slider, null, mod)); }
            return unit;
        }

        // The switch's state as shown after the name: On/Off (an inverted switch shows On while its
        // key is not set), a three-way switch's chosen option, a list's chosen option or Off.
        public static string Value(ModInfo mod, ModSettings settings)
        {
            if (!mod.HasOptions) { return settings.Selected.Contains(mod.Key) != mod.Inverted ? On : Off; }
            ModOption option = Chosen(mod, settings);
            if (mod.SwitchWithList && option == mod.Options[0]) { return Off; }
            return option.Label;
        }

        static ModOption Chosen(ModInfo mod, ModSettings settings)
        {
            string v = settings.Choice(mod);
            return mod.Options.FirstOrDefault(o => string.Equals(o.Value, v, StringComparison.OrdinalIgnoreCase)) ?? mod.Options[0];
        }

        // The mods.ini value a click on the switch applies: on/off flips the key; a three-way switch
        // moves to its next position (left, middle, right, left); a switch with a list goes to the
        // option at listIndex (1 = the first after the game's) when off and to the game's when on;
        // another list to its next option.
        public static string NextValue(ModInfo mod, ModSettings settings, int listIndex)
        {
            if (!mod.HasOptions) { return settings.Selected.Contains(mod.Key) ? "0" : "1"; }
            ModOption current = Chosen(mod, settings);
            if (mod.ThreeWay)
            {
                int position = (current.Position + 1) % 3;
                return mod.Options.First(o => o.Position == position).Value;
            }
            if (mod.SwitchWithList)
            {
                if (current != mod.Options[0]) { return mod.Options[0].Value; }
                return mod.Options[Math.Max(1, Math.Min(listIndex, mod.Options.Count - 1))].Value;
            }
            return mod.Options[(mod.Options.IndexOf(current) + 1) % mod.Options.Count].Value;
        }

        // The entries of a list's drop-down, one per option in the catalog's order: the game's
        // option of a switch with a list reads Off, as the row's value does.
        public static List<string> ListItems(ModInfo mod)
        {
            var items = new List<string>();
            for (int i = 0; i < mod.Options.Count; i++) { items.Add(i == 0 && mod.SwitchWithList ? Off : mod.Options[i].Label); }
            return items;
        }

        // The index of a list's chosen option, 0 when it is at the game's.
        public static int ListIndex(ModInfo mod, ModSettings settings)
        {
            return mod.HasOptions ? mod.Options.IndexOf(Chosen(mod, settings)) : 0;
        }

        public const string AppSetOnlyText = "Change it in the app.";

        // Why a click on the switch does nothing, as the app's tooltip says it, or null: a mod set in
        // the app only (ModInfo.AppSetOnly) never changes in the game; a mod another active mod
        // requires cannot be switched off; a mod at the game's behavior cannot be switched on while
        // a conflict or its keep-one group blocks it.
        public static string Blocked(ModCatalog catalog, ModInfo mod, ModSettings settings)
        {
            if (mod.AppSetOnly) { return AppSetOnlyText; }
            string required = catalog.RequiredBy(mod.Key, settings);
            if (required != null) { return "Cannot be switched off: " + required; }
            bool keySet = mod.HasOptions ? settings.IsActive(mod) : settings.Selected.Contains(mod.Key);
            if (keySet) { return null; }
            string reason = catalog.BlockReason(mod.Key, settings);
            if (reason == null) { return null; }
            return (mod.Inverted ? "Cannot be switched off: " : "Not possible because ") + reason;
        }

        // The mods that a click setting this value turns off (ModInfo.Rule): the locked mods that are
        // on and those at a value the rule does not allow, when the click switches the mod on or to
        // another level (Hard to Hard+); empty otherwise.
        public static List<ModInfo> TurnedOff(ModCatalog catalog, ModInfo mod, ModSettings settings, string value)
        {
            if (mod.Rule == null || !SwitchesOn(mod, value)) { return new List<ModInfo>(); }
            return catalog.LockedOn(mod.Key, settings, mod.HasOptions ? value : "1");
        }

        // Whether a click setting this value asks first: it switches the mod on (not from one level
        // to another) and that turns off locked mods that are on, turns on required ones, or its
        // rule always asks (ModCatalog.AsksOnSwitchOn).
        public static bool Asks(ModCatalog catalog, ModInfo mod, ModSettings settings, string value)
        {
            if (mod.Rule == null || settings.IsActive(mod) || !SwitchesOn(mod, value)) { return false; }
            return catalog.AsksOnSwitchOn(mod.Key, settings, mod.HasOptions ? value : "1");
        }

        static bool SwitchesOn(ModInfo mod, string value) =>
            mod.HasOptions ? !string.Equals(value, mod.Options[0].Value, StringComparison.OrdinalIgnoreCase) : value == "1";

        // The status line's question before such a click: a second click on the mod is the yes.
        public static string LockQuestion(ModInfo mod)
        {
            return ModCatalog.LockQuestion(mod) + " Click it again for yes.";
        }

        // Shown after the value when a change in the running game takes effect later than at once.
        public static string AppliesMarker(ModApplies applies)
        {
            switch (applies)
            {
                case ModApplies.NextScene: return "(next load)";
                case ModApplies.NextGeneration: return "(new places)";
                default: return null;
            }
        }

        // The same as a sentence, for the status line after a change.
        public static string AppliesText(ModApplies applies)
        {
            switch (applies)
            {
                case ModApplies.NextScene: return "Takes effect at the next load of the game or the title screen.";
                case ModApplies.NextGeneration: return "Takes effect for what the game generates from now on: routes, shops, wrecks, the scrapyard, the motel, the catalogue.";
                default: return "Active now.";
            }
        }

        // In the title screen no game scene runs: every change takes effect when the game loads
        // next (a new or continued game, or the next title screen for the title screen's mods).
        public static string TitleAppliesText(ModApplies applies)
        {
            return applies == ModApplies.NextGeneration
                ? "Takes effect when a game is started or continued, for what the game generates from then on."
                : "Takes effect when a game is started or continued.";
        }

        // A switch row: "Name (!) (achievement): Value" and, after it, when a change takes effect
        // if later than the menu's usual (pause menu: at once; title screen: at the next load), in
        // NGUI colour codes (the catalog's texts hold no square brackets).
        public static string RowText(ModInfo mod, ModSettings settings, bool titleScreen)
        {
            // A mod another active mod locks (ModInfo.Rule: Time trial, Hard mode) is struck through
            // (NGUI's [s] code); Blocked greys the row.
            ModInfo locker = ModCatalog.Current.LockedBy(mod.Key, settings);
            string text = locker != null ? "[s]" + mod.Name + "[/s]" : mod.Name;
            if (mod.Warning) { text += " [ffb000](!)[-]"; }
            if (mod.Achievements != null)
            {
                bool may = mod.Achievements.StartsWith("May", StringComparison.Ordinal);
                bool helps = mod.Achievements.StartsWith("Helps", StringComparison.Ordinal);
                text += helps ? " [70d070](achievement)[-]" : may ? " [ffa040](achievement)[-]" : " [ff7070](achievement)[-]";
            }
            text += ": " + Value(mod, settings);
            string marker = titleScreen && mod.Applies != ModApplies.NextGeneration ? null : AppliesMarker(mod.Applies);
            if (marker != null) { text += "  [a0a0a0]" + marker + "[-]"; }
            return text;
        }

        // Shown while the pointer is on the fixes' switch.
        public const string SelectAllDescription = "Switches all bug fixes on or off together; the app lists them.";

        // Shown after the fixes' switch was clicked: they take effect at different times.
        public const string BugsAppliesText = "Most fixes act at once, some at the next load or for new places.";

        // The fixes' switch: On when all of them are on, Off when none is, Partly otherwise (only
        // from a mods.ini edited by hand: the app and the menus switch them together).
        public static string SelectAllText(ModViewTab tab, ModSettings settings)
        {
            int on = tab.SelectAllKeys.Count(settings.Selected.Contains);
            return ModView.BugsName + ": " + (on == tab.SelectAllKeys.Count ? On : on == 0 ? Off : "Partly");
        }

        // The mods.ini value a click on "Select all" applies to its mods (ModSettings.With switches
        // them all through any of their keys): all off when all are on, else all on.
        public static string SelectAllNext(ModViewTab tab, ModSettings settings)
        {
            return tab.SelectAllKeys.All(settings.Selected.Contains) ? "0" : "1";
        }

        // An area's line on the overview: its title and how many of its mods differ from the game.
        public static string AreaText(ModViewTab tab, ModSettings settings)
        {
            var mods = tab.Categories.SelectMany(c => c.Mods).ToList();
            int active = mods.Count(settings.IsActive);
            return tab.Title + ": " + active.ToString(CultureInfo.InvariantCulture) + " of " + mods.Count.ToString(CultureInfo.InvariantCulture) + " active";
        }
    }
}
