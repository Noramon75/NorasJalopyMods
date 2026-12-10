using System;
using System.Collections.Generic;

namespace NorasJalopyMods
{
    // mods.ini: one "Key=Value" per line, '#' starts a comment line, keys are case-insensitive.
    // Flags are on for "1" or "true"; a missing key is off. Shared by the app and the game side.
    internal static class SettingsFormat
    {
        public const string FileName = "mods.ini";
        // The subfolder of the settings folder that the debug console build (app and game) uses
        // for all its files, with the same file names, so test runs leave the player's files alone.
        public const string DebugFolderName = "debug";
        // Key bindings (KeyBindingsFormat), written by the game, next to mods.ini.
        public const string KeysFileName = "keys.ini";
        public const string FolderName = "NorasJalopyMods";
        // Log files of the game (one per game start while DebugMessages is on), below FolderName.
        public const string LogFolderName = "logs";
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
            SettingsMigration.Apply(values);
            return values;
        }

        // The value of a key, or null when it is missing.
        public static string Get(Dictionary<string, string> values, string key)
        {
            string v;
            return values.TryGetValue(key, out v) ? v : null;
        }

        public static bool IsOn(Dictionary<string, string> values, string key)
        {
            string v;
            return values.TryGetValue(key, out v) && (v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase));
        }
    }
}
