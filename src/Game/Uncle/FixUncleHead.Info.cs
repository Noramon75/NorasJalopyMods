namespace NorasJalopyMods
{
    // Catalog entry of FixUncleHead, compiled into the app and the game (game side: Uncle/FixUncleHead.cs).
    internal static class FixUncleHeadInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleHeadFix, Name = "Fix: Uncle keeps looking at the player while driving", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.Save,
            Description = "While the uncle sits in the car his head looks straight ahead. The game switches his head tracking off when he sits down but leaves his head bent toward the player's cursor, so he drives with his head turned.",
            // Acts the next time the uncle sits down or gets out.
            Applies = ModApplies.Now,
        };
    }
}
