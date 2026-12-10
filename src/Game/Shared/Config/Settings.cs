using System;
using System.Collections.Generic;
using System.IO;

namespace NorasJalopyMods
{
    // Mod settings from mods.ini in the settings folder (SettingsFolder; written by the app), read at the first
    // hook call of a game session and again by Reload; Apply changes one mod while the game runs
    // and writes the file as the app would. The file is never polled. Missing file or key = off.
    // After the values change, every ModSwitch reads its key again.
    public static class Settings
    {
        static Dictionary<string, string> values;

        public static string FilePath
        {
            get { return SettingsFolder.File(SettingsFormat.FileName); }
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

        // Only the debug console build reads the options that exist only there (ModKeys.TimeTrialAllowAll, ModKeys.HardModeAllowAll).
#if DEV_CONSOLE
        internal const bool DevBuild = true;
#else
        internal const bool DevBuild = false;
#endif

        // The selection as the app sees it (the in-game mod menu shows and checks it).
        public static ModSettings Current()
        {
            Load();
            return ModSettings.FromValues(values, ModCatalog.Current, DevBuild);
        }

        // Reads mods.ini once; ModLog calls it before its first line, so that the log levels are set.
        internal static void EnsureLoaded()
        {
            Load();
        }

        // Reads mods.ini again (for example after the app changed it while the game runs).
        public static void Reload()
        {
            values = null;
            Load();
            ModSwitch.ResetAll();
        }

        // Sets one mod (ModSettings.With: same values, same rules as the app), writes mods.ini, and
        // takes the new values over. Returns null, or why the change is refused (nothing written).
        public static string Apply(string key, string value)
        {
            return Apply(key, value, false);
        }

        // As Apply, but first turns off the mods the changed one locks (ModSettings.WithLockedOff).
        public static string ApplyWithLockedOff(string key, string value)
        {
            return Apply(key, value, true);
        }

        static string Apply(string key, string value, bool lockedOff)
        {
            Load();
            ModCatalog catalog = ModCatalog.Current;
            ModSettings changed;
            ModSettings current = ModSettings.FromValues(values, catalog, DevBuild);
            string refused = lockedOff ? current.WithLockedOff(catalog, key, value, out changed) : current.With(catalog, key, value, out changed);
            if (refused != null) { return refused; }
            string text = changed.Format(catalog);
            try { changed.Save(FilePath, catalog); }
            catch (Exception e) { return "mods.ini could not be written: " + e.Message; }
            values = SettingsFormat.Parse(text.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries));
            ModSwitch.ResetAll();
            ModLog.Log(Level.Info, "settings: " + catalog.Find(key).Key + "=" + Value(key) + " written to " + FilePath);
            return null;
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
            // A mod whose lock rule the game enforces (Hard mode): the mods it locks count as off and
            // the ones it requires as on, also in a hand-edited mods.ini (ModCatalog.Enforce).
            List<string> enforced = ModCatalog.Current.Enforce(values, DevBuild);
            if (enforced.Count > 0) { ModLog.Log(Level.Warn, "settings: lock rules applied to " + string.Join(", ", enforced.ToArray())); }
        }
    }
}
