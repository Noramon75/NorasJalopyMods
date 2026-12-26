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
            Help = "He speaks five seconds into a track, while the radio is on and you sit in the car. A file without artist and title gives its file name.\n\nAfter the story only with Uncle rides along; not with Dialogs hidden: uncle.",
            Applies = ModApplies.Now,
        };
    }
}
