namespace NorasJalopyMods
{
    // The rules of Fix: Uncle's story skipped by leaving him, engine-free for the tests. A town is
    // the route level of its night: 0 home (Berlin), 1 Dresden .. 6 Istanbul
    // (Hub_CitySpawn.countryHUBCode of a town, routeLevel after the night or a load).
    internal static class FixUncleStoryRules
    {
        // The save entry (one file in the game's save folder, as Easy Save 2 writes a key without a
        // tag): the town where the uncle was last at the motel with the player.
        internal const string Key = "norasUncleTown";

        // The uncle counts as hidden below this height (the game parks him at y -1000).
        internal const float HiddenBelow = -500f;

        // Whether the uncle is kept away in this town: only with a stored town other than this one,
        // and never after the story (Uncle back at home and Uncle rides along handle him then). A
        // missing entry changes nothing.
        public static bool Hides(bool goneForever, bool hasStored, int stored, int town)
        {
            return !goneForever && hasStored && stored != town;
        }

        // Whether the uncle spent the night with the player: he travels (not "at home", which a
        // load sets until he joins again), is not hidden, and lies on the bed, sits in the car, or
        // is in reach of the town's motel.
        public static bool WithPlayer(bool atHome, float height, bool bedTime, bool inCar, bool nearMotel)
        {
            return !atHome && height > HiddenBelow && (bedTime || inCar || nearMotel);
        }

        // Whether the uncle comes along when the player returns home from the pause menu or by the
        // travel book's restart: only when he travels with the player. Waiting to be asked along, also in the
        // player's town, he stays there.
        public static bool ComesHome(bool goneForever, bool withPlayer)
        {
            return !goneForever && withPlayer;
        }

        // The hour until which the uncle comes out when the player arrives at his motel; later he
        // shows up only after a night there.
        internal const float LatestHour = 10f;

        // Whether the hidden uncle is in this town at all (after a night at its motel he comes out).
        public static bool WaitsHere(bool goneForever, bool hasStored, int stored, int town, float height)
        {
            return !goneForever && hasStored && stored == town && height <= HiddenBelow;
        }

        // Whether the player's arrival at a motel brings the hidden uncle out there. Once he stands
        // there he stays, whatever the hour.
        public static bool PicksUp(bool goneForever, bool hasStored, int stored, int town, float height, float hour)
        {
            return WaitsHere(goneForever, hasStored, stored, town, height) && hour < LatestHour;
        }
    }
}
