using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Silent alarm clock: the clock at home does not ring when the game starts.
    public static class GfxSilentAlarmClock
    {
        static bool? silentAlarm;

        // Replaces clock.AlarmGo() in AlarmClock.Start (the clock at home rings when the game starts).
        // Nothing is saved, so the game's own state stays as it is.
        public static void Alarm(AlarmClock clock)
        {
            if (silentAlarm == null) { silentAlarm = Settings.On(ModKeys.SilentAlarmClock); }
            if (!silentAlarm.Value) { clock.AlarmGo(); return; }
            Log(Level.Info, "Silent alarm clock: the alarm did not ring");
        }
    }
}
