using System;
using System.Collections.Generic;

namespace NorasJalopyMods
{
    // mods.ini: one "Key=Value" per line, '#' starts a comment line, keys are case-insensitive.
    // Flags are on for "1" or "true"; a missing key is off. Shared by the app and the game side.
    internal static class SettingsFormat
    {
        public const string FileName = "mods.ini";
        public const string FolderName = "NorasJalopyMods";
        public const int CurrentVersion = 1;

        public static Dictionary<string, string> Parse(IEnumerable<string> lines)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') { continue; }
                int eq = line.IndexOf('=');
                if (eq > 0) { values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim(); }
            }
            return values;
        }

        public static bool IsOn(Dictionary<string, string> values, string key)
        {
            string v;
            return values.TryGetValue(key, out v) && (v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase));
        }
    }
}
