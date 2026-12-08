namespace NorasJalopyMods
{
    // Catalog entry of FixUncleHome, compiled into the app and the game (game side: Uncle/FixUncleHome.cs).
    internal static class FixUncleHomeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleHomeFix, Name = "Fix: Uncle back at home after the story", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.Save,
            Description = "After the story the uncle stays gone when the player drives home or sleeps at home; the game puts him back in front of the garage, where he stands without a word.",
            // Checked twice a second while the player is at home or on the leg from Dresden.
            Applies = ModApplies.Now,
        };
    }
}
