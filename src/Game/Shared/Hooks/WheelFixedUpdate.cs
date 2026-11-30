namespace NorasJalopyMods
{
    // Hook after WheelScriptPC.TorqueControle() in WheelScriptPC.FixedUpdate, shared by Less slope
    // braking, Minimum uphill speed, and High acceleration (Driving/HelperSlopeBoost).
    public static class WheelFixedUpdate
    {
        // Right after WheelScriptPC.TorqueControle() in WheelScriptPC.FixedUpdate.
        public static void After(WheelScriptPC wheel)
        {
            if (QolSlopeAssist.on == null) { QolSlopeAssist.on = Settings.On(ModKeys.SlopeAssist); }
            if (QolMinUphillSpeed.minSpeed == null) { QolMinUphillSpeed.minSpeed = Settings.On(ModKeys.MinUphillSpeed); }
            if (CheatHighAcceleration.high == null) { CheatHighAcceleration.high = Settings.On(ModKeys.HighAcceleration); }
            if ((!QolSlopeAssist.on.Value && !QolMinUphillSpeed.minSpeed.Value && !CheatHighAcceleration.high.Value) || (object)wheel == null) { return; }
            HelperSlopeBoost.Apply(wheel);
        }
    }
}
