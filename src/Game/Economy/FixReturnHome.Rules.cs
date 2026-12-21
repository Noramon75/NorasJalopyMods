namespace NorasJalopyMods
{
    // Fix: Returning home takes no time (game side: Economy/FixReturnHome.cs): how many days the
    // return home from the pause menu counts. Engine-free so the app-side tests can check it.
    internal static class FixReturnHomeRules
    {
        // The towns by code (InfoStrings.Town): 0 Berlin, 1 Dresden .. 6 Istanbul, as the route
        // levels.
        public const int Berlin = 0, LastTown = 6;

        // Half a day per town from Berlin, rounded up: Berlin 0, Dresden and Sturovo 1, Letenye and
        // Dubrovnik 2, Malko Tarnovo and Istanbul 3.
        public static int DaysFrom(int town)
        {
            if (town <= Berlin) { return 0; }
            return (System.Math.Min(town, LastTown) + 1) / 2;
        }

        // The town a leg goes to: RouteGenerator.routeLevel is the town it starts from, the next
        // one on the way out, the previous one on the way home.
        public static int Destination(int routeLevel, bool drivingTowardsHome)
        {
            int town = drivingTowardsHome ? routeLevel - 1 : routeLevel + 1;
            return System.Math.Max(Berlin, System.Math.Min(LastTown, town));
        }

        // The days for a player in a town (townOfPlayer 0 to 6) or on the road (a negative code):
        // the town he is in counts, on the road the destination.
        public static int Days(int townOfPlayer, int routeLevel, bool drivingTowardsHome)
        {
            return DaysFrom(townOfPlayer >= Berlin ? townOfPlayer : Destination(routeLevel, drivingTowardsHome));
        }
    }
}
