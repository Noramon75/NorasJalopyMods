namespace NorasJalopyMods
{
    // Catalog entry of FixPadItemSwitch, compiled into the app and the game (game side: Player/FixPadItemSwitch.cs).
    internal static class FixPadItemSwitchInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PadItemSwitchFix, Name = "Fix: D-pad left with a gamepad", Tab = ModTab.Fix, Category = "Player", Group = FixGroup.Economy,
            Description = "With a gamepad, D-pad left switches the items in your hands the other way round; the game switches them the same way as D-pad right.",
            // Acts at the next press of the D-pad.
            Applies = ModApplies.Now,
        };
    }
}
