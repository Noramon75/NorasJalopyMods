namespace NorasJalopyMods
{
    // Uphill speed kept at about 30 km/h: below 30 km/h the car gets up to twice the power uphill
    // (HelperSlopeBoost, HelperSlopeBoostRules).
    public static class QolMinUphillSpeed
    {
        internal static readonly ModSwitch minSpeed = new ModSwitch(ModKeys.MinUphillSpeed);
    }
}
