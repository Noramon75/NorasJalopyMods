using System.Collections.Generic;
using System.Text;

namespace NorasJalopyMods
{
    // Cockpit settings are saved: the saved value. Engine-free so the app-side tests can check it.
    // One string in the game's save (ES2 key SaveKey): "name=1;name=0;…", 1 for an open window or a
    // flap (MirrorLogic) in its second position. Names: DriverWindow, PassengerWindow, and
    // MirrorPrefix plus the name of the flap's object, the parent of its MirrorLogic ("WingMirror",
    // "RV_Mirror_001", "L_Sunguard", "R_Sunguard"). The app's save editor reads and writes the same
    // string with Parse and WithState.
    internal static class QolKeepCockpitRules
    {
        internal const string SaveKey = "norasCockpit";
        internal const string DriverWindow = "window.driver";
        internal const string PassengerWindow = "window.passenger";
        internal const string MirrorPrefix = "mirror.";

        internal static string Format(IEnumerable<KeyValuePair<string, bool>> states)
        {
            var sb = new StringBuilder();
            foreach (var s in states)
            {
                if (!Valid(s.Key)) { continue; }
                if (sb.Length > 0) { sb.Append(';'); }
                sb.Append(s.Key).Append('=').Append(s.Value ? '1' : '0');
            }
            return sb.ToString();
        }

        // Entries that are not "name=0" or "name=1" are skipped; a repeated name keeps its last value.
        internal static Dictionary<string, bool> Parse(string value)
        {
            var states = new Dictionary<string, bool>();
            if (string.IsNullOrEmpty(value)) { return states; }
            foreach (string entry in value.Split(';'))
            {
                int eq = entry.LastIndexOf('=');
                if (eq <= 0) { continue; }
                string name = entry.Substring(0, eq), flag = entry.Substring(eq + 1);
                if (flag != "0" && flag != "1") { continue; }
                states[name] = flag == "1";
            }
            return states;
        }

        // The saved value with one state set, everything else as it is: entries the caller does not know,
        // their order, and entries that are not "name=0" or "name=1" stay unchanged. A name the value
        // does not hold yet is appended; a repeated name is set in every place (Parse keeps the last).
        internal static string WithState(string value, string name, bool state)
        {
            if (!Valid(name)) { throw new System.ArgumentException("Not a valid name: " + name, "name"); }
            string set = name + "=" + (state ? '1' : '0');
            var entries = new List<string>();
            bool found = false;
            if (!string.IsNullOrEmpty(value))
            {
                foreach (string entry in value.Split(';'))
                {
                    int eq = entry.LastIndexOf('=');
                    string flag = eq > 0 ? entry.Substring(eq + 1) : null;
                    if (eq > 0 && entry.Substring(0, eq) == name && (flag == "0" || flag == "1"))
                    {
                        entries.Add(set);
                        found = true;
                    }
                    else { entries.Add(entry); }
                }
            }
            if (!found) { entries.Add(set); }
            return string.Join(";", entries.ToArray());
        }

        static bool Valid(string name)
        {
            return !string.IsNullOrEmpty(name) && name.IndexOf(';') < 0 && name.IndexOf('=') < 0;
        }
    }
}
