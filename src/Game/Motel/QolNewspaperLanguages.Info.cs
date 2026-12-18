namespace NorasJalopyMods
{
    // Catalog entry of QolNewspaperLanguages, compiled into the app and the game (game side: Motel/QolNewspaperLanguages.cs).
    internal static class QolNewspaperLanguagesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NewspaperLanguages, Name = "Newspaper in every language", Tab = ModTab.QualityOfLife, Category = "Motel",
            Description = "Keeps the motel's newspaper in every language, with its headline sized to fit.",
            Help = "The game removes the newspaper in the motel room unless the game is in English, although every headline is translated.\n\nWith this mod the newspaper stays in every language. The headline sizes of the game are made for the English texts, so a longer translation is made smaller until it takes no more room than the English headline. Letters the newspaper's font lacks are shown as their base letter where the font has it; scripts the font does not have at all (for example Cyrillic) stay unreadable.\n\nThe newspaper is part of the motel scene, so the mod acts when the next one is built.",
            Applies = ModApplies.NextScene,
        };
    }
}
