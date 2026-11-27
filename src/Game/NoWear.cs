namespace NorasJalopyMods
{
    // No Wear: the patch replaces each consumption "sub" (once "add") in the game with a call here;
    // the last argument is the category (index into ModKeys.NoWear). With the category on, the
    // value stays unchanged.
    public static class NoWear
    {
        static readonly string[] Names = { "tyres", "fuel and oil", "water", "engine parts", "battery" };
        static bool[] on;

        static bool On(int category)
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
        static void Report(int category, bool wear)
        {
            if (wear) { Messages.Show(ModKeys.NoWear[category], "No Wear kept " + Names[category] + " from wearing"); }
        }

        public static float SubF(float value, float amount, int category)
        {
            if (!On(category)) { return value - amount; }
            Report(category, amount != 0f);
            return value;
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
