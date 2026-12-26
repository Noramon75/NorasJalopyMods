namespace NorasJalopyMods
{
    // Catalog entry of FixMotelSign, compiled into the app and the game (game side: Motel/FixMotelSign.cs).
    internal static class FixMotelSignInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MotelSignFix, Name = "Fix: Motel sign in the wrong language", Tab = ModTab.Fix, Category = "Motel", Group = FixGroup.World,
            Description = "The motel's price sign is written in the language of its own country, not of the town you came from.",
            // The sign is written when the game builds the town.
            Applies = ModApplies.NextGeneration,
        };
    }
}
