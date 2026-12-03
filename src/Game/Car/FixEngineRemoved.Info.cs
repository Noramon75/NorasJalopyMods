namespace NorasJalopyMods
{
    // Catalog entry of FixEngineRemoved, compiled into the app and the game (game side: Car/FixEngineRemoved.cs).
    internal static class FixEngineRemovedInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.EngineRemovedFix, Name = "Fix: Error when pulling the running engine", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "Taking the engine out of the car while it runs no longer causes an error that leaves the engine shaking and the driving mode half switched off.",
            // Acts at the next time the engine is stopped without an engine.
            Applies = ModApplies.Now,
        };
    }
}
