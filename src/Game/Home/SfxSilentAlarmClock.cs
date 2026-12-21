using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Alarm clock silent: the clock at home does not ring when the game starts.
    public static class SfxSilentAlarmClock
    {
        static readonly ModSwitch silentAlarm = new ModSwitch(ModKeys.SilentAlarmClock);

        // Replaces clock.AlarmGo() in AlarmClock.Start (the clock at home rings when the game starts).
        // Nothing is saved, so the game's own state stays as it is.
        public static void Alarm(AlarmClock clock)
        {
            if (!silentAlarm.On) { clock.AlarmGo(); return; }
            Log(Level.Info, "Alarm clock silent: the alarm did not ring");
        }
    }
}
