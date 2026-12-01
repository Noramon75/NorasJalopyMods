namespace NorasJalopyMods
{
    // Catalog entry of CheatNoKarma, compiled into the app and the game (game side: World/CheatNoKarma.cs).
    internal static class CheatNoKarmaInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoKarma, Name = "Stolen goods stay", Tab = ModTab.Cheats, Category = "Border",
            Description = "Unpaid goods in the boot and on the roof are never swapped for junk overnight.",
            Achievements = "Prevents: Garbage Cannot (experienced karma).",
        };
    }
}
