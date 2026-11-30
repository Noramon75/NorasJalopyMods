using System;

namespace NorasJalopyMods.Core
{
    // Port to city (Cheats, One time actions): moves the save once to a town of the route. The
    // game decides where the player wakes from the save entry routeLevel alone (0 home in Berlin,
    // 1 Dresden .. 6 Istanbul; mainMenu.LoadLevelGeneration). A load at routeLevel k builds town k,
    // wakes the player in its motel, parks the car in front of it, and puts the uncle there unless
    // his story is over (BedLogic.WakeUpFromLoad), the same as loading a morning save in that town.
    // The direction is not saved; after a load the trip always goes on away from home.
    // The port writes routeLevel and deletes hubSpawn.txt, as the game's "save and return home"
    // does for home: the town layouts and the motel room in that file belong to the town left (a
    // stale room number could point past the new motel's rooms), and the game builds the new town
    // afresh. Everything else (car, money, inventory, day, story entries) stays.
    public static class CityPort
    {
        // Indexed by routeLevel.
        public static readonly string[] Towns = { "Berlin (home)", "Dresden", "Sturovo", "Letenye", "Dubrovnik", "Malko Tarnovo", "Istanbul" };

        // Saved true once the uncle's tutorial at home is done; before that the game does not save
        // the car (SaveData), so a port would skip the tutorial without a car to drive on with.
        public const string TutorialEntry = "uncleTutorialCompleted";

        public enum Result { Ported, TutorialNotDone, UnknownRouteLevel }

        // Copies routeLevel and hubSpawn.txt into the backup folder below backupRoot (named by the
        // time) before the change, so the port can be undone by copying them back.
        public static Result Run(string saveDir, string backupRoot, DateTime now, int routeLevel)
        {
            if (routeLevel < 0 || routeLevel >= Towns.Length) { throw new ArgumentOutOfRangeException(nameof(routeLevel)); }
            if (!SaveEntries.IsTrue(saveDir, TutorialEntry)) { return Result.TutorialNotDone; }
            if (!SaveEntries.RouteLevelWritable(saveDir)) { return Result.UnknownRouteLevel; }
            SaveEntries.Backup(saveDir, backupRoot, now, SaveEntries.RouteLevel, SaveEntries.TownLayout);
            SaveEntries.SetRouteLevel(saveDir, routeLevel);
            return Result.Ported;
        }
    }
}
