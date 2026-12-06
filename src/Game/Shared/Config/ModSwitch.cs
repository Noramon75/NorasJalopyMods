using System.Collections.Generic;

namespace NorasJalopyMods
{
    // A mod's switch: its mods.ini key, read through Settings on first use and kept until Settings
    // drops all switches (Settings.Reload, Settings.Apply). A mod declares it once,
    //   static readonly ModSwitch on = new ModSwitch(ModKeys.X);
    // and reads on.On or on.Value where it acts; it needs no reload code of its own. Hooks run many
    // times per frame, so the value is cached instead of looked up in the settings each time.
    public sealed class ModSwitch
    {
        static readonly List<ModSwitch> all = new List<ModSwitch>();

        readonly string key;
        bool loaded;
        bool on;
        string value;

        public ModSwitch(string key)
        {
            this.key = key;
            lock (all) { all.Add(this); }
        }

        public string Key { get { return key; } }

        // The key is "1" or "true".
        public bool On
        {
            get
            {
                if (!loaded) { Load(); }
                return on;
            }
        }

        // The value of a mod with options (lower case), or "" when the key is missing.
        public string Value
        {
            get
            {
                if (!loaded) { Load(); }
                return value;
            }
        }

        void Load()
        {
            on = Settings.On(key);
            value = Settings.Value(key);
            loaded = true;
        }

        // Called by Settings after the values changed; every switch reads its key again on next use.
        internal static void ResetAll()
        {
            lock (all)
            {
                foreach (ModSwitch s in all) { s.loaded = false; }
            }
        }
    }
}
