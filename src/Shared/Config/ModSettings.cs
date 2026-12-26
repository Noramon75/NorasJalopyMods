using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods
{
    // The mod selection as stored in mods.ini (SettingsFormat): written by the app at Apply and by
    // the game when a mod is switched while it runs, read by the game. Shared, so both write the
    // same file for the same selection.
    // An on/off mod is "Key=1/0"; a mod with options is "Key=<option value>", its first option
    // being the game's default (= mod off).
    public sealed class ModSettings
    {
        // selected: keys of on/off mods that are on; choices: option mods with a non-default value
        // (their keys count as selected too).
        public ModSettings(IEnumerable<string> selected, bool debugMessages, IDictionary<string, string> choices = null, bool moreDetails = false, bool timeTrialAllowAll = false, bool hardModeAllowAll = false)
        {
            TimeTrialAllowAll = timeTrialAllowAll;
            HardModeAllowAll = hardModeAllowAll;
            MoreDetails = moreDetails;
            Choices = new Dictionary<string, string>(choices ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            Selected = new HashSet<string>(selected.Concat(Choices.Keys), StringComparer.OrdinalIgnoreCase);
            DebugMessages = debugMessages;
        }

        public HashSet<string> Selected { get; }
        public Dictionary<string, string> Choices { get; }
        public bool DebugMessages { get; }
        public bool MoreDetails { get; }
        // The debug console build's option "Allow all mods in Time trial" (ModKeys.TimeTrialAllowAll):
        // ModInfo.Locks are lifted. Only that build reads and writes it (FromValues, Load: devOptions);
        // in every other settings object it is false.
        public bool TimeTrialAllowAll { get; }
        // The same for Hard mode (ModKeys.HardModeAllowAll): its lock rule is lifted.
        public bool HardModeAllowAll { get; }
        // Whether any lock rule is lifted; the debug messages do not lift them.
        public bool LocksLifted => TimeTrialAllowAll || HardModeAllowAll;
        // Whether the lock rule of this mod (ModInfo.Rule) is lifted by its debug option
        // (ModLockRule.LiftedBy; Time trial's option when the rule names none).
        public bool Lifted(ModInfo mod)
        {
            string option = mod.Rule != null ? mod.Rule.LiftedBy : null;
            return string.Equals(option, ModKeys.HardModeAllowAll, StringComparison.OrdinalIgnoreCase) ? HardModeAllowAll : TimeTrialAllowAll;
        }
        public bool AnyMod => Selected.Count > 0;

        // devOptions: the file is the debug console build's, so its dev-only keys count (FromValues).
        public static ModSettings Load(string path, ModCatalog catalog, bool devOptions = false)
        {
            if (!File.Exists(path)) { return new ModSettings(Enumerable.Empty<string>(), false); }
            return FromValues(SettingsFormat.Parse(File.ReadAllLines(path)), catalog, devOptions);
        }

        // The selection held by parsed mods.ini values (SettingsFormat.Parse). devOptions: the debug
        // console build reads the keys that exist only there (TimeTrialAllowAll, HardModeAllowAll); every other build
        // ignores them, whatever the file says.
        public static ModSettings FromValues(Dictionary<string, string> values, ModCatalog catalog, bool devOptions = false)
        {
            var selected = catalog.Mods.Where(m => !m.HasOptions && SettingsFormat.IsOn(values, m.Key)).Select(m => m.Key).ToList();
            // The fixes go together (ModCatalog.FixKeys): a file with only some of them on, from a
            // version that switched them one by one, counts as all on.
            if (selected.Any(catalog.IsBundledFix)) { selected = selected.Union(catalog.FixKeys, StringComparer.OrdinalIgnoreCase).ToList(); }
            var choices = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in catalog.Mods.Where(m => m.HasOptions))
            {
                string v;
                if (!values.TryGetValue(m.Key, out v)) { continue; }
                // Unknown values count as the default.
                var option = m.Options.Skip(1).FirstOrDefault(o => string.Equals(o.Value, v, StringComparison.OrdinalIgnoreCase));
                if (option != null) { choices[m.Key] = option.Value; }
            }
            return new ModSettings(selected, SettingsFormat.IsOn(values, ModKeys.DebugMessages), choices, SettingsFormat.IsOn(values, ModKeys.MoreDetails),
                devOptions && SettingsFormat.IsOn(values, ModKeys.TimeTrialAllowAll), devOptions && SettingsFormat.IsOn(values, ModKeys.HardModeAllowAll));
        }

        // This selection with one mod changed, checked by the catalog's rules as the app checks
        // them: value is "1", "on", or "true" (key set) or "0", "off", or "false" for an on/off mod
        // (the mods.ini key, so for an inverted switch "1" is the switch off), and an option value
        // for a mod with options ("0" and "off" also name its first option, the game's behavior).
        // Switching a mod on also switches on the mods it requires; a fix switches all fixes
        // (ModCatalog.FixKeys); switching it off also switches off the mods usable only with it.
        // Returns null and the new selection in result, or why the change is
        // refused (result null).
        public string With(ModCatalog catalog, string key, string value, out ModSettings result)
        {
            result = null;
            var mod = catalog.Find(key);
            if (mod == null) { return "unknown mod"; }
            if (catalog.IsBundledFix(mod.Key)) { return WithFixes(catalog, value, out result); }
            string v = (value ?? "").Trim();
            var selected = new HashSet<string>(Selected, StringComparer.OrdinalIgnoreCase);
            var choices = new Dictionary<string, string>(Choices, StringComparer.OrdinalIgnoreCase);
            selected.Remove(mod.Key);
            choices.Remove(mod.Key);
            bool active;
            string level = "1";
            if (mod.HasOptions)
            {
                var option = mod.Options.FirstOrDefault(o => string.Equals(o.Value, v, StringComparison.OrdinalIgnoreCase));
                if (option == null && (v == "0" || string.Equals(v, "off", StringComparison.OrdinalIgnoreCase))) { option = mod.Options[0]; }
                if (option == null) { return "unknown value " + v + " (one of " + string.Join(", ", mod.Options.Select(o => o.Value).ToArray()) + ")"; }
                active = option != mod.Options[0];
                level = option.Value;
                if (active) { choices[mod.Key] = option.Value; }
            }
            else
            {
                if (v == "1" || string.Equals(v, "on", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase)) { active = true; }
                else if (v == "0" || string.Equals(v, "off", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "false", StringComparison.OrdinalIgnoreCase)) { active = false; }
                else { return "unknown value " + v + " (1 or 0)"; }
                if (active) { selected.Add(mod.Key); }
            }
            var otherChoices = new Dictionary<string, string>(choices, StringComparer.OrdinalIgnoreCase);
            otherChoices.Remove(mod.Key);
            var others = new ModSettings(selected.Where(k => !string.Equals(k, mod.Key, StringComparison.OrdinalIgnoreCase)), DebugMessages, otherChoices, MoreDetails, TimeTrialAllowAll, HardModeAllowAll);
            if (active)
            {
                string blocked = catalog.BlockReason(mod.Key, others, mod.HasOptions ? level : null);
                if (blocked != null) { return blocked; }
                foreach (var r in mod.Requires) { selected.Add(r); }
                // The mods its lock rule requires; one with options goes to its default option.
                foreach (var r in catalog.LockRequiresOff(mod.Key, others, level))
                {
                    if (r.HasOptions) { choices[r.Key] = r.Options[r.DefaultIndex].Value; } else { selected.Add(r.Key); }
                }
                // A required fix brings all fixes (ModCatalog.FixKeys).
                if (selected.Any(catalog.IsBundledFix)) { selected.UnionWith(catalog.FixKeys); }
            }
            // A mod usable only with this one (ModInfo.OnlyWith) goes off with it.
            if (!active)
            {
                foreach (var with in catalog.Mods.Where(m => string.Equals(m.OnlyWith, mod.Key, StringComparison.OrdinalIgnoreCase)))
                {
                    selected.Remove(with.Key);
                    choices.Remove(with.Key);
                }
            }
            var changed = new ModSettings(selected, DebugMessages, choices, MoreDetails, TimeTrialAllowAll, HardModeAllowAll);
            if (!active)
            {
                string required = catalog.RequiredBy(mod.Key, changed);
                if (required != null) { return required; }
            }
            var violations = catalog.Violations(changed);
            if (violations.Count > 0) { return violations[0]; }
            result = changed;
            return null;
        }

        // As With, but a mod with a lock rule (ModInfo.Rule) switched on or to another level first
        // turns off the locked mods that are on and those at a value the rule does not allow (no
        // question is asked).
        public string WithLockedOff(ModCatalog catalog, string key, string value, out ModSettings result)
        {
            result = null;
            ModSettings current = this;
            var mod = catalog.Find(key);
            string level = mod != null && mod.HasOptions ? (value ?? "").Trim() : "1";
            if (mod != null && mod.HasOptions && (level == "0" || string.Equals(level, "off", StringComparison.OrdinalIgnoreCase))) { level = mod.Options[0].Value; }
            bool switchesOn = mod != null && (mod.HasOptions ? !string.Equals(level, mod.Options[0].Value, StringComparison.OrdinalIgnoreCase) : value == "1" || string.Equals((value ?? "").Trim(), "on", StringComparison.OrdinalIgnoreCase) || string.Equals((value ?? "").Trim(), "true", StringComparison.OrdinalIgnoreCase));
            var lockedOn = switchesOn ? catalog.LockedOn(key, this, level) : new List<ModInfo>();
            // The mod is taken out of the settings while the locked mods go off: one that the mod's
            // old level required (a part of Hard+ when going to Hard) is not held on by that level.
            if (lockedOn.Count > 0)
            {
                var selected = new HashSet<string>(Selected, StringComparer.OrdinalIgnoreCase);
                var choices = new Dictionary<string, string>(Choices, StringComparer.OrdinalIgnoreCase);
                selected.Remove(key);
                choices.Remove(key);
                current = new ModSettings(selected, DebugMessages, choices, MoreDetails, TimeTrialAllowAll, HardModeAllowAll);
            }
            foreach (var locked in lockedOn)
            {
                ModSettings next;
                // A mod with options goes to its first option by name: "0" can be a real option (the hour 0 of Time of day fixed).
                string refused = current.With(catalog, locked.Key, locked.HasOptions ? locked.Options[0].Value : "0", out next);
                if (refused != null) { return refused; }
                current = next;
            }
            return current.With(catalog, key, value, out result);
        }

        // Every fix on or off ("1"/"0" as for an on/off mod), checked by the catalog's rules.
        string WithFixes(ModCatalog catalog, string value, out ModSettings result)
        {
            result = null;
            string v = (value ?? "").Trim();
            bool active;
            if (v == "1" || string.Equals(v, "on", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase)) { active = true; }
            else if (v == "0" || string.Equals(v, "off", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "false", StringComparison.OrdinalIgnoreCase)) { active = false; }
            else { return "unknown value " + v + " (1 or 0)"; }
            var selected = new HashSet<string>(Selected, StringComparer.OrdinalIgnoreCase);
            foreach (string k in catalog.FixKeys) { selected.Remove(k); }
            if (active)
            {
                var others = new HashSet<string>(selected.Concat(Choices.Keys), StringComparer.OrdinalIgnoreCase);
                foreach (string k in catalog.FixKeys)
                {
                    string blocked = catalog.BlockReason(k, new ModSettings(others, DebugMessages, Choices, MoreDetails, TimeTrialAllowAll, HardModeAllowAll));
                    if (blocked != null) { return blocked; }
                }
                foreach (string k in catalog.FixKeys) { selected.Add(k); foreach (var r in catalog.Find(k).Requires) { selected.Add(r); } }
            }
            var changed = new ModSettings(selected, DebugMessages, Choices, MoreDetails, TimeTrialAllowAll, HardModeAllowAll);
            if (!active)
            {
                foreach (string k in catalog.FixKeys)
                {
                    string required = catalog.RequiredBy(k, changed);
                    if (required != null) { return required; }
                }
            }
            var violations = catalog.Violations(changed);
            if (violations.Count > 0) { return violations[0]; }
            result = changed;
            return null;
        }

        // A mod differs from the game's behavior: an on/off mod whose key is set (for an inverted
        // switch that is the switch off), a mod with options at any option but the first. A switch
        // with a list (Time of day fixed) is one mod whatever hour is chosen.
        public bool IsActive(ModInfo mod) => mod.HasOptions
            ? !string.Equals(Choice(mod), mod.Options[0].Value, StringComparison.OrdinalIgnoreCase)
            : Selected.Contains(mod.Key);

        // The chosen option value of a mod with options (its default when none is chosen).
        public string Choice(ModInfo mod)
        {
            string v;
            return Choices.TryGetValue(mod.Key, out v) ? v : mod.Options[0].Value;
        }

        // At least one mod of the tab Cheats differs from the game (written as CheatsActive, which
        // the game reads; Load ignores it because it follows from the mods).
        public bool AnyCheat(ModCatalog catalog) => catalog.Mods.Any(m => m.Tab == ModTab.Cheats && IsActive(m));

        // At least one mod differs from the game (written as AnyModActive): Reset writes all mods
        // off but leaves the patched DLL in place, and the boot sticker must not show then.
        public bool AnyModActive(ModCatalog catalog) => catalog.Mods.Any(IsActive);

        public string Format(ModCatalog catalog)
        {
            var sb = new StringBuilder();
            sb.Append("# Noras Jalopy Mods: mod settings, written by NorasJalopyMods.exe and read by the game at its start.\r\n");
            sb.Append("# 1 = on, 0 = off; mods with options name the option. Use the app to change them; it checks which mods can be combined.\r\n");
            sb.Append(ModKeys.Version).Append('=').Append(SettingsFormat.CurrentVersion).Append("\r\n");
            foreach (var m in catalog.Mods)
            {
                string value = m.HasOptions ? Choice(m) : Selected.Contains(m.Key) ? "1" : "0";
                sb.Append(m.Key).Append('=').Append(value).Append("\r\n");
            }
            sb.Append(ModKeys.DebugMessages).Append('=').Append(DebugMessages ? '1' : '0').Append("\r\n");
            sb.Append(ModKeys.MoreDetails).Append('=').Append(MoreDetails ? '1' : '0').Append("\r\n");
            if (TimeTrialAllowAll) { sb.Append(ModKeys.TimeTrialAllowAll).Append("=1\r\n"); }
            if (HardModeAllowAll) { sb.Append(ModKeys.HardModeAllowAll).Append("=1\r\n"); }
            sb.Append(ModKeys.CheatsActive).Append('=').Append(AnyCheat(catalog) ? '1' : '0').Append("\r\n");
            sb.Append(ModKeys.AnyModActive).Append('=').Append(AnyModActive(catalog) ? '1' : '0').Append("\r\n");
            return sb.ToString();
        }

        public void Save(string path, ModCatalog catalog)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            FileUtil.WriteAtomic(path, Encoding.UTF8.GetBytes(Format(catalog)));
        }

        public bool SameAs(ModSettings other) => other != null && DebugMessages == other.DebugMessages && MoreDetails == other.MoreDetails && TimeTrialAllowAll == other.TimeTrialAllowAll && HardModeAllowAll == other.HardModeAllowAll && Selected.SetEquals(other.Selected)
            && Choices.Count == other.Choices.Count && Choices.All(c => other.Choices.TryGetValue(c.Key, out var v) && string.Equals(v, c.Value, StringComparison.OrdinalIgnoreCase));
    }
}
