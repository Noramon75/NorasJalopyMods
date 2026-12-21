namespace NorasJalopyMods
{
    // Catalog entries of CheatNoWearAndDrain, compiled into the app and the game (game side: Car/CheatNoWearAndDrain.cs).
    internal static class CheatNoWearAndDrainInfo
    {
        internal static readonly ModInfo[] Infos =
        {
                new ModInfo
                {
                    Key = ModKeys.NoWearParts, Name = "Engine does not wear out, windows do not crack", Tab = ModTab.Cheats, Category = "Car",
                    Description = "Prevents engine part wear and window cracks from crashes.",
                    Help = "Protected parts: engine block, carburettor, air filter, fuel tank, water tank, ignition coil, and battery. Crashes also do not crack the windows.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoWearTyres, Name = "Tyres do not wear out", Tab = ModTab.Cheats, Category = "Car",
                    Description = "Prevents tyre wear.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainFuelAndOil, Name = "Fuel and oil do not deplete", Tab = ModTab.Cheats, Category = "Car",
                    Description = "Prevents fuel consumption and keeps the fuel-oil mix unchanged.",
                    Achievements = "Prevents: Rite of passage (run out of fuel).",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainWater, Name = "Water does not deplete", Tab = ModTab.Cheats, Category = "Car",
                    Description = "Prevents water loss from the washer spray and from leaks.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainBattery, Name = "Battery does not run down", Tab = ModTab.Cheats, Category = "Car",
                    Description = "Prevents the battery from losing charge.",
                },
        };
    }
}
