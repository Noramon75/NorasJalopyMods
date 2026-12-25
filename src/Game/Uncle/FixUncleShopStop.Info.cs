namespace NorasJalopyMods
{
    // Catalog entry of FixUncleShopStop, compiled into the app and the game (game side: Uncle/FixUncleShopStop.cs).
    internal static class FixUncleShopStopInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleShopStopFix, Name = "Fix: Uncle gets out at the shop", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.World,
            Description = "The uncle gets out only at the motel, not when you stop at a shop nearby, and no longer walks against a fence for ever.",
            // Acts at the next stop of the car.
            Applies = ModApplies.Now,
        };
    }
}
