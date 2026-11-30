using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // No Wear (part condition) and No Drain (fluids, battery charge): the patch replaces each wear
    // or consumption "sub" (or "add") in the game with a call here; the last argument is the
    // category (index into ModKeys.NoWear). With the category on, the value stays unchanged. The
    // float "sub" sites go through the hook WearSites (also No battery drain while the engine runs).
    public static class CheatNoWearAndDrain
    {
        static readonly string[] Names = { "No Wear kept the tyres", "No Drain kept the fuel and oil", "No Drain kept the water", "No Wear kept the engine parts", "No Drain kept the battery charge" };
        static bool[] on;

        internal static bool On(int category)
        {
            if (on == null)
            {
                bool[] flags = new bool[ModKeys.NoWear.Length];
                for (int i = 0; i < flags.Length; i++) { flags[i] = Settings.On(ModKeys.NoWear[i]); }
                on = flags;
            }
            return category >= 0 && category < on.Length && on[category];
        }

        // Many sites run every frame, often with amount 0; only real wear is reported.
        internal static void Report(int category, bool wear)
        {
            if (wear) { Log(Level.Trace, Names[category]); }
        }

        public static int SubI(int value, int amount, int category)
        {
            if (!On(category)) { return value - amount; }
            Report(category, amount != 0);
            return value;
        }

        public static float AddF(float value, float amount, int category)
        {
            if (!On(category)) { return value + amount; }
            Report(category, amount != 0f);
            return value;
        }
    }
}
