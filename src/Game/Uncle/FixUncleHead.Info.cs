namespace NorasJalopyMods
{
    // Catalog entry of FixUncleHead, compiled into the app and the game (game side: Uncle/FixUncleHead.cs).
    internal static class FixUncleHeadInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleHeadFix, Name = "Fix: Uncle keeps looking at the player while driving", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.Save,
            Description = "The uncle looks straight ahead while he sits in the car.",
            // Acts the next time the uncle sits down or gets out.
            Applies = ModApplies.Now,
        };
    }
}
