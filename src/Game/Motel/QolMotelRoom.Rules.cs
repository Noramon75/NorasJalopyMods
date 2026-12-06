using System;

namespace NorasJalopyMods
{
    // Rules of QolMotelRoom, shared by the game side and the tests.
    internal static class QolMotelRoomRules
    {
        // The motel's rooms in the order of MotelLogic.roomKey (scene: Motel_Key_1_A …).
        internal static readonly string[] Rooms = { "1a", "1b", "2a", "2b", "2c" };

        // Index into the room arrays for a mods.ini value, or -1 for the game's random room
        // ("game", missing, or unknown).
        internal static int Index(string value)
        {
            if (string.IsNullOrEmpty(value)) { return -1; }
            for (int i = 0; i < Rooms.Length; i++)
            {
                if (string.Equals(Rooms[i], value.Trim(), StringComparison.OrdinalIgnoreCase)) { return i; }
            }
            return -1;
        }
    }
}
