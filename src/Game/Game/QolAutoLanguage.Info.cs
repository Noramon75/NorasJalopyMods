namespace NorasJalopyMods
{
    // Catalog entry of QolAutoLanguage, compiled into the app and the game (game side: Game/QolAutoLanguage.cs).
    internal static class QolAutoLanguageInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoLanguage, Name = "Language selected automatically", Tab = ModTab.QualityOfLife, Category = "Game",
            Description = "Leaves out the flags at the game start and uses the chosen language.",
            SwitchWithList = true,
            DefaultOption = QolAutoLanguageRules.Last,
            // "game" (switch off), the last language, then the page's flags by name.
            Options = QolAutoLanguageRules.Options(),
            Applies = ModApplies.NextScene,
        };
    }
}
