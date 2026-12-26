namespace NorasJalopyMods
{
    // Which line the boot sticker prints below "Nora's Mods" (docs/game/decorations.md#boot-sticker),
    // engine-free so the tests can check it.
    internal static class AutoBootStickerRules
    {
        // The text of the bottom line, or null for none: "Cheater Edition" while a cheat is on,
        // otherwise the level of Hard mode (level 1 Hard, 2 or more Hard+, as BigHardModeRules.LevelOf
        // numbers them; 0 off).
        internal static string BottomLine(bool cheats, int hardLevel)
        {
            if (cheats) { return "Cheater Edition"; }
            if (hardLevel <= 0) { return null; }
            return hardLevel == 1 ? "Hard Mode" : "Hard+ Mode";
        }
    }
}
