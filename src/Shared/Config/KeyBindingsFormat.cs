using System;
using System.Collections.Generic;
using System.Text;

namespace NorasJalopyMods
{
    // When an action acts: on foot, in the driver's seat (always), in the driver's
    // seat with driving mode off, or with driving mode on (RigidbodyController.driving). Any is for
    // the game's own keys that work in every mode; no mod action uses it.
    internal enum KeyMode { OnFoot, InCar, DrivingOff, DrivingOn, Any }

    // An action of the Extra buttons mod. Built is false for an action whose function does not exist
    // yet; it stays in the table (and in keys.ini) but takes part in no conflict.
    internal sealed class KeyAction
    {
        public readonly string Id;
        public readonly string Name;
        public readonly KeyMode Mode;
        public readonly string DefaultKey;
        public readonly bool Built;

        public KeyAction(string id, string name, KeyMode mode, string defaultKey, bool built)
        {
            Id = id; Name = name; Mode = mode; DefaultKey = defaultKey; Built = built;
        }
    }

    // A key action of the game itself (default key), used only to warn about clashes.
    internal sealed class GameKey
    {
        public readonly string Name;
        public readonly KeyMode Mode;
        public readonly string Key;

        public GameKey(string name, KeyMode mode, string key) { Name = name; Mode = mode; Key = key; }
    }

    // The same key bound to two actions that can act at the same time. Second is the name of a mod
    // action or of a game action.
    internal sealed class KeyConflict
    {
        public readonly string Key;
        public readonly string First;
        public readonly string Second;

        public KeyConflict(string key, string first, string second) { Key = key; First = first; Second = second; }
    }

    // keys.ini: "Id=key1,key2" per action (Unity key names such as "left shift", "space", "f1";
    // the second key may be empty), '#' starts a comment line. Unknown ids and invalid lines are
    // ignored, an id that is missing takes its default. Shared by the app (tests, later the page)
    // and the game side, which reads it at the first use and, with the key page, writes it.
    internal static class KeyBindingsFormat
    {
        public const int Slots = 2;

        // Order = order on the page. Defaults and modes: in the car, always:
        // the controls that make sense in any driving mode; driving mode off: getting in, starting, and
        // the pick-ups; driving mode on has no actions of its own. No default key is shared.
        public static readonly KeyAction[] Actions =
        {
            new KeyAction("Run", "Run", KeyMode.OnFoot, "left shift", true),
            // Belongs to the mod Torch; the key page shows it only while that mod is on.
            new KeyAction("Torch", "Torch", KeyMode.OnFoot, "f", true),

            new KeyAction("Handbrake", "Handbrake / driving mode", KeyMode.InCar, "space", true),
            new KeyAction("Radio", "Radio", KeyMode.InCar, "r", true),
            new KeyAction("DriverWindow", "Driver's window", KeyMode.InCar, "t", true),
            // In driving mode it only closes the door (QolExtraButtons.DriverDoor).
            new KeyAction("DriverDoor", "Driver's door", KeyMode.InCar, "g", true),
            new KeyAction("Lights", "Lights", KeyMode.InCar, "l", true),
            // The game has no turn signals; these blink one side's lamps like the hazard lights.
            new KeyAction("IndicatorLeft", "Left indicator", KeyMode.InCar, "y", true),
            new KeyAction("IndicatorRight", "Right indicator", KeyMode.InCar, "x", true),
            new KeyAction("HazardLights", "Hazard lights", KeyMode.InCar, "f", true),
            new KeyAction("Horn", "Horn", KeyMode.InCar, "h", true),
            new KeyAction("Wipers", "Wipers", KeyMode.InCar, "j", true),
            new KeyAction("WiperSpray", "Wiper spray", KeyMode.InCar, "u", true),

            new KeyAction("InsertKey", "Insert the key", KeyMode.DrivingOff, "k", true),
            new KeyAction("Ignition", "Ignition", KeyMode.DrivingOff, "i", true),
            new KeyAction("GetOut", "Get out", KeyMode.DrivingOff, "e", true),
            new KeyAction("TravelBook", "Travel book", KeyMode.DrivingOff, "m", true),
            new KeyAction("Manual", "Laika manual", KeyMode.DrivingOff, "z", true),
            new KeyAction("Passport", "Passport", KeyMode.DrivingOff, "p", true),
            new KeyAction("Wallet", "Wallet", KeyMode.DrivingOff, "c", true),
        };

