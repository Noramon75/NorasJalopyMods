namespace NorasJalopyMods
{
    // Hook after WheelScriptPC.TorqueControle() in WheelScriptPC.FixedUpdate, shared by Less slope
    // braking, Minimum uphill speed, and High acceleration (Driving/HelperSlopeBoost).
    public static class WheelFixedUpdate
    {
        // Right after WheelScriptPC.TorqueControle() in WheelScriptPC.FixedUpdate.
        public static void After(WheelScriptPC wheel)
        {
            if ((!QolSlopeAssist.on.On && !QolMinUphillSpeed.minSpeed.On && !CheatHighAcceleration.high.On) || (object)wheel == null) { return; }
            HelperSlopeBoost.Apply(wheel);
        }
    }
}
