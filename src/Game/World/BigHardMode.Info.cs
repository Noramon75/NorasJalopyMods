namespace NorasJalopyMods
{
    // Catalog entry of BigHardMode, compiled into the app and the game.
    internal static class BigHardModeInfo
    {
        const string HardDescription = "A challenge for players who know the game: a tougher economy, more wear, longer routes, fewer helpers, and a stricter border.";
        const string HardPlusDescription = "Harsher still than Hard: more helpers are gone, no road is good, and the border posts show no banned goods at all.";

        // What both levels share: the mods' signs.
        const string Common = "Many mods are not allowed while Hard mode is on, and a few are required; the signs next to the mods show which.";

        const string HardHelp = "The economy is tougher, the car wears faster, the routes are longer with fewer stops, and the border guards are stricter. Which goods a border bans is in the motel's newspaper: the border signs show it only after you have read the paper that day. The rest is yours to find out on the road.\n\n"
            + "Switching it on resets the save when the game is started next: you wake in Berlin with the story from the start, a bare Laika, an empty boot and roof rack, empty home storage (bought shelves stay), and 100 money. The permanent upgrades from Restart story, the odometer, the statistics, and the settings stay. The save is not backed up. Changing from Hard+ to Hard keeps the save.\n\n"
            + Common;

        const string HardPlusHelp = "Everything of Hard, harsher still: the values are tougher, more helpers and mods are gone, no road is good, the traffic is at its densest, and the border posts show no signs at all, so the motel's newspaper is the only way to learn which goods a border bans. You cannot return home; only a total loss brings you back to Berlin.\n\n"
            + "Switching it on resets the save when the game is started next, also when coming from Hard: you wake in Berlin with the story from the start, a bare Laika, an empty boot and roof rack, empty home storage (bought shelves stay), and 50 money. The permanent upgrades from Restart story, the odometer, the statistics, and the settings stay. The save is not backed up.\n\n"
            + Common;

        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.HardMode, Name = "Hard mode", Tab = ModTab.BigMods, Category = "World",
            // Only the mods its rules allow stay on (BigHardModeRules); the required ones are turned on and kept on.
            AppSetOnly = true,
            LockRule = BigHardModeRules.Rule(() => ModCatalog.Current.FixKeys),
            // Border always searches, whose entry the release build does not show, keeps
            // the smuggled wine from passing a border.
            Achievements = "Prevents: Bootlegger",
            Description = HardDescription,
            // Hard and Hard+ are shown as two switches, each with its own text; one mods.ini key.
            SwitchPerOption = true,
            Options =
            {
                new ModOption("game", "off", 0, SwitchTone.Off),
                new ModOption(BigHardModeRules.Hard, "Hard", 1, SwitchTone.Partial) { Description = HardDescription, Help = HardHelp },
                new ModOption(BigHardModeRules.HardPlus, "Hard+", 2, SwitchTone.Red) { Description = HardPlusDescription, Help = HardPlusHelp },
            },
        };
    }
}
