namespace NorasJalopyMods
{
    // Hook after WheelScriptPC.TorqueControle() in WheelScriptPC.FixedUpdate, shared by
    // Slopes brake less, Uphill speed kept at about 30 km/h, and Acceleration boosted (Driving/HelperSlopeBoost).
    public static class WheelFixedUpdate
    {
        // Right after WheelScriptPC.TorqueControle() in WheelScriptPC.FixedUpdate.
        public static void After(WheelScriptPC wheel)
        {
            if ((!QolSlopeAssist.on.On && !QolMinUphillSpeed.minSpeed.On && !CheatHighAcceleration.Active) || (object)wheel == null) { return; }
            HelperSlopeBoost.Apply(wheel);
        }
    }
}
