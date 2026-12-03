namespace NorasJalopyMods
{
    // Fix: Error when pulling the running engine (key EngineRemovedFix). Taking the engine out of the
    // car while it runs (CarPerformance.EngineRemoved) starts the ignition's TurnBack, whose second
    // half runs a frame later, when RemoveStatsFromCarPerf has already set installedEngine to null.
    // TurnBack then calls CarLogic.DrivingStop, which reads the engine's audio pitch from
    // installedEngine without a null check (BorderControlState calls it too): it throws, and the rest
    // of DrivingStop (speedometer needle, CarControleScript switched off) and of TurnBack (engine
    // shake stopped, engine and car tweens stopped, uncle told) does not run (docs/game/car.md).
    // With the fix DrivingStop skips the pitch part of its work while there is no engine.
    public static class FixEngineRemoved
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.EngineRemovedFix);

        // True in DrivingStop when the pitch of the engine sound cannot be read: the pitch statements
        // up to and including the write to the engine's AudioSource are skipped.
        public static bool NoEngine(CarLogic car)
        {
            if (!on.On || car == null) { return false; }
            CarPerformance performance = car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            return performance != null && performance.installedEngine == null;
        }
    }
}
