using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NorasJalopyMods
{
    // The mod settings in the running game: "mod" and "mod list [filter]" list them (Mods gets
    // "mods [filter]"), "mod <key> [value]" shows or changes one through Settings.Apply (the same
    // rules and the same mods.ini as the app), "mod reload" reads mods.ini again. One line per mod with fixed fields, so that the output can be
    // read by a script as well as by eye.
    internal static class DevSettings
    {
        internal static string Mods(string[] a)
        {
            if (a.Length == 2 && a[1].ToLowerInvariant() == "reload")
            {
                Settings.Reload();
                int active = ModCatalog.Current.Mods.Count(m => Current(m) != Default(m));
                return "reloaded " + Settings.FilePath + ": " + active + " mods differ from the game";
            }
            string filter = a.Length > 1 ? string.Join(" ", a, 1, a.Length - 1) : null;
            var sb = new StringBuilder();
            int count = 0;
            foreach (ModInfo mod in ModCatalog.Current.Mods)
            {
                if (filter != null && !Matches(mod, filter)) { continue; }
                if (count++ > 0) { sb.Append('\n'); }
                sb.Append(Line(mod));
            }
            return count > 0 ? sb.ToString() : "no mod matches " + filter;
        }

        internal static string Mod(string[] a)
        {
            if (a.Length < 2 || a.Length > 3) { return DevHelp.Usage("mod"); }
            ModInfo mod = ModCatalog.Current.Find(a[1]);
            if (mod == null) { return "refused " + a[1] + ": unknown mod"; }
            if (a.Length == 2) { return Line(mod); }
            var before = ModCatalog.Current.Mods.Where(m => Current(m) != Default(m)).Select(m => m.Key).ToList();
            string refused = Settings.Apply(mod.Key, a[2]);
            if (refused != null) { return "refused " + mod.Key + ": " + refused; }
            var also = ModCatalog.Current.Mods.Where(m => m != mod && Current(m) != Default(m) && !before.Contains(m.Key)).Select(m => m.Key).ToArray();
            return "ok " + mod.Key + "=" + Current(mod) + " applies=" + Applies(mod) + (also.Length > 0 ? " also=" + string.Join(",", also) : "");
        }

        // mod hardreset [status|clear]: Hard mode's reset marker in the settings folder
        // (BigHardModeRules.MarkerFile), written as the app writes it when Apply switches Hard mode
        // on; BigHardMode.Reset acts on it at the next title screen.
        internal static string HardReset(string[] a)
        {
            if (a.Length > 3) { return DevHelp.Usage("mod"); }
            string file = SettingsFolder.File(BigHardModeRules.MarkerFile);
            string level = Settings.Value(ModKeys.HardMode);
            switch (a.Length > 2 ? a[2].ToLowerInvariant() : "")
            {
                case "":
                    System.IO.Directory.CreateDirectory(SettingsFolder.Path);
                    System.IO.File.WriteAllText(file, BigHardModeRules.FormatMarker(level));
                    return "hardreset pending HardMode=" + (level.Length > 0 ? level : "game")
                        + (BigHardMode.On ? ": the save is reset at the next title screen" : ": Hard mode is off, so the next title screen only removes the marker");
                case "status":
                    if (!System.IO.File.Exists(file)) { return "hardreset none"; }
                    return "hardreset " + (BigHardModeRules.ParseMarker(System.IO.File.ReadAllText(file)) ? "pending" : "invalid") + " " + file;
                case "clear":
                    if (!System.IO.File.Exists(file)) { return "hardreset none"; }
                    System.IO.File.Delete(file);
                    return "hardreset cleared";
                default: return DevHelp.Usage("mod");
            }
        }

        // key=value kind applies name
        static string Line(ModInfo mod)
        {
            return mod.Key + "=" + Current(mod) + " " + Kind(mod) + " " + Applies(mod) + " " + mod.Name;
        }

        // The value as mods.ini holds it: 1 or 0, or an option value (the first option, the game's
        // behavior, for a missing or unknown value).
        internal static string Current(ModInfo mod)
        {
            if (!mod.HasOptions) { return Settings.On(mod.Key) ? "1" : "0"; }
            string v = Settings.Value(mod.Key);
            ModOption option = mod.Options.FirstOrDefault(o => string.Equals(o.Value, v, StringComparison.OrdinalIgnoreCase));
            return (option ?? mod.Options[0]).Value;
        }

        static string Default(ModInfo mod)
        {
            return mod.HasOptions ? mod.Options[0].Value : "0";
        }

        // onoff, inverted (1 = the switch off, the game's behavior left out), threeway, list
        // (Time of day fixed: off is the first option).
        static string Kind(ModInfo mod)
        {
            if (mod.ThreeWay) { return "threeway"; }
            if (mod.HasOptions) { return "list"; }
            return mod.Inverted ? "inverted" : "onoff";
        }

        static string Applies(ModInfo mod)
        {
            switch (mod.Applies)
            {
                case ModApplies.NextScene: return "next-scene";
                case ModApplies.NextGeneration: return "next-generation";
                default: return "now";
            }
        }

        // The filter matches the key, the tab, the category, or the name, ignoring case.
        static bool Matches(ModInfo mod, string filter)
        {
            foreach (string text in new[] { mod.Key, ModView.Title(mod.Tab), mod.Category, mod.Name })
            {
                if (text != null && text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) { return true; }
            }
            return false;
        }
    }
}
