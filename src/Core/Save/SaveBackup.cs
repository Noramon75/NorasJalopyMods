using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core
{
    // Full copies of the save folder, made before the app writes to the save and on request. Each
    // copy is a folder below the backup root, named by the time, holding the save's files and a
    // manifest with the SHA-256 of each; only folders with a manifest are full copies (the
    // same root can hold folders with single entries and no manifest). The first full copy is also kept as
    // "first" and never pruned, so the state before the first change can always be restored.
    public static class SaveBackup
    {
        public const string ManifestName = "manifest.txt";
        public const string FirstName = "first";
        public const int Keep = 20;
        const string Header = "# Noras Jalopy Mods save backup";

        // Copies the save folder's files; returns the new backup folder.
        public static string Create(string saveDir, string backupRoot, DateTime now)
        {
            if (!Directory.Exists(saveDir)) { throw new DirectoryNotFoundException("No save folder: " + saveDir); }
            string first = Path.Combine(backupRoot, FirstName);
            string target = Unique(Path.Combine(backupRoot, now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)));
            Copy(saveDir, target);
            if (!Directory.Exists(first)) { Copy(saveDir, first); }
            return target;
        }

        // The full backups, newest first; "first" comes last.
        public static IList<string> List(string backupRoot)
        {
            if (!Directory.Exists(backupRoot)) { return new List<string>(); }
            var dated = Directory.GetDirectories(backupRoot)
                .Where(d => File.Exists(Path.Combine(d, ManifestName)) && Path.GetFileName(d) != FirstName)
                .OrderByDescending(d => Path.GetFileName(d), StringComparer.Ordinal)
                .ToList();
            string first = Path.Combine(backupRoot, FirstName);
            if (File.Exists(Path.Combine(first, ManifestName))) { dated.Add(first); }
            return dated;
        }

        // File name -> SHA-256 from a backup's manifest.
        public static IDictionary<string, string> ReadManifest(string backup)
        {
            var entries = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(Path.Combine(backup, ManifestName), Encoding.UTF8))
            {
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) { continue; }
                int space = line.IndexOf(' ');
                if (space <= 0) { throw new InvalidDataException("Broken manifest line: " + line); }
                entries[line.Substring(space + 1)] = line.Substring(0, space);
            }
            return entries;
        }

        // True when every file of the manifest is there with its hash, and nothing else.
        public static bool Verify(string backup)
        {
            if (!File.Exists(Path.Combine(backup, ManifestName))) { return false; }
            IDictionary<string, string> manifest;
            try { manifest = ReadManifest(backup); }
            catch (InvalidDataException) { return false; }
            string[] files = Directory.GetFiles(backup).Select(Path.GetFileName).Where(n => n != ManifestName).ToArray();
            if (files.Length != manifest.Count) { return false; }
            foreach (var pair in manifest)
            {
                string path = Path.Combine(backup, pair.Key);
                if (!File.Exists(path) || Hashes.Sha256File(path) != pair.Value) { return false; }
            }
            return true;
        }

        // Deletes the oldest dated full backups beyond keep; "first" and folders without a manifest stay.
        public static void Prune(string backupRoot, int keep = Keep)
        {
            foreach (string old in List(backupRoot).Where(d => Path.GetFileName(d) != FirstName).Skip(keep))
            {
                Directory.Delete(old, true);
            }
        }

        // Puts the save folder back to the backup: its files are copied back and save files it does
        // not hold are deleted. The current state is backed up first; returns that backup.
        public static string Restore(string backup, string saveDir, string backupRoot, DateTime now, Func<bool> gameRunning)
        {
            if (gameRunning()) { throw new InvalidOperationException(SaveWriter.GameRunningText); }
            if (!Verify(backup)) { throw new InvalidDataException("The backup is incomplete or was changed: " + backup); }
            Directory.CreateDirectory(saveDir);
            string before = Create(saveDir, backupRoot, now);
            IDictionary<string, string> manifest = ReadManifest(backup);
            foreach (string path in Directory.GetFiles(saveDir))
            {
                if (!manifest.ContainsKey(Path.GetFileName(path))) { File.Delete(path); }
            }
            foreach (string name in manifest.Keys)
            {
                string target = Path.Combine(saveDir, name);
                string tmp = target + ".njm-tmp";
                File.Copy(Path.Combine(backup, name), tmp, true);
                if (File.Exists(target)) { File.Replace(tmp, target, null); } else { File.Move(tmp, target); }
            }
            return before;
        }

        static void Copy(string saveDir, string target)
        {
            Directory.CreateDirectory(target);
            var manifest = new StringBuilder(Header + "\n");
            foreach (string path in Directory.GetFiles(saveDir).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                string name = Path.GetFileName(path);
                if (name == ManifestName) { continue; }
                File.Copy(path, Path.Combine(target, name));
                manifest.Append(Hashes.Sha256File(Path.Combine(target, name))).Append(' ').Append(name).Append('\n');
            }
            File.WriteAllText(Path.Combine(target, ManifestName), manifest.ToString(), new UTF8Encoding(false));
        }

        static string Unique(string path)
        {
            string candidate = path;
            for (int i = 2; Directory.Exists(candidate); i++) { candidate = path + "_" + i; }
            return candidate;
        }
    }
}
