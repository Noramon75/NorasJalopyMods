namespace NorasJalopyMods
{
    // Catalog entry of FixEconomyState6, compiled into the app and the game (game side: World/FixEconomyState6.cs).
    internal static class FixEconomyState6Info
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.EconomyState6Fix, Name = "Fix: Economy state 6 never rolled", Tab = ModTab.Fix, Category = "World", Group = FixGroup.World,
            Description = "The trip's economy state is rolled from 1 to 6 instead of 1 to 5, so the game's sixth state of shop stock, prices, banned goods, and newspaper headlines occurs.",
            Help = "The game rolls the trip's economy state with Random.Range(1, 6), which never gives 6. Yet state 6 is complete in the game: every country has its own stock and price table for it, the shops' \"(X)\" card has its row, the border posts have their banned goods for it, and the motel newspaper has its headlines for it (the game never asks for them, it tests state 5 twice).\n\nWith the fix the roll is 1 to 6. In state 6 each country stocks and prices the six trade goods in its own sixth order, and every border post can ban the one good that it never bans in states 1 to 5.\n\nThe state is rolled at the start of a trip at home; a trip under way keeps its state. A save with state 6 also loads with the fix off.",
            // Acts at the next roll of the economy state.
            Applies = ModApplies.NextGeneration,
        };
    }
}
