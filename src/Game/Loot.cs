using UnityEngine;

namespace NorasJalopyMods
{
    // Motel: always room 1A, motel guests give money (always / game / never).
    public static class Motel
    {
        static bool? room1A;

        // Replaces Random.Range(0, roomKey.Length) for MotelLogic.roomNumber in the motel's start
        // coroutine (and the fallback in WakeUpInTown); index 0 is room 1A (Motel_Key_1_A).
        public static int Room(int min, int max)
        {
            if (room1A == null) { room1A = Settings.On(ModKeys.MotelRoom1A); }
            if (!room1A.Value) { return Random.Range(min, max); }
            Messages.Show(ModKeys.MotelRoom1A, "Motel: room 1A");
            return 0;
        }

        // Replaces Random.Range(0, 100) in MotelLogic.SetGuests, rolled for every other door: up to
        // 20 the guest is shady and slides cash under the door once, 21..75 angry, above silent.
        // "never" turns the shady guests silent (angry ones would raise the border search chance).
        public static int GuestRoll(int min, int max)
        {
            string mode = Settings.Value(ModKeys.MotelGuestMoney);
            if (mode == "always")
            {
                Messages.Show(ModKeys.MotelGuestMoney, "Motel guests: every guest gives money");
                return 0;
            }
            int roll = Random.Range(min, max);
            if (mode == "never" && roll <= 20)
            {
                Messages.Show(ModKeys.MotelGuestMoney, "Motel guests: no guest gives money");
                return 99;
            }
            return roll;
        }
    }

    // More parts at the scrapyard (all slots / half / game) and wrecks with all engine parts.
    public static class Loot
    {
        static bool? wreckParts;

        // Replaces Random.Range(2, 4) in ScrapYard.SpawnJunk (the number of parts). The game puts
        // each part on a free shelf slot and removes the slot, so at most one part per slot.
        public static int ScrapCount(int min, int max, ScrapYard yard)
        {
            string mode = Settings.Value(ModKeys.ScrapyardParts);
            int slots = yard != null && yard.spawnLocs != null ? yard.spawnLocs.Count : 0;
            int count = mode == "all" ? slots : mode == "half" ? slots / 2 : 0;
            if (count <= 0) { return Random.Range(min, max); }
            if (yard.spawnCatalogue != null && count > yard.spawnCatalogue.Count) { count = yard.spawnCatalogue.Count; }
            Messages.Show(ModKeys.ScrapyardParts, "Scrapyard: " + count + " parts on " + slots + " slots");
            return count;
        }

        static bool WreckParts
        {
            get
            {
                if (wreckParts == null) { wreckParts = Settings.On(ModKeys.WreckParts); }
                return wreckParts.Value;
            }
        }

        // Replaces Random.Range(0, 101) in the seven abandonCar.Spawn<Part> methods; the part is
        // spawned when the roll (plus a bonus for a worn own part) is above 75.
        public static int WreckRoll(int min, int max)
        {
            if (!WreckParts) { return Random.Range(min, max); }
            Messages.Show(ModKeys.WreckParts, "Wrecks: all engine parts");
            return max;
        }

        // The tyre roll in abandonCar.SpawnTyre: above 25 one tyre, above 60 two, 80 three, 90 four,
        // 95 five. 93 gives exactly four.
        public static int WreckTyres(int roll)
        {
            return WreckParts ? 93 : roll;
        }
    }
}
