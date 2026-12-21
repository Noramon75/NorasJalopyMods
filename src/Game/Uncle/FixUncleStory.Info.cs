namespace NorasJalopyMods
{
    // Catalog entry of FixUncleStory, compiled into the app and the game (game side: Uncle/FixUncleStory.cs).
    internal static class FixUncleStoryInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleStoryFix, Name = "Fix: Uncle's story skipped by leaving him", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.Save,
            Description = "Driving on without the uncle no longer skips his story: he waits in the town where he was last at the motel with you. To pick him up, arrive at the motel there before 10:00, or spend a night there.",
            // Acts at the next motel arrival, night, and load.
            Applies = ModApplies.Now,
        };
    }
}
