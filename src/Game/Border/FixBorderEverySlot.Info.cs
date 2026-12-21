namespace NorasJalopyMods
{
    // Catalog entry of FixBorderEverySlot, compiled into the app and the game (game side: Border/FixBorderEverySlot.cs).
    internal static class FixBorderEverySlotInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderEverySlotFix, Name = "Fix: Border search checks every slot size", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "The border search checks everything in the boot and on the roof rack, so a stolen tyre or repair kit no longer passes.",
            // Acts at the next boot search.
            Applies = ModApplies.Now,
        };
    }
}
