using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // The keys of the Extra buttons actions, read once per game session at the first use from
    // %APPDATA%\NorasJalopyMods\keys.ini (KeyBindingsFormat; next to mods.ini). A missing or
    // unreadable file means the defaults of the action table.
    public static class HelperKeyBindings
    {
        static Dictionary<string, string[]> keys;

        public static string FilePath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName);
                return Path.Combine(dir, SettingsFormat.KeysFileName);
            }
        }

        // The two keys of an action ("" = none), or null for an unknown id.
        internal static string[] Of(string id)
        {
            Load();
            string[] slots;
            return keys.TryGetValue(id, out slots) ? slots : null;
        }

        // A copy of the keys in use, for the key page's working copy.
        internal static Dictionary<string, string[]> Current()
        {
            Load();
            return KeyBindingsFormat.Copy(keys);
        }

        // Writes keys.ini (Accept on the key page) and uses the new keys at once, so a change made in
        // the title or pause menu applies without a restart. Returns the ids that changed; throws
        // when the file cannot be written (the keys in use stay as they were).
        internal static List<string> Save(Dictionary<string, string[]> next)
        {
            Load();
            List<string> changed = KeyBindingsFormat.Changed(keys, next);
            string file = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, KeyBindingsFormat.Format(next));
            keys = KeyBindingsFormat.Copy(next);
            return changed;
        }

        // A hand-edited name that passes KeyBindingsFormat.IsValidKeyName but that Unity does not
        // know would make Input.GetKey throw in every control prefix, every frame; such a slot is
        // cleared once at load (the key page only writes names Unity accepts).
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void DropUnknownKeys(Dictionary<string, string[]> loaded)
        {
            foreach (KeyValuePair<string, string[]> pair in loaded)
            {
                for (int i = 0; i < pair.Value.Length; i++)
                {
                    string name = pair.Value[i];
                    if (string.IsNullOrEmpty(name)) { continue; }
                    try { Input.GetKey(name); }
                    catch (Exception) { Log(Level.Warn, "key bindings: unknown key '" + name + "' for " + pair.Key + " ignored"); pair.Value[i] = ""; }
                }
            }
        }

        static void Load()
        {
            if (keys != null) { return; }
            keys = KeyBindingsFormat.Defaults();
            string file = FilePath;
            try
            {
                if (File.Exists(file))
                {
                    keys = KeyBindingsFormat.Parse(File.ReadAllLines(file));
                    DropUnknownKeys(keys);
                    Log(Level.Info, "key bindings loaded from " + file);
                }
                else { Log(Level.Warn, "key bindings file missing: " + file + "; default keys"); }
            }
            catch (Exception e) { Log(Level.Error, "key bindings could not be read: " + e.Message + "; default keys"); }
        }
    }
}
