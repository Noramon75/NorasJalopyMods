using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core
{
    // The cockpit states of Cockpit settings are saved as the save editor shows them: one switch per entry
    // of the mod's string (QolKeepCockpitRules, shared with the mod). Entries the editor does not know
    // stay in the string as they are and are not listed.
    public static class SaveCockpit
    {
        public const string Key = QolKeepCockpitRules.SaveKey;

        public sealed class Entry
        {
            internal Entry(string name, string label, string note) { Name = name; Label = label; Note = note; }

            // The name in the string ("window.driver", "mirror.WingMirror").
            public string Name { get; }
            public string Label { get; }
            public string Note { get; }
            public bool On { get; internal set; }
        }

        const string WindowNote = "On: the window is open after loading. Off: it is closed, as the game always starts it.";
        const string FlapNote = "On: the second position, the one a click on it switches to. Off: the first position, where the game always starts it.";

        // The entries in display order: the windows, then the flaps of the car.
        static readonly string[][] Known =
        {
            new[] { QolKeepCockpitRules.DriverWindow, "Driver's window open", WindowNote },
            new[] { QolKeepCockpitRules.PassengerWindow, "Passenger's window open", WindowNote },
            new[] { QolKeepCockpitRules.MirrorPrefix + "WingMirror", "Wing mirror: second position", FlapNote },
            new[] { QolKeepCockpitRules.MirrorPrefix + "RV_Mirror_001", "Rear-view mirror: second position", FlapNote },
            new[] { QolKeepCockpitRules.MirrorPrefix + "L_Sunguard", "Left sun visor: second position", FlapNote },
            new[] { QolKeepCockpitRules.MirrorPrefix + "R_Sunguard", "Right sun visor: second position", FlapNote },
        };

        // True for a name the editor lists and changes.
        public static bool IsKnown(string name) => Known.Any(k => k[0] == name);

        // The known entries the save's string holds, in display order; empty when the save has no
        // such string.
        public static IList<Entry> Entries(SaveGame save)
        {
            var list = new List<Entry>();
            Es2Record record = save.Get(Key);
            if (record == null || !record.IsSingle || record.Type != Es2ValueType.String) { return list; }
            Dictionary<string, bool> states = QolKeepCockpitRules.Parse(record.AsString());
            foreach (string[] k in Known)
            {
                if (states.TryGetValue(k[0], out bool on)) { list.Add(new Entry(k[0], k[1], k[2]) { On = on }); }
            }
            return list;
        }

        // Sets one known state and writes the string back in the mod's format with all other entries
        // as they were. Throws ArgumentException when the name is not a known entry or the save's
        // value is not a string.
        public static void Set(SaveGame save, string name, bool on)
        {
            if (!IsKnown(name)) { throw new System.ArgumentException("\"" + name + "\" is not a cockpit state the editor knows."); }
            Es2Record record = save.Get(Key);
            if (record == null || !record.IsSingle || record.Type != Es2ValueType.String)
            {
                throw new System.ArgumentException("The cockpit settings are not stored as a string; they are left as they are.");
            }
            save.Set(Key, record.With(QolKeepCockpitRules.WithState(record.AsString(), name, on)));
        }
    }
}
