using System;
using System.IO;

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
        public const string RouteLevel = SaveEntries.RouteLevel;
        public const string TownLayout = SaveEntries.TownLayout;

        public enum Result { Reset, ResetNotHome, NotFinished }

        // Copies the entries into a new backup folder below backupRoot (named by the time) first, so
        // the reset can be undone by copying them back. routeLevel is changed only when it is an
        // Int32 record of the exact shape the game writes; otherwise it stays, and so does the
        // town layout.
        public static Result Run(string saveDir, string backupRoot, DateTime now)
        {
            string entry = Path.Combine(saveDir, Entry);
            if (!File.Exists(entry)) { return Result.NotFinished; }
            SaveEntries.Backup(saveDir, backupRoot, now, Entry, RouteLevel, TownLayout);
            File.Delete(entry);
            return SaveEntries.SetRouteLevel(saveDir, 0) ? Result.Reset : Result.ResetNotHome;
        }
    }
}
