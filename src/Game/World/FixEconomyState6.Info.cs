namespace NorasJalopyMods
{
    // Catalog entry of FixEconomyState6, compiled into the app and the game (game side: World/FixEconomyState6.cs).
    internal static class FixEconomyState6Info
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.EconomyState6Fix, Name = "Fix: Economy state 6 never rolled", Tab = ModTab.Fix, Category = "World", Group = FixGroup.World,
            Description = "The trip can also get the sixth economy state, with its own shop stock, prices, banned goods, and newspaper headlines.",
            Help = "The state is rolled at the start of a trip from home; a trip under way keeps its state.",
            // Acts at the next roll of the economy state.
            Applies = ModApplies.NextGeneration,
        };
    }
}
