namespace NorasJalopyMods
{
    // Catalog entry of FixWreckBoot, compiled into the app and the game (game side: Loot/FixWreckBoot.cs).
    internal static class FixWreckBootInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.WreckBootFix, Name = "Fix: Error in wreck generation", Tab = ModTab.Fix, Category = "Loot", Group = FixGroup.World,
            Description = "Fixes a game error that leaves about one wreck in 16 without tyres and licence plate.",
            Help = "Wrecks hold every engine part needs this fix and switches it on.",
            Applies = ModApplies.NextGeneration,
        };
    }
}
