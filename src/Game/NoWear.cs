namespace NorasJalopyMods
{
    // No Wear (part condition) and No Drain (fluids, battery charge): the patch replaces each wear
    // or consumption "sub" (or "add") in the game with a call here; the last argument is the
    // category (index into ModKeys.NoWear). With the category on, the value stays unchanged.
    public static class NoWear
    {
        static readonly string[] Names = { "No Wear kept the tyres", "No Drain kept the fuel and oil", "No Drain kept the water", "No Wear kept the engine parts", "No Drain kept the battery charge" };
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
            if (wear) { Messages.Show(ModKeys.NoWear[category], Names[category]); }
        }

        // Battery keeps its charge while the engine runs (a QoL mod): of the battery sites only the
        // horn drains while the engine runs; the others drain only with the engine off.
        const int Battery = 4;
        static bool? whileRunning;
        static CarLogic car;

        static bool KeepWhileRunning(int category, float amount)
        {
            if (category != Battery || amount == 0f) { return false; }
            if (whileRunning == null) { whileRunning = Settings.On(ModKeys.BatteryWhileEngineRuns); }
            if (!whileRunning.Value) { return false; }
            if (!EngineRunning()) { return false; }
            Messages.Show(ModKeys.BatteryWhileEngineRuns, "Battery keeps its charge while the engine runs");
            return true;
        }

        // Engine calls (FindObjectOfType, UnityEngine.Object ==) in their own method: a method that
        // calls the engine cannot even be compiled outside Unity, and the offline tests call SubF.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static bool EngineRunning()
        {
            if (car == null) { car = UnityEngine.Object.FindObjectOfType(typeof(CarLogic)) as CarLogic; }
            return car != null && car.engineOn;
        }

        public static float SubF(float value, float amount, int category)
        {
            if (!On(category)) { return KeepWhileRunning(category, amount) ? value : value - amount; }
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
