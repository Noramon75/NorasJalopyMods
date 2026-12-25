namespace NorasJalopyMods
{
    // Catalog entry of SfxRadioMusic, compiled into the app and the game (game side: Radio/SfxRadioMusic.cs).
    internal static class SfxRadioMusicInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RadioMusic, Name = "Radio plays your own music", Tab = ModTab.Sound, Category = "Radio",
            Description = "The car radio plays your own music from a playlist or a folder.",
            Options =
            {
                new ModOption("game", "game music", 0, SwitchTone.Off),
                new ModOption("shuffle", "own music, shuffled", 1, SwitchTone.On),
                new ModOption("list", "own music, in order", 2, SwitchTone.On),
            },
            MusicSource = true,
            AppOnly = true,
            Help = "Source: a playlist (M3U, M3U8, PLS, XSPF, WPL, ZPL, ASX) or a folder with its subfolders, with MP3, WAV, and OGG files. After adding music, read the source again with the button beside it.\n\nWith Shuffle on, the tracks play in random order; with it off, as listed, going on where they stopped. The radio in the main menu keeps the game's music.\n\nFiles that cannot be read are skipped; when none can be read, the radio plays the game's music. Windows N editions need the Media Feature Pack.",
            Applies = ModApplies.NextScene,
        };
    }
}
