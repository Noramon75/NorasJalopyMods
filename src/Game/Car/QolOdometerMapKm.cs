namespace NorasJalopyMods
{
    // Map distance on odometer (opt-in, made for the odometer as the project rules require): the
    // odometer shows units / 32 (about 31 per 1000-unit segment), the map 70 per segment; with the
    // mod the divisor is MapDivisor, so a route adds about its map km.
    public static class QolOdometerMapKm
    {
        // From a measurement: a 210 km route added about 120 km, so 32 / 1.75.
        public const float MapDivisor = 22f;
        static bool? map;

        // The constant 32 (units per odometer km) in CarLogic.UpdateOdometer / SetOdometerUp and in
        // the "+ 32" update checks of CarControleScript.
        public static float Divisor(float divisor)
        {
            if (map == null) { map = Settings.On(ModKeys.OdometerMapKm); }
            return map.Value ? MapDivisor : divisor;
        }
    }
}
