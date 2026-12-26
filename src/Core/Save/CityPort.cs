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
    // The uncle does not come along: his town (Fix: Uncle's story skipped by leaving him) stays, and
    // a save without one gets the town it was in, so the player has to pick him up there. Otherwise a
    // port to the last town and one drive would finish his story.
    public static class CityPort
    {
        // Indexed by routeLevel.
        public static readonly string[] Towns = { "Berlin (home)", "Dresden", "Sturovo", "Letenye", "Dubrovnik", "Malko Tarnovo", "Istanbul" };

        // Saved true once the uncle's tutorial at home is done; before that the game does not save
        // the car (SaveData), so a port would skip the tutorial without a car to drive on with.
        public const string TutorialEntry = "uncleTutorialCompleted";

        public const string RouteLevel = "routeLevel";
        public const string TownLayout = "hubSpawn.txt";

        public enum Result { Ported, TutorialNotDone, UnknownRouteLevel }

        // Writes through SaveWriter: refused while Jalopy runs, a full backup of the save folder
        // below backupRoot (named by the time) first.
        public static Result Run(string saveDir, string backupRoot, DateTime now, int routeLevel)
        {
            SaveGame save = SaveGame.Load(saveDir);
            Result result = Apply(save, routeLevel);
            SaveWriter.Write(save, backupRoot, now, Installer.GameRunning);
            return result;
        }

        public static Result Apply(SaveGame save, int routeLevel)
        {
            if (routeLevel < 0 || routeLevel >= Towns.Length) { throw new ArgumentOutOfRangeException(nameof(routeLevel)); }
            Es2Record tutorial = save.Get(TutorialEntry);
            if (tutorial == null || !tutorial.IsSingle || tutorial.Type != Es2ValueType.Boolean || !tutorial.AsBool()) { return Result.TutorialNotDone; }
            int left = RouteLevelWritable(save) ? save.Get(RouteLevel).AsInt() : 0;
            if (!SetRouteLevel(save, routeLevel)) { return Result.UnknownRouteLevel; }
            KeepUncle(save, left);
            return Result.Ported;
        }

        // The uncle stays where he was: a save without his town gets the one it was in.
        internal static void KeepUncle(SaveGame save, int left)
        {
            if (!save.FileExists(FixUncleStoryRules.Key)) { save.Set(FixUncleStoryRules.Key, Es2Record.Create("", left)); }
        }

        // Whether routeLevel is a file holding one Int32 record with the empty tag, as the game writes it.
        internal static bool RouteLevelWritable(SaveGame save)
        {
            Es2File file = save.GetFile(RouteLevel);
            return file != null && file.Records.Count == 1 && file.Records[0].Tag == "" && file.Records[0].IsSingle && file.Records[0].Type == Es2ValueType.Int32;
        }

        // Puts the save in the town of the route level (0 home .. 6 Istanbul) as the game's own
        // "save and return home" does for 0: routeLevel is written, and hubSpawn.txt (the saved town
        // layouts and the motel room, which belong to the town left) is deleted, so the game builds
        // the town afresh. False, with nothing changed, when routeLevel is missing or of another shape.
        internal static bool SetRouteLevel(SaveGame save, int level)
        {
            if (!RouteLevelWritable(save)) { return false; }
            save.Set(RouteLevel, save.Get(RouteLevel).With(level));
            if (save.FileExists(TownLayout)) { save.DeleteFile(TownLayout); }
            return true;
        }
    }
}
