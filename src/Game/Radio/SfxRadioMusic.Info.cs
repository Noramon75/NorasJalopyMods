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
            Help = "Plays MP3, WAV, and OGG files. MP3 uses the MP3 decoder that comes with Windows; without it (Windows N editions without the Media Feature Pack) the mod cannot be switched on.\n\n"
                + "Source: a playlist (M3U, M3U8, PLS, XSPF, WPL, ZPL, ASX) or a folder with its subfolders. The app reads it when you choose it and writes the track list for the game; after adding music, read it again with the magnifier button. Other formats and missing files are left out; the line below the source shows how many.\n\n"
                + "With Shuffle on, the tracks play in a new random order; with it off, as listed, going on where they stopped, also after a new game start. The radio's knobs, the battery, and the time speed-up work as with the game's music. A file that cannot be read is skipped; when none can be read (for example a network drive that is not connected), the radio plays the game's music.\n\n"
                + "The radio in the main menu plays your music too.",
            Applies = ModApplies.NextScene,
        };
    }
}
