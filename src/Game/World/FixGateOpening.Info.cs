namespace NorasJalopyMods
{
    // Catalog entry of FixGateOpening, compiled into the app and the game (game side: World/FixGateOpening.cs).
    internal static class FixGateOpeningInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.GateOpeningFix, Name = "Fix: Gate stops opening when hit", Tab = ModTab.Fix, Category = "World", Group = FixGroup.World,
            Description = "A gate that opens keeps opening to the end when the car or an object hits it.",
            // Acts at every hit on a gate from then on.
            Applies = ModApplies.Now,
        };
    }
}
