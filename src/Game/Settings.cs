using System;
using System.Collections.Generic;
using System.IO;

namespace NorasJalopyMods
{
    // Mod settings, read once per game session at the first hook call from
    // %APPDATA%\NorasJalopyMods\mods.ini (written by the app). Missing file or key = off.
    public static class Settings
    {
        static Dictionary<string, string> values;

        public static string FilePath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName);
                return Path.Combine(dir, SettingsFormat.FileName);
            }
        }

        public static bool On(string key)
        {
            Load();
            return SettingsFormat.IsOn(values, key);
        }

        // The value of a mod with options (lower case), or "" when it is missing.
        public static string Value(string key)
        {
            Load();
            return (SettingsFormat.Get(values, key) ?? "").ToLowerInvariant();
        }

        // Reads mods.ini once; ModLog calls it before its first line, so that the log levels are set.
        internal static void EnsureLoaded()
        {
            Load();
        }

        static void Load()
        {
            if (values != null) { return; }
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string file = FilePath;
            string problem = null;
            try
            {
                if (File.Exists(file)) { values = SettingsFormat.Parse(File.ReadAllLines(file)); }
                else { problem = "settings file missing: " + file + "; all mods off"; }
            }
            catch (Exception e) { problem = "settings could not be read: " + e.Message + "; all mods off"; }
            bool debug = SettingsFormat.IsOn(values, ModKeys.DebugMessages);
            ModLog.Configure(debug, debug && SettingsFormat.IsOn(values, ModKeys.MoreDetails));
            LogFile.Start(debug);
            if (problem != null) { ModLog.Log(Level.Warn, problem); }
            else { ModLog.Log(Level.Info, "settings loaded from " + file + ", " + values.Count + " entries, game assembly " + typeof(Settings).Assembly.GetName().Version); }
        }
    }
}
