namespace NorasJalopyMods
{
    // Slopes brake less and Uphill speed kept at about 30 km/h (driving mods, opt-in): the game drives the car
    // with a constant motor torque per driven wheel (WheelScriptPC.TorqueControle, no gearbox), so
    // even small inclines eat most of it. After the game set the torque, uphill and with throttle
    // only, it is raised by a share from HelperSlopeBoostRules (at most +50 % or +100 %). On the flat nothing
    // changes, and above the game's speed limit the game sets no positive torque, so the top speed
    // stays as it is.
    // The torque mechanism is HelperSlopeBoost, its hook WheelFixedUpdate.
    public static class QolSlopeAssist
    {
        internal static readonly ModSwitch on = new ModSwitch(ModKeys.SlopeAssist);
    }
}
