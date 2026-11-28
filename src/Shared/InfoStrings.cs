namespace NorasJalopyMods
{
    // Texts of Route info and Info text (docs/border-and-money.md, docs/information.md): engine-free,
    // so the app-side tests can check them; the game side passes the values read from RouteGenerator.
    internal static class InfoStrings
    {
        // Map kilometres per route segment (about 1000 units, shown as 70 km; docs/driving.md).
        public const int KmPerSegment = 70;

        static readonly string[] Countries = { "Germany", "Czechoslovakia", "Hungary", "Yugoslavia", "Bulgaria", "Turkey" };
        static readonly string[] Weathers = { "sun", "fog", "light rain", "heavy rain" };
        static readonly string[] Roads = { "good road", "poor road", "bad road" };

        // Country code as Store.SetValues derives it: routeLevel on the way out, routeLevel - 1
        // on the way home; clamped, because the game counts one level further at the last border.
        public static string Country(int routeLevel, bool drivingTowardsHome)
        {
            int code = drivingTowardsHome ? routeLevel - 1 : routeLevel;
            if (code < 0) { code = 0; }
            if (code >= Countries.Length) { code = Countries.Length - 1; }
            return Countries[code];
        }

        public static string Region(int routeLevel, bool drivingTowardsHome) => "Region: " + Country(routeLevel, drivingTowardsHome);

        public static string Economy(int economyState) => "Economy: " + economyState;

        // RouteGenerator.currentWeatherCondition: 0 sun, 1 fog, 2 light rain, 3 heavy rain.
        public static string Weather(int code) => code >= 0 && code < Weathers.Length ? Weathers[code] : "unknown weather";

        // RouteGenerator.currentRoadCondition: 0 good, 1 poor, 2 bad.
        public static string Road(int code) => code >= 0 && code < Roads.Length ? Roads[code] : "unknown road";

        // A stop-off exists on routes of more than 3 segments (RouteGenerator.GetRoute*); the
        // object it spawns is stopOffObjects[routeNStopOff], and the scrapyard sign of the game
        // (GerSignageHack) is chosen when that value is 1, so 0 is the petrol station.
        public static string StopOff(int segments, int stopOff)
        {
            if (segments <= 3) { return "no stop"; }
            return stopOff == 1 ? "scrapyard" : "petrol station";
        }

        public static string Route(int routeNumber, int segments, int stopOff, int weather, int road)
        {
            return "Route " + routeNumber + ": " + segments * KmPerSegment + " km (" + segments + " segments), "
                + StopOff(segments, stopOff) + ", " + Weather(weather) + ", " + Road(road);
        }
    }
}
