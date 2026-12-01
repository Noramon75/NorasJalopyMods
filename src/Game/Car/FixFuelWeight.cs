namespace NorasJalopyMods
{
    // Fix: Heavier car uses more fuel (key FuelWeightFix): CarPerformance.UpdateFuelEconomy adds
    // totalCarWeight * 0.0125 to actualFuelConsumptionRate, the distance per litre (higher means
    // less fuel), so every kilogram of parts, cargo, and extras made the car more economical. With
    // the fix the weight is subtracted instead (docs/game/car.md).
    public static class FixFuelWeight
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.FuelWeightFix);

        // The constant 0.0125 of "totalCarWeight * 0.0125" in CarPerformance.UpdateFuelEconomy.
        public static float WeightFactor(float factor)
        {
            return on.On ? -factor : factor;
        }
    }
}
