namespace NorasJalopyMods
{
    // Catalog entry of FixUncleCrash, compiled into the app and the game (game side: Uncle/FixUncleCrash.cs).
    internal static class FixUncleCrashInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleCrashFix, Name = "Fix: Uncle stuck after a crash", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.Save,
            Description = "A crash while the uncle talks no longer leaves his speech garbled or stuck.",
            // Acts at the next crash and the next sleep.
            Applies = ModApplies.Now,
        };
    }
}
