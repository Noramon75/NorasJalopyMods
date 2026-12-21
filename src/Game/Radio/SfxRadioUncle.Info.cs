namespace NorasJalopyMods
{
    // Catalog entry of SfxRadioUncle, compiled into the app and the game (game side: Radio/SfxRadioUncle.cs).
    internal static class SfxRadioUncleInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RadioUncle, Name = "Uncle knows it all", Tab = ModTab.Sound, Category = "Radio",
            Description = "With your own music, the uncle names each track's artist and title.",
            OnlyWith = ModKeys.RadioMusic,
            Help = "Five seconds into a track the uncle says \"<artist> - <title>\", read from the file's tags (ID3 in MP3, Vorbis comments in OGG, the INFO list in WAV); a file without them gives its file name. "
                + "Only while the radio is on and you sit in the car, and only when the track reaches those five seconds then.\n\n"
                + "He speaks like in his other lines; with Dialogs continue by themselves the line goes on by itself, with Dialogs hidden for the uncle it is hidden. After the story only with Uncle rides along.",
            Applies = ModApplies.Now,
        };
    }
}
