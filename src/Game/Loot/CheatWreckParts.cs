using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Wrecks hold every engine part: wrecks with all engine parts and four tyres.
    public static class CheatWreckParts
    {
        static readonly ModSwitch wreckParts = new ModSwitch(ModKeys.WreckParts);

        static bool WreckParts
        {
            get
            {
                return wreckParts.On;
            }
        }

        // Replaces Random.Range(0, 101) in the seven abandonCar.Spawn<Part> methods; the part is
        // spawned when the roll (plus a bonus for a worn own part) is above 75.
        // Set only while Hard mode spawns a wreck's missing engine part (BigHardMode.BeforeWreckBoot):
        // the part's roll then spawns it.
        internal static bool Force;

        public static int WreckRoll(int min, int max)
        {
            if (Force) { return max; }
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
