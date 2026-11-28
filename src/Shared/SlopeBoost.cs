namespace NorasJalopyMods
{
    // Less slope braking and Minimum uphill speed (docs/driving.md): how much the game's own motor
    // torque is raised uphill. Engine-free so the app-side tests can check it.
    //
    // The first versions added the physical slope force (mass x g x slope) back. The slope read at
    // the wheel jumps on every pothole, kerb, or ridge, and that force is many times the game's
    // small constant drive force, so the car shot forward on every bump and climbed with far too
    // much power (user, test 6, 2026-11-28). Now the slope is smoothed over about a second and the
    // game's torque is only multiplied, with a fixed upper limit.
    internal static class SlopeBoost
    {
        // Below this smoothed slope (sin of the pitch) nothing changes: the roads read about 1 %
        // even where they look flat (log of test 6).
        public const float DeadZone = 0.02f;
        // A single reading counts at most this much, so a kerb cannot dominate the average.
        public const float MaxSample = 0.2f;
        // Time constant of the smoothing in seconds.
        public const float SmoothSeconds = 1f;
        // Less slope braking: torque + 5 x slope, at most +50 % (10 % slope).
        public const float AssistGain = 5f, AssistMax = 0.5f;
        // Minimum uphill speed below MinSpeed km/h: torque + 10 x slope, at most +100 %.
        public const float MinimumGain = 10f, MinimumMax = 1f;
        public const float MinSpeed = 30f;
        // High acceleration (cheat, user test 7, 2026-11-28): three times the game's torque.
        public const float HighAccelerationExtra = 2f;

        // The next smoothed slope from the previous one and this step's reading.
        public static float Smooth(float previous, float sample, float deltaSeconds)
        {
            if (sample > MaxSample) { sample = MaxSample; }
            else if (sample < -MaxSample) { sample = -MaxSample; }
            float k = deltaSeconds / SmoothSeconds;
            if (k > 1f) { k = 1f; } else if (k < 0f) { k = 0f; }
            return previous + (sample - previous) * k;
        }

        // The share added to the game's torque (0.5 = +50 %) for the smoothed slope and speed.
        public static float Extra(bool assist, bool minimum, float speed, float slope)
        {
            if (slope < DeadZone) { return 0f; }
            if (minimum && speed < MinSpeed) { return Clamp(slope * MinimumGain, MinimumMax); }
            if (assist) { return Clamp(slope * AssistGain, AssistMax); }
            return 0f;
        }

        static float Clamp(float value, float max) { return value > max ? max : value; }
    }
}
