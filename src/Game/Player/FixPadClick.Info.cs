namespace NorasJalopyMods
{
    // Catalog entry of FixPadClick, compiled into the app and the game (game side: Player/FixPadClick.cs).
    internal static class FixPadClickInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PadClickFix, Name = "Fix: Error on a gamepad click with empty hands", Tab = ModTab.Fix, Category = "Player", Group = FixGroup.Economy,
            Description = "With a gamepad, a click while you hold nothing no longer causes an error each time.",
            // Acts at the next click.
            Applies = ModApplies.Now,
        };
    }
}
