namespace NorasJalopyMods
{
    // Catalog entry of FixStolenGoodsSave, compiled into the app and the game (game side: World/FixStolenGoodsSave.cs).
    internal static class FixStolenGoodsSaveInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.StolenGoodsSaveFix, Name = "Fix: Home storage after a theft", Tab = ModTab.Fix, Category = "World", Group = FixGroup.Save,
            Description = "The home storage is no longer lost when thieves take the goods from the car in the night.",
            // Acts at the next save with a theft.
            Applies = ModApplies.Now,
        };
    }
}
