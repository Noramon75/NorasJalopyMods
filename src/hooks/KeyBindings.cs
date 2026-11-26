using UnityEngine;

namespace JalopyMod
{
    // Key bindings of the Extra buttons actions: two keys per action (like the game's own page),
    // stored in Unity's PlayerPrefs under "JalopyMod.Key.<action>.<slot>", so the game's own
    // save files stay untouched. Keys are Unity key names as in KeyNames ("space", "left shift").
    public static class KeyBindings
    {
        public static readonly string[] Actions = new string[] {
            "Handbrake", "HazardLights", "Horn", "Ignition", "Wipers", "Lights", "Radio", "Run" };
        public static readonly string[] Labels = new string[] {
            "Handbrake", "Hazard lights", "Horn", "Ignition", "Wipers", "Lights", "Radio", "Run" };
        static readonly string[] Defaults = new string[] {
            "space", "f", "h", "j", "k", "l", "r", "left shift" };

        static string[] keys;   // [2 * action + slot]

        static string Pref(int action, int slot) { return "JalopyMod.Key." + Actions[action] + "." + slot; }

        static void Load()
        {
            if (keys != null) { return; }
            keys = new string[Actions.Length * 2];
            for (int i = 0; i < Actions.Length; i++)
            {
                keys[2 * i] = Valid(PlayerPrefs.GetString(Pref(i, 0), Defaults[i]), Defaults[i]);
                keys[2 * i + 1] = Valid(PlayerPrefs.GetString(Pref(i, 1), ""), "");
            }
        }

        static string Valid(string key, string fallback) { return key == "" || KeyNames.IsKnown(key) ? key : fallback; }

        public static int IndexOf(string action)
        {
            for (int i = 0; i < Actions.Length; i++) { if (Actions[i] == action) { return i; } }
            return -1;
        }

        public static string Get(int action, int slot) { Load(); return keys[2 * action + slot]; }

        public static void Set(int action, int slot, string key)
        {
            Load();
            keys[2 * action + slot] = key;
            PlayerPrefs.SetString(Pref(action, slot), key);
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < Actions.Length; i++) { Set(i, 0, Defaults[i]); Set(i, 1, ""); }
        }

        public static bool Down(string action) { return Check(action, 0); }
        public static bool Held(string action) { return Check(action, 1); }
        public static bool Released(string action) { return Check(action, 2); }

        // mode 0: went down this frame, 1: held, 2: released this frame; either key counts.
        static bool Check(string action, int mode)
        {
            int i = IndexOf(action);
            if (i < 0) { return false; }
            return Key(Get(i, 0), mode) || Key(Get(i, 1), mode);
        }

        static bool Key(string key, int mode)
        {
            if (key == null || key == "") { return false; }
            if (mode == 0) { return Input.GetKeyDown(key); }
            if (mode == 1) { return Input.GetKey(key); }
            return Input.GetKeyUp(key);
        }
    }
}
