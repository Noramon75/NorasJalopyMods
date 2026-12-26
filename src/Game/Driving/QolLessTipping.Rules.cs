namespace NorasJalopyMods
{
    // Pure rule of Tipping reduced in fast bends (docs/game/driving.md#tipping-reduced-in-fast-bends): the
    // angular acceleration about the car's long axis that holds back its roll against the road.
    internal static class QolLessTippingRules
    {
        // Roll against the road (degrees) the car may have freely: its own lean in a hard bend stays
        // below it; beyond it the hold-back starts, growing with the excess.
        public const float Limit = 5f;
        // Angular acceleration (rad/s^2) per radian of roll beyond the limit, and per rad/s of roll
        // speed while beyond it (damping, so the car does not swing back).
        public const float Stiffness = 60f;
        public const float Damping = 8f;
        // At most this angular acceleration (rad/s^2), so a hard knock still moves the car.
        public const float MaxAcceleration = 25f;

        // roll: degrees, positive leaning to one side; rate: rad/s about the same axis, positive
        // rolling further to that side. Returns rad/s^2 about that axis, against the roll; 0 while the
        // roll is within the limit.
        public static float Correction(float roll, float rate, float limit, float stiffness, float damping, float max)
        {
            float excess = System.Math.Abs(roll) - limit;
            if (excess <= 0f) { return 0f; }
            float sign = roll > 0f ? 1f : -1f;
            // Damping only against rolling further out; rolling back towards the limit is left free.
            float outward = rate * sign > 0f ? rate * sign : 0f;
            float a = stiffness * excess * (float)(System.Math.PI / 180.0) + damping * outward;
            if (a > max) { a = max; }
            return -sign * a;
        }
    }
}
