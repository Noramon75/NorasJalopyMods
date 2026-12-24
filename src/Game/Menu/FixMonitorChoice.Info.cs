namespace NorasJalopyMods
{
    // Catalog entry of FixMonitorChoice, compiled into the app and the game (game side: Menu/FixMonitorChoice.cs).
    internal static class FixMonitorChoiceInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MonitorChoiceFix, Name = "Fix: Monitor choice forgotten", Tab = ModTab.Fix, Category = "Menu", Group = FixGroup.Save,
            Description = "The game stays on the monitor chosen in the video options, also after a restart.",
            // Read when the title screen sets up its options.
            Applies = ModApplies.Now,
        };
    }
}
