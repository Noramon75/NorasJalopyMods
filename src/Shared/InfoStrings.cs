namespace NorasJalopyMods
{
    // Texts of Route info and World info (docs/border-and-money.md, docs/information.md): engine-free,
    // so the app-side tests can check them; the game side passes the values read from RouteGenerator.
    internal static class InfoStrings
    {
        // Map kilometres per route segment (about 1000 units, shown as 70 km; docs/driving.md).
        public const int KmPerSegment = 70;

        static readonly string[] Countries = { "Germany", "Czechoslovakia", "Hungary", "Yugoslavia", "Bulgaria", "Turkey" };
        static readonly string[] Weathers = { "sun", "fog", "light rain", "heavy rain" };
        static readonly string[] Roads = { "good road", "poor road", "bad road" };

        // The country the player is in. The game counts routeLevel up when the player sleeps in a
        // town on the way out (BedLogic), so it names the destination of the next leg, and on the
        // way out that leg starts with the border at the town's exit: until that border is crossed
        // the player is still in country routeLevel - 1 (Tarnovo showed
        // Turkey). On the way home the shops use routeLevel - 1 (Store.SetValues); that stays.
        // Clamped, because the game counts one level further at the end of the way out.
        public static string Country(int routeLevel, bool drivingTowardsHome, bool borderCrossed)
        {
            int code = drivingTowardsHome || !borderCrossed ? routeLevel - 1 : routeLevel;
            if (code < 0) { code = 0; }
            if (code >= Countries.Length) { code = Countries.Length - 1; }
            return Countries[code];
        }

        public static string Region(int routeLevel, bool drivingTowardsHome, bool borderCrossed) => "Region: " + Country(routeLevel, drivingTowardsHome, borderCrossed);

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
            return "Route " + routeNumber + ": " + segments * KmPerSegment + " km, "
                + StopOff(segments, stopOff) + ", " + Weather(weather) + ", " + Road(road);
        }

        // Shown by World info for a value that is not known (no route chosen).
        public const string Unknown = "–";

        // The route lines of World info below Region and Economy. Without a chosen route every value
        // is Unknown; the counts are null until the leg's objects were counted.
        public static string[] RouteLines(bool chosen, int segments, int stopOff, int road, int? crates, int? locked, int? wrecks)
        {
            bool stop = chosen && segments > 3;
            return new[]
            {
                "Route: " + (chosen ? segments * KmPerSegment + " km, " + Road(road) : Unknown),
                "Fuel stations: " + (chosen ? (stop && stopOff != 1 ? "1" : "0") : Unknown),
                "Scrapyards: " + (chosen ? (stop && stopOff == 1 ? "1" : "0") : Unknown),
                "Crates: " + (chosen && crates != null && locked != null ? crates + " + " + locked : Unknown),
                "Wrecks: " + (chosen && wrecks != null ? wrecks.ToString() : Unknown),
            };
        }
    }
}
