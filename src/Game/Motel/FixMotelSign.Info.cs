namespace NorasJalopyMods
{
    // Catalog entry of FixMotelSign, compiled into the app and the game (game side: Motel/FixMotelSign.cs).
    internal static class FixMotelSignInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MotelSignFix, Name = "Fix: Motel sign in the wrong language", Tab = ModTab.Fix, Category = "Motel", Group = FixGroup.World,
            Description = "The motel's price sign is written in the language of its own country, not of the town you came from.",
            Help = "The two lines around the price are in the language of the town's own country. The game takes the country of the town the leg started from, and in German it leaves both lines empty; then the lines come from the English texts, which are the country's own words as well.",
            // The sign is written when the game builds the town.
            Applies = ModApplies.NextGeneration,
        };
    }
}
