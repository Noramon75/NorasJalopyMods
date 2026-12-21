namespace NorasJalopyMods
{
    // Catalog entry of QolNewspaperLanguages, compiled into the app and the game (game side: Motel/QolNewspaperLanguages.cs).
    internal static class QolNewspaperLanguagesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NewspaperLanguages, Name = "Newspaper in every language", Tab = ModTab.QualityOfLife, Category = "Motel",
            Description = "The motel's newspaper is there in every language, not only in English.",
            Warning = true, WarningText = "The font can't display Cyrillic.",
            Applies = ModApplies.NextScene,
        };
    }
}
