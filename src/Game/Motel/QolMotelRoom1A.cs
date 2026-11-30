using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Always room 1A.
    public static class QolMotelRoom1A
    {
        static bool? room1A;

        // Replaces Random.Range(0, roomKey.Length) for MotelLogic.roomNumber in the motel's start
        // coroutine (and the fallback in WakeUpInTown); index 0 is room 1A (Motel_Key_1_A).
        public static int Room(int min, int max)
        {
            if (room1A == null) { room1A = Settings.On(ModKeys.MotelRoom1A); }
            if (!room1A.Value) { return Random.Range(min, max); }
            Log(Level.Info, "Motel: room 1A");
            return 0;
        }
    }
}
