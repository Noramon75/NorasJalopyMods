using System;
using System.Collections.Generic;
using System.IO;

namespace NorasJalopyMods.Core
{
    // Writes the changes of a SaveGame to its folder:
    // - refused while Jalopy runs (it rewrites the save when it saves and would overwrite or clash);
    // - refused when a file to be written changed on disk since it was loaded;
    // - a full backup of the folder first (SaveBackup);
    // - each changed file through a temporary file and a replace, then read back and compared;
    // - on any failure the files already touched are put back from that backup.
    // Afterwards the SaveGame no longer matches the disk; load the folder again.
    public static class SaveWriter
    {
        public const string GameRunningText = "Jalopy is running. Close the game before changing the save.";

        public sealed class Result
        {
            internal Result(string backup, IList<string> written) { Backup = backup; Written = written; }
            // The backup made before writing; null when there was nothing to write.
            public string Backup { get; }
            public IList<string> Written { get; }
        }

        public static Result Write(SaveGame save, string backupRoot, DateTime now, Func<bool> gameRunning)
            => Write(save, backupRoot, now, gameRunning, FileUtil.ReplaceAtomic);

        internal static Result Write(SaveGame save, string backupRoot, DateTime now, Func<bool> gameRunning, Action<string, byte[]> writeFile)
        {
            IDictionary<string, byte[]> changes = save.Changes();
            if (changes.Count == 0) { return new Result(null, new List<string>()); }
            if (gameRunning()) { throw new InvalidOperationException(GameRunningText); }
            if (!save.Exists) { throw new DirectoryNotFoundException("No save folder: " + save.Dir); }
            foreach (string name in changes.Keys)
            {
                string path = Path.Combine(save.Dir, name);
                byte[] onDisk = File.Exists(path) ? File.ReadAllBytes(path) : null;
                if (!SaveGame.Same(onDisk, save.LoadedBytes(name)))
                {
                    throw new InvalidOperationException("The save changed since it was loaded (" + name + "). Load it again before changing it.");
                }
            }

            string backup = SaveBackup.Create(save.Dir, backupRoot, now);
            if (gameRunning()) { throw new InvalidOperationException(GameRunningText); }
            var touched = new List<string>();
            try
            {
                foreach (var change in changes)
                {
                    string path = Path.Combine(save.Dir, change.Key);
                    touched.Add(change.Key);
                    if (change.Value == null)
                    {
                        if (File.Exists(path)) { File.Delete(path); }
                        continue;
                    }
                    writeFile(path, change.Value);
                    if (!SaveGame.Same(File.ReadAllBytes(path), change.Value))
                    {
                        throw new IOException("\"" + change.Key + "\" reads back different from what was written.");
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                PutBack(save.Dir, backup, touched);
                throw new IOException("Writing the save failed; the files were put back from the backup " + backup + ". " + e.Message, e);
            }
            SaveBackup.Prune(backupRoot);
            return new Result(backup, new List<string>(changes.Keys));
        }

        static void PutBack(string saveDir, string backup, IEnumerable<string> names)
        {
            foreach (string name in names)
            {
                string source = Path.Combine(backup, name);
                string target = Path.Combine(saveDir, name);
                if (File.Exists(source)) { File.Copy(source, target, true); }
                else if (File.Exists(target)) { File.Delete(target); }
                string tmp = target + ".njm-tmp";
                if (File.Exists(tmp)) { File.Delete(tmp); }
            }
        }
    }
}
