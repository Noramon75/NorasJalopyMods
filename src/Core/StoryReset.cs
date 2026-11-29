using System;
using System.IO;

namespace NorasJalopyMods.Core
{
    // Reset story (Cheats, a button; user, 2026-11-29): the uncle's story can be played again on an
    // existing save. The game keeps "story finished" in the save entry uncleStoryCompleted (Easy
    // Save 2, one file per entry in the save folder); while it is true the uncle is sent away on
    // every load. A new game deletes that entry, and so does the reset. The diary stamps
    // (stampSave0..5) and uncleTutorialCompleted stay (false would stop the game from saving the car).
    // The reset also puts the save at home, as the pause menu's "save and return home" does
    // (SaveData(3): routeLevel 0, hubSpawn.txt deleted), so the story starts again from Berlin
    // without driving or porting home first (user, 2026-11-29).
    public static class StoryReset
    {
        public const string Entry = "uncleStoryCompleted";
        public const string RouteLevel = "routeLevel";
        public const string TownLayout = "hubSpawn.txt";

        public enum Result { Reset, ResetNotHome, NotFinished }

        // Moves the entries into a new backup folder below backupRoot (named by the time), so the
        // reset can be undone by copying them back.
        public static Result Run(string saveDir, string backupRoot, DateTime now)
        {
            string entry = Path.Combine(saveDir, Entry);
            if (!File.Exists(entry)) { return Result.NotFinished; }
            string backup = Path.Combine(backupRoot, now.ToString("yyyy-MM-dd_HHmmss"));
            Directory.CreateDirectory(backup);
            foreach (string name in new[] { Entry, RouteLevel, TownLayout })
            {
                string file = Path.Combine(saveDir, name);
                if (File.Exists(file)) { File.Copy(file, Path.Combine(backup, name), true); }
            }
            File.Delete(entry);
            return MoveHome(saveDir) ? Result.Reset : Result.ResetNotHome;
        }

        // routeLevel is a single Easy Save 2 record of an Int32: 0x7E, an empty tag, the length 10,
        // 0xFF, the type hash of System.Int32, the value, 0x7B (16 bytes). Only that exact shape is
        // changed; anything else stays as it is, and then the town layout stays too.
        static bool MoveHome(string saveDir)
        {
            string file = Path.Combine(saveDir, RouteLevel);
            if (!File.Exists(file)) { return false; }
            byte[] data = File.ReadAllBytes(file);
            if (!IsInt32Record(data)) { return false; }
            data[11] = 0; data[12] = 0; data[13] = 0; data[14] = 0;
            FileUtil.WriteAtomic(file, data);
            string layout = Path.Combine(saveDir, TownLayout);
            if (File.Exists(layout)) { File.Delete(layout); }
            return true;
        }

        static readonly byte[] Int32Head = { 0x7E, 0x00, 0x0A, 0x00, 0x00, 0x00, 0xFF, 0x56, 0x08, 0xA8, 0xE2 };

        internal static bool IsInt32Record(byte[] data)
        {
            if (data.Length != 16 || data[15] != 0x7B) { return false; }
            for (int i = 0; i < Int32Head.Length; i++)
            {
                if (data[i] != Int32Head[i]) { return false; }
            }
            return true;
        }
    }
}
