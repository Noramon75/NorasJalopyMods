using System;

namespace NorasJalopyMods
{
    // Texts of Route info and World info (docs/game/route.md, docs/game/world.md): engine-free,
    // so the app-side tests can check them; the game side passes the values read from RouteGenerator.
    internal static class InfoStrings
    {
        // Map kilometres per route segment (about 1000 units, shown as 70 km; docs/game/car.md).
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

        // The towns by their code: 0 is Berlin (home), 1 to 6 are Hub_CitySpawn.countryHUBCode
        // (Dresden to Istanbul); town k lies in country k - 1, Berlin in Germany.
        static readonly string[] Towns = { "Berlin", "Dresden", "Sturovo", "Letenye", "Dubrovnik", "Malko Tarnovo", "Istanbul" };
        public const int NoTown = -1;

        public static string Town(int code) => code >= 0 && code < Towns.Length ? Towns[code] : null;

        // "Region: <country>", and ", <town>" while the player is in a town; the town also gives
        // the country then, which is certain there (the route level only says where a leg goes).
        public static string Region(int routeLevel, bool drivingTowardsHome, bool borderCrossed, int town = NoTown)
        {
            string name = Town(town);
            if (name == null) { return "Region: " + Country(routeLevel, drivingTowardsHome, borderCrossed); }
            return "Region: " + Countries[Math.Max(0, town - 1)] + ", " + name;
        }

        public static string Economy(int economyState) => "Economy: " + economyState;

        // RouteGenerator.currentWeatherCondition: 0 sun, 1 fog, 2 light rain, 3 heavy rain.
        public static string Weather(int code) => code >= 0 && code < Weathers.Length ? Weathers[code] : "unknown weather";

        // RouteGenerator.currentRoadCondition: 0 good, 1 poor, 2 bad.
        public static string Road(int code) => code >= 0 && code < Roads.Length ? Roads[code] : "unknown road";

        // The kind of a route's stop-off, as the game code identifies it from the spawned prefab
        // (StopOffs in the mod assembly); the index routeNStopOff alone does not tell it.
        public const int PetrolStation = 0;
        public const int Scrapyard = 1;
        public const int UnknownStop = -1;

        // A stop-off exists on routes of more than 3 segments (RouteGenerator.GetRoute*).
        public static string StopOff(int segments, int kind)
        {
            if (segments <= 3) { return "no stop"; }
            return kind == Scrapyard ? "scrapyard" : kind == PetrolStation ? "petrol station" : "unknown stop";
        }

        public static string Route(int routeNumber, int segments, int stopOffKind, int weather, int road)
        {
            return "Route " + routeNumber + ": " + segments * KmPerSegment + " km, "
                + StopOff(segments, stopOffKind) + ", " + Weather(weather) + ", " + Road(road);
        }

        // Shown by World info for a value that is not known (no route chosen).
        public const string Unknown = "–";

        // Colours of the counts, those of Crate and wreck markers (QolLootMarkers): crates yellow,
        // locked crates light blue, wrecks orange.
        public const string CrateColor = "#ffd133";
        public const string LockedCrateColor = "#59bfff";
        public const string WreckColor = "#ff8026";

        // Text in a colour, as rich text (Unity's GUIStyle.richText).
        public static string Tint(string text, string color) => "<color=" + color + ">" + text + "</color>";

        // The text without its colour tags (for the overlay's shadow, drawn in black).
        public static string Plain(string text)
        {
            var sb = new System.Text.StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '<' && (string.CompareOrdinal(text, i, "<color=", 0, 7) == 0 || string.CompareOrdinal(text, i, "</color>", 0, 8) == 0))
                {
                    int end = text.IndexOf('>', i);
                    if (end > i) { i = end; continue; }
                }
                sb.Append(text[i]);
            }
            return sb.ToString();
        }

        // The route lines of World info below Region and Economy. Without a chosen route every value
        // is Unknown; the counts are null until the leg's objects were counted.
        // An unknown stop-off kind shows a dash in both stop-off lines. tinted: the counts in the
        // markers' colours (rich text).
        // The lines of World info: Region, Economy, then RouteLines in their order.
        public enum Line { Region, Economy, Route, FuelStations, Scrapyards, Crates, Wrecks }

        public static string[] RouteLines(bool chosen, int segments, int stopOffKind, int road, int? crates, int? locked, int? wrecks, bool tinted = false)
        {
            Func<string, string, string> tint = (text, color) => tinted ? Tint(text, color) : text;
            bool stop = chosen && segments > 3;
            bool stopKnown = !stop || stopOffKind == PetrolStation || stopOffKind == Scrapyard;
            return new[]
            {
                "Route: " + (chosen ? segments * KmPerSegment + " km, " + Road(road) : Unknown),
                "Petrol stations: " + (chosen && stopKnown ? (stop && stopOffKind == PetrolStation ? "1" : "0") : Unknown),
                "Scrapyards: " + (chosen && stopKnown ? (stop && stopOffKind == Scrapyard ? "1" : "0") : Unknown),
                "Crates: " + (chosen && crates != null && locked != null ? tint(crates.ToString(), CrateColor) + " + " + tint(locked.ToString(), LockedCrateColor) : Unknown),
                "Wrecks: " + (chosen && wrecks != null ? tint(wrecks.ToString(), WreckColor) : Unknown),
            };
        }
    }
}
