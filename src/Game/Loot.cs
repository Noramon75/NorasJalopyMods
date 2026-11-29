using System.Collections.Generic;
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
        // With the mod the slots that are not on a shelf board are removed first: 52 of the 60
        // SpawnNodes lie on two board heights (26 each); the other 8 sit lower or off the shelves,
        // and their parts ended on the floor or in mid-air (user screenshots, 2026-11-28).
        public static int ScrapCount(int min, int max, ScrapYard yard)
        {
            string mode = Settings.Value(ModKeys.ScrapyardParts);
            if ((mode != "all" && mode != "half") || yard == null || yard.spawnLocs == null) { return Random.Range(min, max); }
            int removed = KeepShelfSlots(yard.spawnLocs);
            int slots = yard.spawnLocs.Count;
            int count = mode == "all" ? slots : slots / 2;
            if (yard.spawnCatalogue != null && count > yard.spawnCatalogue.Count) { count = yard.spawnCatalogue.Count; }
            if (count <= 0) { return Random.Range(min, max); }
            Messages.Show(ModKeys.ScrapyardParts, "Scrapyard: " + count + " parts on " + slots + " shelf slots (" + removed + " other slots skipped)");
            return count;
        }

        // A slot is on a shelf board when at least MinPerBoard other slots share its height.
        const float BoardTolerance = 0.1f;
        const int MinPerBoard = 10;

        static int KeepShelfSlots(List<Transform> slots)
        {
            var heights = new List<float>();
            foreach (Transform t in slots) { heights.Add((object)t == null ? float.NaN : t.position.y); }
            int removed = 0;
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                int same = 0;
                for (int j = 0; j < heights.Count; j++)
                {
                    if (j != i && Mathf.Abs(heights[j] - heights[i]) <= BoardTolerance) { same++; }
                }
                if (same < MinPerBoard) { slots.RemoveAt(i); removed++; }
            }
            return removed;
        }

        // Replaces Random.Range(0, 8) in ScrapYard.DefineLockSystem, the roll that breaks one part
        // of the gate at the scrapyard entrance (fuel tank, battery, engine, carburettor). With
        // Scrapyard gate always works the roll matches no case, and the four parts get just what
        // one opening needs (user, 2026-11-28): condition 1, 1 litre fuel, 10 % charge (GateOpen
        // uses 1 fuel and 10 charge). The gate has no water tank.
        public static int GateLock(int min, int max, ScrapYard yard)
        {
            if (!Settings.On(ModKeys.ScrapyardGate) || yard == null) { return Random.Range(min, max); }
            foreach (GameObject part in new[] { yard.gateGasTank, yard.gateBattery, yard.gateEngine, yard.gateCarburettor })
            {
                EngineComponent c = part == null ? null : part.GetComponent(typeof(EngineComponent)) as EngineComponent;
                if (c != null) { c.condition = Mathf.Min(1f, c.durability); }
            }
            EngineComponent tank = yard.gateGasTank == null ? null : yard.gateGasTank.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (tank != null) { tank.currentFuelAmount = 1f; }
            EngineComponent battery = yard.gateBattery == null ? null : yard.gateBattery.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (battery != null) { battery.charge = 10f; }
            Messages.Show(ModKeys.ScrapyardGate, "Scrapyard gate: all parts work (condition 1, 1 l fuel, 10 % charge)");
            return 99;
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

        static bool? bootFix;

        // abandonCar.SpawnBoot rolls n = Random.Range(0, bootSpawns.Length) + paintDecalSpawnModifier
        // (27 boot spawns, modifier 5) and takes a paint or decal only for n > bootSpawns.Length, so
        // n == 27 reads bootSpawns[27] and throws: the wreck then gets no further boot items, no
        // tyres, and no licence plate (about one wreck in 16). Nine of the ten compares have that
        // off-by-one; the length they compare against goes through here and is one less with the
        // fix, so "n > length - 1" is the game's own "n >= length" of the tenth compare. Fully
        // stocked wrecks needs the fix (user, 2026-11-29), so it is on with either switch.
        public static int BootLength(int length)
        {
            if (bootFix == null) { bootFix = Settings.On(ModKeys.WreckBootFix) || Settings.On(ModKeys.WreckParts); }
            return bootFix.Value ? length - 1 : length;
        }
    }
}
