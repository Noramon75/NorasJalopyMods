namespace NorasJalopyMods
{
    // Catalog entry of FixMorningNewspaper, compiled into the app and the game (game side: Motel/FixMorningNewspaper.cs).
    internal static class FixMorningNewspaperInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MorningNewspaperFix, Name = "Fix: No newspaper in the morning", Tab = ModTab.Fix, Category = "Motel", Group = FixGroup.World,
            Description = "After a night at the motel a new newspaper lies in its place, with the morning\u0027s headline, even if you read the old one the evening before.",
            // Acts at the next newspaper and the next night.
            Applies = ModApplies.Now,
        };
    }
}
