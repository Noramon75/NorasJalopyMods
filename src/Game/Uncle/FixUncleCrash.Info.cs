namespace NorasJalopyMods
{
    // Catalog entry of FixUncleCrash, compiled into the app and the game (game side: Uncle/FixUncleCrash.cs).
    internal static class FixUncleCrashInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleCrashFix, Name = "Fix: Uncle stuck after a crash", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.Save,
            Description = "A crash while the uncle talks no longer leaves his speech garbled and his text unclickable, and a stuck uncle speaks again after the next sleep. The game starts a second speech on top of the running one, and nothing clears the state when the player sleeps.",
            // Acts at the next crash and the next sleep.
            Applies = ModApplies.Now,
        };
    }
}
