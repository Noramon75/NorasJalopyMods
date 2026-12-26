namespace NorasJalopyMods
{
    // Catalog entry of QolRealisticOil, compiled into the app and the game (game side: Car/QolRealisticOil.cs).
    internal static class QolRealisticOilInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RealisticOil, Name = "Oil behaves more realistically", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "The oil in the fuel works as in a two-stroke engine.",
            Help = "none: weakest.\nlean: goes farthest.\noptimal: balances range and power.\nrich: strongest, but thirsty.",
            // The game works these values out at a load and when fuel, oil, parts, or cargo change.
            Applies = ModApplies.NextScene,
        };
    }
}
