using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core
{
    // The mod selection as stored in mods.ini (SettingsFormat), read by the game at its start.
    public sealed class ModSettings
    {
        public ModSettings(IEnumerable<string> selected, bool debugMessages)
        {
            Selected = new HashSet<string>(selected, StringComparer.OrdinalIgnoreCase);
            DebugMessages = debugMessages;
        }

        public HashSet<string> Selected { get; }
        public bool DebugMessages { get; }
        public bool AnyMod => Selected.Count > 0;

        public static ModSettings Load(string path, ModCatalog catalog)
        {
            if (!File.Exists(path)) { return new ModSettings(Enumerable.Empty<string>(), false); }
            var values = SettingsFormat.Parse(File.ReadAllLines(path));
            var selected = catalog.Mods.Where(m => SettingsFormat.IsOn(values, m.Key)).Select(m => m.Key);
            return new ModSettings(selected, SettingsFormat.IsOn(values, ModKeys.DebugMessages));
        }

        public string Format(ModCatalog catalog)
        {
            var sb = new StringBuilder();
            sb.Append("# Noras Jalopy Mods: mod settings, written by NorasJalopyMods.exe and read by the game at its start.\r\n");
            sb.Append("# 1 = on, 0 = off. Use the app to change them; it checks which mods can be combined.\r\n");
            sb.Append(ModKeys.Version).Append('=').Append(SettingsFormat.CurrentVersion).Append("\r\n");
            foreach (var m in catalog.Mods)
            {
                sb.Append(m.Key).Append('=').Append(Selected.Contains(m.Key) ? '1' : '0').Append("\r\n");
            }
            sb.Append(ModKeys.DebugMessages).Append('=').Append(DebugMessages ? '1' : '0').Append("\r\n");
            return sb.ToString();
        }

        public void Save(string path, ModCatalog catalog)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            FileUtil.WriteAtomic(path, Encoding.UTF8.GetBytes(Format(catalog)));
        }

        public bool SameAs(ModSettings other) => other != null && DebugMessages == other.DebugMessages && Selected.SetEquals(other.Selected);
    }
}
