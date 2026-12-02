namespace NorasJalopyMods
{
    // Fix: Carburettor's original-part flag in the save (key CarburettorPuristFix). Every part
    // keeps whether it is the car's original (EngineComponent.puristCheck), saved and loaded per
    // part; sleeping in Turkey with all original parts unlocks the Purist achievement (BedLogic).
    // EngineComponent.LoadConditionValues loads the carburettor's flag (carburettorPurist) only if
    // the key carburettorCoilPurist exists, which is never saved, so after loading the carburettor
    // kept the flag it was spawned with (docs/game/car.md). With the fix the check uses the saved key.
    public static class FixCarburettorPurist
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.CarburettorPuristFix);

        // After "ldstr carburettorCoilPurist" (the ES2.Exists check) in LoadConditionValues.
        public static string Key(string key)
        {
            return on.On ? "carburettorPurist" : key;
        }
    }
}
