namespace NorasJalopyMods
{
    // Pure rules of Car never tips over (docs/game/driving.md#car-never-tips-over).
    internal static class QolNoTippingRules
    {
        // The pull back towards the roll limit may be stronger than Less tipping's (rad/s^2).
        public const float MaxAcceleration = 60f;

        // roll: degrees, positive leaning to one side; rate: rad/s about the same axis, positive
        // rolling further to that side. Returns the part of rate that rolls the car further out
        // while it is beyond the limit (to be taken out), else 0.
        public static float OutwardRate(float roll, float rate, float limit)
        {
            if (System.Math.Abs(roll) <= limit) { return 0f; }
            return rate * (roll > 0f ? 1f : -1f) > 0f ? rate : 0f;
        }
    }
}
