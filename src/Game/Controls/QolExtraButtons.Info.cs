namespace NorasJalopyMods
{
    // Catalog entry of QolExtraButtons, compiled into the app and the game (game side: Controls/QolExtraButtons.cs).
    internal static class QolExtraButtonsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ExtraButtons, Name = "Key bindings extended", Tab = ModTab.QualityOfLife, Category = "Controls",
            Description = "Adds keyboard controls for the car and a key for running on foot.",
            // Short on purpose: the keys themselves are listed on the game's page.
            Help = "Adds a number of new key functions: in the car (lights, indicators, horn, doors, windows, the key, the travel book and more) and on foot (running).\n\nYou can see and change all of them in the game's options menu: Options > Gameplay > key input, then the KEYS button at the bottom left.",
        };
    }
}
