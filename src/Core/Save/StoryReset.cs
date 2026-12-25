using System;

namespace NorasJalopyMods.Core
{
    // Reset story (Cheats, One time actions): the uncle's story can be played again on an
    // existing save. The game keeps "story finished" in the save entry uncleStoryCompleted (Easy
    // Save 2, one file per entry in the save folder); while it is true the uncle is sent away on
    // every load. A new game deletes that entry, and so does the reset. The diary stamps
    // (stampSave0..5) and uncleTutorialCompleted stay (false would stop the game from saving the car).
    // The reset also puts the save at home, as the pause menu's "save and return home" does
    // (SaveData(3): routeLevel 0, hubSpawn.txt deleted), so the story starts again from Berlin
    // without driving or porting home first.
    public static class StoryReset
    {
        public const string Entry = "uncleStoryCompleted";
        public const string RouteLevel = "routeLevel";
        public const string TownLayout = "hubSpawn.txt";

        public enum Result { Reset, ResetNotHome, NotFinished }

        // Writes through SaveWriter: refused while Jalopy runs, a full backup of the save folder
        // below backupRoot (named by the time) first.
        public static Result Run(string saveDir, string backupRoot, DateTime now)
        {
            SaveGame save = SaveGame.Load(saveDir);
            Result result = Apply(save);
            SaveWriter.Write(save, backupRoot, now, Installer.GameRunning);
            return result;
        }

        // The reset on the save in memory. routeLevel is changed only when it is a single Int32
        // record as the game writes it; otherwise it stays, and so does the town layout.
        public static Result Apply(SaveGame save)
        {
            if (!save.FileExists(Entry)) { return Result.NotFinished; }
            KeepCount(save);
            save.DeleteFile(Entry);
            // The town Fix: Uncle's story skipped by leaving him keeps: the story starts at home.
            if (save.FileExists(FixUncleStoryRules.Key)) { save.DeleteFile(FixUncleStoryRules.Key); }
            return SetRouteLevel(save, 0) ? Result.Reset : Result.ResetNotHome;
        }

        // The story vignettes count every finished story when the game saves it; one finished before
        // they did counts as the first on Normal, as the game side does at the title screen.
        static void KeepCount(SaveGame save)
        {
            Es2Record finished = save.Get(Entry);
            if (finished == null || !finished.IsSingle || finished.Type != Es2ValueType.Boolean || !finished.AsBool()) { return; }
            foreach (string key in AutoStoryVignettesRules.Keys) { if (save.FileExists(key)) { return; } }
            save.Set(AutoStoryVignettesRules.Keys[0], Es2Record.Create("", 1));
        }

        // Whether routeLevel is a file holding one Int32 record with the empty tag.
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
