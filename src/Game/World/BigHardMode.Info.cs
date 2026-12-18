namespace NorasJalopyMods
{
    // Catalog entry of BigHardMode, compiled into the app and the game.
    internal static class BigHardModeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.HardMode, Name = "Hard mode", Tab = ModTab.BigMods, Category = "World",
            // Only the mods its rules allow stay on (BigHardModeRules); the required ones are turned on and kept on.
            AppSetOnly = true,
            LockRule = BigHardModeRules.Rule(() => ModCatalog.Current.FixKeys),
            // Always searched at the border, whose entry the release build does not show, keeps
            // the smuggled wine from passing a border.
            Achievements = "Prevents: Bootlegger",
            Description = "A challenge for players who know the game: a tougher economy, more wear, worse roads, fewer helpers, and a stricter border.",
            Help = "Two levels: Hard, and Hard+, which is harsher still and takes away more helpers.\n\n"
                + "The economy is tougher, the car wears faster, the roads are worse, the traffic is heavier, and the border guards are stricter. The rest is yours to find out on the road.\n\n"
                + "It is switched in the app only, so a run keeps its level. Switching it on resets the save when the game is started next: you wake in Berlin with the story from the start, a bare Laika (the starter parts and tyres are in the garage), an empty boot and roof rack, empty home storage (bought shelves stay), and 100 money (Hard+: 50, which a new game in Hard+ starts with too). The odometer, the statistics, and the settings stay. The save is not backed up. While Hard+ is selected, the one-time actions Reset story and Port to city are not available.\n\n"
                + "Many mods are not allowed while Hard mode is on, and a few are required; the signs next to the mods show which.",
            Options =
            {
                new ModOption("game", "off", 0, SwitchTone.Off),
                new ModOption(BigHardModeRules.Hard, "Hard", 1, SwitchTone.Partial),
                new ModOption(BigHardModeRules.HardPlus, "Hard+", 2, SwitchTone.Red),
            },
        };
    }
}
