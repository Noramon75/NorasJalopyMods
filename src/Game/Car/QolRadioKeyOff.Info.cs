namespace NorasJalopyMods
{
    // Catalog entry of QolRadioKeyOff, compiled into the app and the game (game side: Radio/QolRadioKeyOff.cs).
    internal static class QolRadioKeyOffInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RadioKeyOff, Name = "Radio stays on with the engine off", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Turning the engine off with the key no longer switches the radio off. It plays until you switch it off yourself or the battery is empty.",
            Help = "The game switches the radio off whenever the engine is turned off by the key (also after a failed start or when the engine is taken out). With this mod the radio keeps playing then, as long as the battery is installed and has charge.\n\n"
                + "With the engine off the radio drains the battery, as in the game (1.5 charge per minute, like the lights and the wipers); with the engine running it costs nothing. An empty battery switches the radio off by itself, as it does in the game. Switch the radio off with its knob (or the Extra key bindings key) so it does not run the battery down.",
            Applies = ModApplies.Now,
        };
    }
}
