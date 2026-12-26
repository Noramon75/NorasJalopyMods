namespace NorasJalopyMods
{
    // Catalog entry of QolBatteryWhileEngineRuns, compiled into the app and the game (game side: Car/QolBatteryWhileEngineRuns.cs).
    internal static class QolBatteryWhileEngineRunsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BatteryWhileEngineRuns, Name = "Battery does not drain while the engine runs", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Prevents battery drain while the engine is running.",
            Conflicts = { new ModConflict(ModKeys.NoDrainBattery, "Battery does not run down already keeps the charge in every case.") }
        };
    }
}
