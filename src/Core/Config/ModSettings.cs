using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core
{
    // The mod selection as stored in mods.ini (SettingsFormat), read by the game at its start.
    // An on/off mod is "Key=1/0"; a mod with options is "Key=<option value>", its first option
    // being the game's default (= mod off).
    public sealed class ModSettings
    {
        // selected: keys of on/off mods that are on; choices: option mods with a non-default value
        // (their keys count as selected too).
        public ModSettings(IEnumerable<string> selected, bool debugMessages, IDictionary<string, string> choices = null, bool hideWearMessages = false)
        {
            HideWearMessages = hideWearMessages;
            Choices = new Dictionary<string, string>(choices ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            Selected = new HashSet<string>(selected.Concat(Choices.Keys), StringComparer.OrdinalIgnoreCase);
            DebugMessages = debugMessages;
        }

        public HashSet<string> Selected { get; }
        public Dictionary<string, string> Choices { get; }
        public bool DebugMessages { get; }
        public bool HideWearMessages { get; }
        public bool AnyMod => Selected.Count > 0;

        public static ModSettings Load(string path, ModCatalog catalog)
        {
            if (!File.Exists(path)) { return new ModSettings(Enumerable.Empty<string>(), false); }
            var values = SettingsFormat.Parse(File.ReadAllLines(path));
            var selected = catalog.Mods.Where(m => !m.HasOptions && SettingsFormat.IsOn(values, m.Key)).Select(m => m.Key);
            var choices = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in catalog.Mods.Where(m => m.HasOptions))
            {
                string v;
                if (!values.TryGetValue(m.Key, out v)) { continue; }
                // Unknown values count as the default.
                var option = m.Options.Skip(1).FirstOrDefault(o => string.Equals(o.Value, v, StringComparison.OrdinalIgnoreCase));
                if (option != null) { choices[m.Key] = option.Value; }
            }
            return new ModSettings(selected, SettingsFormat.IsOn(values, ModKeys.DebugMessages), choices, SettingsFormat.IsOn(values, ModKeys.HideWearMessages));
        }

        // A mod differs from the game's behavior: an on/off mod whose key is set (for an inverted
        // switch that is the switch off), a mod with options at any option but the first. A switch
        // with a list (Fixed time of day) is one mod whatever hour is chosen.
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
        // off but leaves the patched DLL in place, and the Mini Laika must not show then.
        public bool AnyModActive(ModCatalog catalog) => catalog.Mods.Any(IsActive);

        // Start game shows a hint about the runtime crash (docs/game/menu.md) when mods are on but
        // Pre-compile game code is off.
        public bool NeedsPreCompileHint(ModCatalog catalog) => AnyModActive(catalog) && !Selected.Contains(ModKeys.PreCompile);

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
            sb.Append(ModKeys.HideWearMessages).Append('=').Append(HideWearMessages ? '1' : '0').Append("\r\n");
            sb.Append(ModKeys.CheatsActive).Append('=').Append(AnyCheat(catalog) ? '1' : '0').Append("\r\n");
            sb.Append(ModKeys.AnyModActive).Append('=').Append(AnyModActive(catalog) ? '1' : '0').Append("\r\n");
            return sb.ToString();
        }

        public void Save(string path, ModCatalog catalog)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            FileUtil.WriteAtomic(path, Encoding.UTF8.GetBytes(Format(catalog)));
        }

        public bool SameAs(ModSettings other) => other != null && DebugMessages == other.DebugMessages && HideWearMessages == other.HideWearMessages && Selected.SetEquals(other.Selected)
            && Choices.Count == other.Choices.Count && Choices.All(c => other.Choices.TryGetValue(c.Key, out var v) && string.Equals(v, c.Value, StringComparison.OrdinalIgnoreCase));
    }
}
