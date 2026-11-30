namespace NorasJalopyMods
{
    // Odometer fix (opt-in, made for the odometer as the project rules require): the game sums the driven distance in the float CarControleScript.totalDistance;
    // above about 8.4 million units (262,144 on the odometer) per-frame steps below half a unit are
    // lost, above 16.8 million (524,288) steps below one unit, so the odometer stops. The sum is
    // kept in a double here; the game's float only receives it (for display and the save).
    public static class FixOdometer
    {
        static bool? fix;
        static double exact;
        static float lastWritten = float.NaN;

        // Replaces "totalDistance + step" in CarControleScript.CalculateOdometer.
        public static float Add(float total, float step)
        {
            if (fix == null) { fix = Settings.On(ModKeys.OdometerFix); }
            if (!fix.Value) { return total + step; }
            return Accumulate(total, step);
        }

        // The double sum; a total the mod did not write (loading, a new game) starts it anew.
        public static float Accumulate(float total, float step)
        {
            if (total != lastWritten) { exact = total; }
            exact += step;
            lastWritten = (float)exact;
            return lastWritten;
        }
    }
}
