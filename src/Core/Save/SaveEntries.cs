using System;
using System.IO;

namespace NorasJalopyMods.Core
{
    // Shared by the one-time actions on the save (Reset story, Port to city). The game saves with
    // Easy Save 2: one file per entry in the save folder, a record each (0x7E, tag, length, 0xFF,
    // the type hash, the value, 0x7B). Only records of the exact expected shape are read or changed.
    internal static class SaveEntries
    {
        public const string RouteLevel = "routeLevel";
        public const string TownLayout = "hubSpawn.txt";

        // A single Int32 record with an empty tag: length 10, type hash of System.Int32 (16 bytes).
        static readonly byte[] Int32Head = { 0x7E, 0x00, 0x0A, 0x00, 0x00, 0x00, 0xFF, 0x56, 0x08, 0xA8, 0xE2 };
        // A single Boolean record with an empty tag: length 7, type hash of System.Boolean (13 bytes).
        static readonly byte[] BoolHead = { 0x7E, 0x00, 0x07, 0x00, 0x00, 0x00, 0xFF, 0x9C, 0x7C, 0x4D, 0xAD };

        public static bool IsInt32Record(byte[] data) => data.Length == 16 && data[15] == 0x7B && StartsWith(data, Int32Head);

        // True only for a Boolean record holding true.
        public static bool IsTrue(string saveDir, string entry)
        {
            string file = Path.Combine(saveDir, entry);
            if (!File.Exists(file)) { return false; }
            byte[] data = File.ReadAllBytes(file);
            return data.Length == 13 && data[12] == 0x7B && data[11] == 1 && StartsWith(data, BoolHead);
        }

        // Whether routeLevel exists in the shape SetRouteLevel can change.
        public static bool RouteLevelWritable(string saveDir)
        {
            string file = Path.Combine(saveDir, RouteLevel);
            return File.Exists(file) && IsInt32Record(File.ReadAllBytes(file));
        }

        // Puts the save in the town of the route level (0 home .. 6 Istanbul) as the game's own
        // "save and return home" does for 0: routeLevel is written, and hubSpawn.txt (the saved town
        // layouts and the motel room, which belong to the town left) is deleted, so the game builds
        // the town afresh. False, with nothing changed, when routeLevel is missing or of another shape.
        public static bool SetRouteLevel(string saveDir, int level)
        {
            string file = Path.Combine(saveDir, RouteLevel);
            if (!File.Exists(file)) { return false; }
            byte[] data = File.ReadAllBytes(file);
            if (!IsInt32Record(data)) { return false; }
            byte[] value = BitConverter.GetBytes(level);
            if (!BitConverter.IsLittleEndian) { Array.Reverse(value); }
            Array.Copy(value, 0, data, 11, 4);
            FileUtil.WriteAtomic(file, data);
            string layout = Path.Combine(saveDir, TownLayout);
            if (File.Exists(layout)) { File.Delete(layout); }
            return true;
        }

        // Copies the entries that exist into backupRoot\<yyyy-MM-dd_HHmmss>, so a change can be undone
        // by copying them back. A file already in that folder is kept: when several actions run in
        // one Apply (same time), the backup holds the save as it was before the first one.
        public static void Backup(string saveDir, string backupRoot, DateTime now, params string[] entries)
        {
            string backup = Path.Combine(backupRoot, now.ToString("yyyy-MM-dd_HHmmss"));
            Directory.CreateDirectory(backup);
            foreach (string name in entries)
            {
                string file = Path.Combine(saveDir, name);
                string target = Path.Combine(backup, name);
                if (File.Exists(file) && !File.Exists(target)) { File.Copy(file, target); }
            }
        }

        static bool StartsWith(byte[] data, byte[] head)
        {
            for (int i = 0; i < head.Length; i++)
            {
                if (data[i] != head[i]) { return false; }
            }
            return true;
        }
    }
}
