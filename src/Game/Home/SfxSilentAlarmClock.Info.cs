namespace NorasJalopyMods
{
    // Catalog entry of SfxSilentAlarmClock, compiled into the app and the game (game side: Home/SfxSilentAlarmClock.cs).
    internal static class SfxSilentAlarmClockInfo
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
