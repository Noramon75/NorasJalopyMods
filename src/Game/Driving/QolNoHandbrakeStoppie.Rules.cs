namespace NorasJalopyMods
{
    // Pure rules of Handbrake does not tip the car (docs/game/driving.md#handbrake-does-not-tip-the-car): when the hold
    // starts, and the pitch rate the car may keep while it lasts.
    internal static class QolNoHandbrakeStoppieRules
    {
        // Speed (km/h) from which leaving driving mode starts the hold; below it the lock gives no
        // stoppie worth holding back, and a car being parked or jacked up is left alone.
        public const float MinSpeed = 10f;
        // Seconds the hold lasts after the stop: the game's stop takes about 0.1 s, the car's
        // springs settle within about 1.5 s.
        public const float HoldTime = 2.5f;
        // Nose-down pitch against the road (degrees) the car may have while held.
        public const float Limit = 1f;
        // Beyond the limit the nose comes back up at least at this rate (rad/s) per radian of excess.
        public const float Return = 5f;

        // Driving mode ended (CarLogic.isDriving went from true to false: the handbrake, or the
        // engine stopped while driving) while the car was at least minSpeed fast.
        public static bool StartsHold(bool wasDriving, bool driving, float speedKmh, float minSpeed)
        {
            return wasDriving && !driving && speedKmh >= minSpeed;
        }

        // pitch: degrees nose down against the road (negative: nose up); rate: rad/s about the car's
        // right axis, positive while the nose goes down; dt: the physics step (s). Returns the rate
        // the car may keep: within the limit at most the rate that reaches the limit in this step,
        // beyond it a nose-up rate that grows with the excess. A lower rate (nose going up) is kept.
        public static float HeldRate(float pitch, float rate, float limit, float back, float dt)
        {
            float room = (limit - pitch) * (float)(System.Math.PI / 180.0);
            float allowed = room > 0f ? (dt > 0f ? room / dt : 0f) : back * room;
            return rate < allowed ? rate : allowed;
        }
    }
}
