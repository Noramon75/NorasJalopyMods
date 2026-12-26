using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // No Wear (part condition) and No Drain (fluids, battery charge): the patch replaces each wear
    // or consumption "sub" (or "add") in the game with a call here; the last argument is the
    // category (index into ModKeys.NoWear). With the category on, the value stays unchanged. The
    // float "sub" sites go through the hook WearSites (also Battery does not drain while the engine runs).
    // With the category off, Hard mode scales the amounts that lower the value (BigHardMode.WearFactor).
    public static class CheatNoWearAndDrain
    {
        static readonly string[] Names = { "No Wear kept the tyres", "No Drain kept the fuel and oil", "No Drain kept the water", "No Wear kept the engine parts", "No Drain kept the battery charge" };
        static readonly ModSwitch[] on = Switches();

        static ModSwitch[] Switches()
        {
            var switches = new ModSwitch[ModKeys.NoWear.Length];
            for (int i = 0; i < switches.Length; i++) { switches[i] = new ModSwitch(ModKeys.NoWear[i]); }
            return switches;
        }

        internal static bool On(int category)
        {
            return category >= 0 && category < on.Length && on[category].On;
        }

        // Many sites run every frame, often with amount 0; only real wear is reported.
        internal static void Report(int category, bool wear)
        {
            if (wear) { Log(Level.Trace, Names[category]); }
        }

        // Hard mode's carry of the int sites per category (BigHardModeRules.ScaleWear).
        static readonly float[] carry = new float[ModKeys.NoWear.Length];

        public static int SubI(int value, int amount, int category)
        {
            if (!On(category))
            {
                float factor = BigHardMode.WearFactor;
                if (factor == 1f || category < 0 || category >= carry.Length) { return value - amount; }
                return value - BigHardModeRules.ScaleWear(amount, factor, ref carry[category]);
            }
            Report(category, amount != 0);
            return value;
        }

        // The int sites that store the tank's oil mix (EngineComponent.fuelMix, 0 none .. 3 rich): the
        // mix is a state that new fuel lowers one step at a time, not an amount used up, so Hard mode
        // does not scale it; a scaled step of 2 would take a lean mix (1) to -1, which the notepad
        // shows as an empty label and three oil pours bring back to optimal.
        public static int SubState(int value, int amount, int category)
        {
            if (!On(category)) { return value - amount; }
            Report(category, amount != 0);
            return value;
        }

        public static float AddF(float value, float amount, int category)
        {
            if (!On(category)) { return value + BigHardModeRules.ScaleWear(amount, BigHardMode.WearFactor, true); }
            Report(category, amount != 0f);
            return value;
        }
    }
}
