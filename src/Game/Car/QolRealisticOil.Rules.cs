namespace NorasJalopyMods
{
    // Oil behaves more realistically: the effects of the oil in the fuel (EngineComponent.fuelMix of the tank:
    // 0 none, 1 lean, 2 optimal, 3 rich) as factors on top of the value without the mix. The game's
    // factors (CarPerformance.UpdateFuelEconomy, UpdatePerformanceTopSpeed,
    // UpdatePerformanceAcceleration, game 1.0) reward no oil; the mod's put lean ahead on range and
    // rich ahead on power, with no oil the weakest. Engine-free, so the tests can run it.
    internal static class QolRealisticOilRules
    {
        // Distance per litre (actualFuelConsumptionRate; higher = less fuel).
        internal static readonly float[] GameRange = { 0.2f, 0.1f, 0f, -0.1f };
        internal static readonly float[] Range = { 0f, 0.2f, 0.1f, -0.1f };
        // Top speed (actualTopSpeed).
        internal static readonly float[] GameTopSpeed = { 0.05f, 0.025f, 0f, -0.15f };
        internal static readonly float[] TopSpeed = { -0.15f, 0f, 0.025f, 0.05f };
        // The acceleration value (actualAcceleration; lower = quicker, the torque is 90 / value).
        internal static readonly float[] GameAcceleration = { -0.2f, -0.1f, 0f, 0.1f };
        internal static readonly float[] Acceleration = { 0.1f, 0f, -0.1f, -0.2f };

        // The value the game computed with its factor for the mix, given the mod's factor instead.
        internal static float Rescale(float value, int mix, float[] game, float[] wanted)
        {
            if (mix < 0 || mix >= game.Length) { return value; }
            return value / (1f + game[mix]) * (1f + wanted[mix]);
        }
    }
}
