namespace NorasJalopyMods
{
    // Catalog entry of FixUncleSilent, compiled into the app and the game (game side: Uncle/FixUncleSilent.cs).
    internal static class FixUncleSilentInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleSilentFix, Name = "Fix: Uncle falls silent in Bulgaria and Turkey", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.World,
            Description = "On the drive through Bulgaria or Turkey the uncle no longer stops talking for good, which also kept him from getting out at the motel.",
            // Acts at the uncle's next line.
            Applies = ModApplies.Now,
        };
    }
}
