namespace NorasJalopyMods
{
    // Catalog entry of FixEmptyCrate, compiled into the app and the game (game side: Loot/FixEmptyCrate.cs).
    internal static class FixEmptyCrateInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.EmptyCrateFix, Name = "Fix: Empty crate does not unfold when opened", Tab = ModTab.Fix, Category = "Loot", Group = FixGroup.World,
            Description = "A crate that holds nothing unfolds once it has opened, as a crate does once its last item is taken.",
            // Acts at every crate opened from then on.
            Applies = ModApplies.Now,
        };
    }
}
