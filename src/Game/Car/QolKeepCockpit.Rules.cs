using System.Collections.Generic;
using System.Text;

namespace NorasJalopyMods
{
    // Keep cockpit settings: the saved value. Engine-free so the app-side tests can check it.
    // One string in the game's save (ES2 key SaveKey): "name=1;name=0;…", 1 for an open window or a
    // flap (MirrorLogic) in its second position. Names: DriverWindow, PassengerWindow, and
    // MirrorPrefix plus the name of the flap's object ("WingMirror", "Mirror L Sunguard", …).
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

        static bool Valid(string name)
        {
            return !string.IsNullOrEmpty(name) && name.IndexOf(';') < 0 && name.IndexOf('=') < 0;
        }
    }
}
