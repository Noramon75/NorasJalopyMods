namespace NorasJalopyMods
{
    // Catalog entry of CheatInfiniteMoney, compiled into the app and the game (game side: Economy/CheatInfiniteMoney.cs).
    internal static class CheatInfiniteMoneyInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.InfiniteMoney, Name = "Money never runs out", Tab = ModTab.Cheats, Category = "Economy",
            Description = "Sets the wallet to 10,000 and keeps it there when buying or selling.",
        };
    }
}
