namespace NorasJalopyMods
{
    // Rules of QolStableMotelPrices, shared by the game side and the tests.
    internal static class QolStableMotelPricesRules
    {
        // What MotelLogic.SetMotelPrice adds to the base price for RouteGenerator.routeLevel:
        // 5 per level above 1, nothing at levels 0 and 1 or outside the game's six levels.
        internal static int GameSurcharge(int routeLevel) =>
            routeLevel >= 2 && routeLevel <= 6 ? 5 * (routeLevel - 1) : 0;

        // What the mod adds for the town's country (Hub_CitySpawn.countryHUBCode, 1 Germany to
        // 6 Turkey): the game's surcharge on the way out, where routeLevel is one country behind,
        // so Dresden and Sturovo add nothing, Letenye 5, up to Istanbul 20.
        internal static int TownSurcharge(int country) =>
            country >= 3 && country <= 6 ? 5 * (country - 2) : 0;

        // The change to roomPrice before the game adds its surcharge.
        internal static int Correction(int routeLevel, int country) =>
            TownSurcharge(country) - GameSurcharge(routeLevel);
    }
}