        // Keyboard defaults of the game's key page (mainMenu.ResetKeyInputToDefault, design note); mouse
        // buttons are left out, the mod cannot bind them. The player can rebind these in the game, so
        // this is only a warning for the defaults.
        public static readonly GameKey[] GameKeys =
        {
            new GameKey("Walk forward", KeyMode.OnFoot, "w"),
            new GameKey("Walk backward", KeyMode.OnFoot, "s"),
            new GameKey("Strafe left", KeyMode.OnFoot, "a"),
            new GameKey("Strafe right", KeyMode.OnFoot, "d"),
            new GameKey("Jump", KeyMode.OnFoot, "space"),
            new GameKey("Crouch", KeyMode.OnFoot, "left ctrl"),
            new GameKey("Accelerate", KeyMode.DrivingOn, "w"),
            new GameKey("Brake / reverse", KeyMode.DrivingOn, "s"),
            new GameKey("Steer left", KeyMode.DrivingOn, "a"),
            new GameKey("Steer right", KeyMode.DrivingOn, "d"),
            new GameKey("Turn page", KeyMode.Any, "q"),
            new GameKey("Item 1", KeyMode.Any, "1"),
            new GameKey("Item 2", KeyMode.Any, "2"),
            new GameKey("Item 3", KeyMode.Any, "3"),
        };

        // The mod's pages on the game's key binding page: page 2 and page 3 of
        // "KEYS n/3", three columns each, header and action ids top down. Page 3's third column is
        // the conflict list, so it has a header and no actions. The pause menu has room for six rows
        // per column, the title menu for ten; no column may have more than six. Driving mode on has
        // no actions and no column.
        public const int MaxRows = 6;

        public static readonly string[][] PageHeaders =
        {
            new[] { "On foot", "In the car", "In the car (cont.)" },
            new[] { "Driving mode off", "Driving mode off (cont.)", "Conflicts" },
        };

        public static readonly string[][][] PageColumns =
        {
            new[]
            {
                new[] { "Run", "Torch" },
                new[] { "Handbrake", "Radio", "DriverWindow", "Lights", "IndicatorLeft", "IndicatorRight" },
                new[] { "HazardLights", "Horn", "Wipers", "WiperSpray", "DriverDoor" },
            },
            new[]
            {
                new[] { "InsertKey", "Ignition", "GetOut", "TravelBook", "Manual" },
                new[] { "Passport", "Wallet" },
                new string[0],
            },
        };

        public static KeyAction Find(string id)
        {
            foreach (KeyAction a in Actions)
            {
                if (string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase)) { return a; }
            }
            return null;
        }

