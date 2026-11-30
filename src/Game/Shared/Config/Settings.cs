using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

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

        static void Load()
        {
            if (values != null) { return; }
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string file = FilePath;
            try
            {
                if (File.Exists(file))
                {
                    values = SettingsFormat.Parse(File.ReadAllLines(file));
                    if (SettingsFormat.IsOn(values, ModKeys.DebugMessages)) { LogFile.Start(); }
                    Log("settings loaded from " + file + ", " + values.Count + " entries, game assembly " + typeof(Settings).Assembly.GetName().Version);
                }
                else { Log("settings file missing: " + file + "; all mods off"); }
            }
            catch (Exception e) { Log("settings could not be read: " + e.Message + "; all mods off"); }
        }

        // Writes to the game's output_log.txt (and the log file, see LogFile); outside Unity (tests)
        // the engine call fails and is ignored.
        public static void Log(string message)
        {
            try { UnityLog("[NorasJalopyMods] " + message); } catch { }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void UnityLog(string message) { UnityEngine.Debug.Log(message); }
    }
}
