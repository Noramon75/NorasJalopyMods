using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Motel room: the motel always assigns the chosen room.
    public static class QolMotelRoom
    {
        static readonly ModSwitch room = new ModSwitch(ModKeys.MotelRoom);

        // Replaces Random.Range(0, roomKey.Length) for MotelLogic.roomNumber in the motel's start
        // coroutine (and the fallback in WakeUpInTown); the index follows QolMotelRoomRules.Rooms.
        public static int Room(int min, int max)
        {
            int chosen = QolMotelRoomRules.Index(room.Value);
            if (chosen < min || chosen >= max) { return Random.Range(min, max); }
            Log(Level.Info, "Motel: room " + QolMotelRoomRules.Rooms[chosen].ToUpperInvariant());
            return chosen;
        }
    }
}
