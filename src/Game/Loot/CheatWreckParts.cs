using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fully stocked wrecks: wrecks with all engine parts and four tyres.
    public static class CheatWreckParts
    {
        static bool? wreckParts;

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
            Log(Level.Info, "Wrecks: all engine parts");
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
