namespace NorasJalopyMods
{
    // Catalog entry of FixRouteCrates, compiled into the app and the game (game side: Route/FixRouteCrates.cs).
    internal static class FixRouteCratesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RouteCratesFix, Name = "Fix: Crate pick-up after a route change", Tab = ModTab.Fix, Category = "Route", Group = FixGroup.World,
            Description = "Items and crates that stay behind when the route is cleared at night can be picked up again; the game can fail to take them or take another one off its cleanup list.",
            // Acts at the next route clearing.
            Applies = ModApplies.Now,
        };
    }
}
