namespace NorasJalopyMods
{
    // Catalog entry of FixUncleHome, compiled into the app and the game (game side: Uncle/FixUncleHome.cs).
    internal static class FixUncleHomeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleHomeFix, Name = "Fix: Uncle back at home after the story", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.Save,
            Description = "After the story the uncle no longer stands in front of the garage at home.",
            // Checked twice a second while the player is at home or on the leg from Dresden.
            Applies = ModApplies.Now,
        };
    }
}
