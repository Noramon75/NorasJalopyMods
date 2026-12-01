namespace NorasJalopyMods
{
    // Catalog entries of CheatNoWearAndDrain, compiled into the app and the game (game side: Car/CheatNoWearAndDrain.cs).
    internal static class CheatNoWearAndDrainInfo
    {
        internal static readonly ModInfo[] Infos =
        {
                new ModInfo
                {
                    Key = ModKeys.NoWearParts, Name = "No engine wear or window cracks", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents engine part wear and window cracks from crashes.",
                    Help = "Protected parts: engine block, carburettor, air filter, fuel tank, water tank, ignition coil, and battery. Crashes also do not crack the windows.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoWearTyres, Name = "No tyre wear", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents tyre wear.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainFuelAndOil, Name = "Unlimited fuel and oil", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents fuel consumption and keeps the fuel-oil mix unchanged.",
                    Achievements = "Prevents: Rite of passage (run out of fuel).",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainWater, Name = "Unlimited water", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents water loss from the washer spray and from leaks.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainBattery, Name = "Unlimited battery charge", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents the battery from losing charge.",
                },
        };
    }
}
