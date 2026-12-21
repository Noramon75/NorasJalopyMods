namespace NorasJalopyMods
{
    // Catalog entry of FixWreckBoot, compiled into the app and the game (game side: Loot/FixWreckBoot.cs).
    internal static class FixWreckBootInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.WreckBootFix, Name = "Fix: Error in wreck generation", Tab = ModTab.Fix, Category = "Loot", Group = FixGroup.World,
            Description = "Fixes a game error that leaves about one wreck in 16 without tyres and licence plate.",
            Help = "When the game fills the boot of an abandoned wreck, nine of its ten checks are off by one. About one wreck in 16 then hits an entry that does not exist: the game stops filling that wreck, so it gets no more boot items, no tyres, and no licence plate, and the log shows an IndexOutOfRangeException in abandonCar.SpawnBoot.\n\nWith the fix that roll gives a paint can or a decal instead, as the game's own tenth check already does.\n\nWrecks hold every engine part needs it and switches it on.",
            Applies = ModApplies.NextGeneration,
        };
    }
}
