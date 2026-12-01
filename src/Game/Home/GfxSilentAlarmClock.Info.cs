namespace NorasJalopyMods
{
    // Catalog entry of GfxSilentAlarmClock, compiled into the app and the game (game side: Home/GfxSilentAlarmClock.cs).
    internal static class GfxSilentAlarmClockInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.SilentAlarmClock, Name = "Silent alarm clock", Tab = ModTab.Graphics, Category = "Sounds",
            Description = "Silences the alarm clock at home when the game starts.",
            // Applies at the next scene: the alarm is set up when the clock starts (AlarmClock.Start).
            Applies = ModApplies.NextScene,
        };
    }
}