        // Every action id with its two keys (the defaults).
        public static Dictionary<string, string[]> Defaults()
        {
            var keys = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyAction a in Actions) { keys[a.Id] = new[] { a.DefaultKey, "" }; }
            return keys;
        }

        // A deep copy, so the key page can edit a working copy and drop it on Back.
        public static Dictionary<string, string[]> Copy(Dictionary<string, string[]> keys)
        {
            var copy = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, string[]> pair in keys) { copy[pair.Key] = (string[])pair.Value.Clone(); }
            return copy;
        }

        // Ids of the actions whose keys differ between two sets, in table order (for the save log).
        public static List<string> Changed(Dictionary<string, string[]> before, Dictionary<string, string[]> after)
        {
            var result = new List<string>();
            foreach (KeyAction a in Actions)
            {
                string[] x, y;
                before.TryGetValue(a.Id, out x);
                after.TryGetValue(a.Id, out y);
                for (int i = 0; i < Slots; i++)
                {
                    string kx = x != null && i < x.Length ? x[i] ?? "" : "";
                    string ky = y != null && i < y.Length ? y[i] ?? "" : "";
                    if (kx != ky) { result.Add(a.Id); break; }
                }
            }
            return result;
        }

        // A Unity key name as the file holds it: lower case, no comma (the separator), no edge spaces.
        public static bool IsValidKeyName(string key)
        {
            if (key == null || key.Length == 0 || key.Length > 20 || key != key.Trim()) { return false; }
            foreach (char c in key)
            {
                if (c < ' ' || c == ',' || char.IsUpper(c)) { return false; }
            }
            return true;
        }

        // All actions, from the file where it has them (an empty value unbinds), otherwise the defaults.
        public static Dictionary<string, string[]> Parse(IEnumerable<string> lines)
        {
            Dictionary<string, string[]> keys = Defaults();
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') { continue; }
                int eq = line.IndexOf('=');
                if (eq <= 0) { continue; }
                KeyAction action = Find(line.Substring(0, eq).Trim());
                if (action == null) { continue; }
                string[] parts = line.Substring(eq + 1).Split(',');
                if (parts.Length > Slots) { continue; }
                var slots = new string[Slots];
                bool valid = true;
                for (int i = 0; i < Slots; i++)
                {
                    slots[i] = i < parts.Length ? parts[i].Trim().ToLowerInvariant() : "";
                    if (slots[i].Length > 0 && !IsValidKeyName(slots[i])) { valid = false; }
                }
                if (valid) { keys[action.Id] = slots; }
            }
            return keys;
        }

        public static string Format(Dictionary<string, string[]> keys)
        {
            var sb = new StringBuilder();
            sb.Append("# Noras Jalopy Mods key bindings: Id=key1,key2 (Unity key names)\r\n");
            foreach (KeyAction a in Actions)
            {
                string[] slots;
                if (!keys.TryGetValue(a.Id, out slots)) { slots = new[] { a.DefaultKey, "" }; }
                sb.Append(a.Id).Append('=').Append(slots[0]).Append(',').Append(slots.Length > 1 ? slots[1] : "").Append("\r\n");
            }
            return sb.ToString();
        }

        // Whether two modes can act at the same time: a mode with itself, the car (always) with both
        // driving modes, and Any with everything; driving mode off and on never together, and on
        // foot never with the car modes.
        public static bool Overlap(KeyMode a, KeyMode b)
        {
            if (a == KeyMode.Any || b == KeyMode.Any || a == b) { return true; }
            if (a == KeyMode.InCar) { return b == KeyMode.DrivingOff || b == KeyMode.DrivingOn; }
            if (b == KeyMode.InCar) { return a == KeyMode.DrivingOff || a == KeyMode.DrivingOn; }
            return false;
        }

        // Every key used by two actions that act at the same time, among the built mod actions and
        // against the game's keys. One entry per pair and key.
        public static List<KeyConflict> Conflicts(Dictionary<string, string[]> keys)
        {
            return Conflicts(keys, GameKeys);
        }

        // The game's slots in assignedInputStrings (two per action): walk 0-7 (forward, backward,
        // strafe left, strafe right; on foot), drive 8-15 (accelerate, brake, steer left, steer right;
        // driving on), interact 16/17, drop 18/19, zoom 20/21, items 22-27 (item 1 to 3), crouch 28/29
        // (on foot). Interact, drop, zoom and the items work in every mode. Jump is not in the array
        // and stays at its default. Mouse names are not keyboard keys and are skipped.
        internal static readonly string[] SlotNames =
        {
            "Walk forward", "Walk backward", "Strafe left", "Strafe right",
            "Accelerate", "Brake / reverse", "Steer left", "Steer right",
            "Interact", "Drop item", "Zoom", "Item 1", "Item 2", "Item 3", "Crouch",
        };

        static KeyMode SlotMode(int action)
        {
            if (action < 4 || action == 14) { return KeyMode.OnFoot; }
            return action < 8 ? KeyMode.DrivingOn : KeyMode.Any;
        }

        // The game's keys as the game holds them now (a drop key rebound to
        // the Wallet's C was not flagged because only the defaults were compared).
        public static GameKey[] GameKeysFrom(string[] assigned)
        {
            var list = new List<GameKey>();
            list.Add(new GameKey("Jump", KeyMode.OnFoot, "space"));
            for (int i = 0; i < assigned.Length && i / 2 < SlotNames.Length; i++)
            {
                string k = assigned[i] == null ? "" : assigned[i].Trim().ToLowerInvariant();
                if (k.Length == 0 || k.StartsWith("mouse")) { continue; }
                list.Add(new GameKey(SlotNames[i / 2], SlotMode(i / 2), k));
            }
            return list.ToArray();
        }

        public static List<KeyConflict> Conflicts(Dictionary<string, string[]> keys, string[] gameAssigned)
        {
            return Conflicts(keys, gameAssigned == null ? GameKeys : GameKeysFrom(gameAssigned));
        }

        static List<KeyConflict> Conflicts(Dictionary<string, string[]> keys, GameKey[] gameKeys)
        {
            var result = new List<KeyConflict>();
            for (int i = 0; i < Actions.Length; i++)
            {
                KeyAction a = Actions[i];
                if (!a.Built) { continue; }
                foreach (string key in Distinct(keys, a))
                {
                    for (int j = i + 1; j < Actions.Length; j++)
                    {
                        KeyAction b = Actions[j];
                        if (b.Built && Overlap(a.Mode, b.Mode) && Array.IndexOf(Distinct(keys, b), key) >= 0)
                        {
                            result.Add(new KeyConflict(key, a.Name, b.Name));
                        }
                    }
                    foreach (GameKey g in gameKeys)
                    {
                        if (g.Key == key && Overlap(a.Mode, g.Mode)) { result.Add(new KeyConflict(key, a.Name, g.Name)); }
                    }
                }
            }
            return result;
        }

        static string[] Distinct(Dictionary<string, string[]> keys, KeyAction action)
        {
            string[] slots;
            if (!keys.TryGetValue(action.Id, out slots)) { return new string[0]; }
            var list = new List<string>();
            foreach (string s in slots)
            {
                if (s != null && s.Length > 0 && !list.Contains(s)) { list.Add(s); }
            }
            return list.ToArray();
        }
    }
}
