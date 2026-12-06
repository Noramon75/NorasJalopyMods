namespace NorasJalopyMods
{
    // Fix: Heavy rain on route 2 and in Turkey (key RouteWeatherFix). Two slips in the route
    // weather of RouteGenerator (docs/game/route.md): in GetRoute2 heavy rain is written into
    // route3WeatherCode, so route 2 keeps the weather code of an earlier route while its map icon
    // shows heavy rain; and on the last legs in Turkey (route level 5 outbound, 6 homebound)
    // heavyRainChance is 10, below the light rain threshold of 95, so rolls 96 to 100 match no
    // weather (the code and the icon stay as they were). With the fix route 2 gets its own code
    // and those rolls give heavy rain, up to the roll of 100 as on the other legs.
    public static class FixRouteWeather
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.RouteWeatherFix);

        // The "ldc.i4.s 10" stored into heavyRainChance for Turkey in GetPrecipitation.
        public static int HeavyRain(int chance)
        {
            return on.On ? 100 : chance;
        }

        // Whether the heavy rain branch of GetRoute2 writes route 2's own code (the field is private,
        // so the patch stores it).
        public static bool Route2Own()
        {
            return on.On;
        }
    }
}
