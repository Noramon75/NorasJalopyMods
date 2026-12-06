using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core
{
    // The save folder loaded into memory: each file as an Es2File, addressed by the game's own keys
    // ("moneyAmount", "trabbiPaint.txt?tag=customPaintRoof"). Changes stay in memory until
    // SaveWriter writes them; only changed files are written. A missing record means "not saved" (the
    // game uses its default) and is returned as null, never invented. Files that are not readable save
    // files are listed and never written or changed.
    public sealed class SaveGame
    {
        SaveGame(string dir) { Dir = dir; }

        public string Dir { get; }

        // The files as they were on disk when loaded (null: the file did not exist).
        readonly Dictionary<string, byte[]> loaded = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        // The files as they are now; a file removed by Delete has no entry.
        readonly Dictionary<string, Es2File> files = new Dictionary<string, Es2File>(StringComparer.OrdinalIgnoreCase);
        readonly List<string> unreadable = new List<string>();

        public static SaveGame Load(string dir)
        {
            var save = new SaveGame(dir) { Exists = Directory.Exists(dir) };
            if (!save.Exists) { return save; }
            foreach (string path in Directory.GetFiles(dir).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                string name = Path.GetFileName(path);
                byte[] data = File.ReadAllBytes(path);
                save.loaded[name] = data;
                try { save.files[name] = Es2File.Parse(data); }
                catch (InvalidDataException) { save.unreadable.Add(name); }
            }
            return save;
        }

        // Whether the folder existed when loaded.
        public bool Exists { get; private set; }

        // A save with nothing in it, for a folder that could not be read.
        public static SaveGame Empty(string dir) => new SaveGame(dir);

        // The readable files, sorted by name.
        public IList<string> FileNames => files.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();

        public IList<string> Unreadable => unreadable.AsReadOnly();

        public Es2File GetFile(string name) => files.TryGetValue(name, out Es2File f) ? f : null;

        // The record of a key, or null when it is not saved.
        public Es2Record Get(string key)
        {
            SplitKey(key, out string file, out string tag);
            return GetFile(file)?.Find(tag);
        }

        // Puts the record at the key; the record's tag must be the key's tag. A file that does not
        // exist yet is created on writing.
        public void Set(string key, Es2Record record)
        {
            if (record == null) { throw new ArgumentNullException(nameof(record)); }
            SplitKey(key, out string file, out string tag);
            if (record.Tag != tag) { throw new ArgumentException("The record's tag \"" + record.Tag + "\" does not belong to the key \"" + key + "\".", nameof(record)); }
            Guard(file);
            files[file] = (GetFile(file) ?? Es2File.Empty).With(record);
        }

        // Removes the record of the key; a file left without records is deleted on writing, as the
        // game's ES2.Delete does for a whole file.
        public void Delete(string key)
        {
            SplitKey(key, out string file, out string tag);
            Guard(file);
            Es2File f = GetFile(file);
            if (f == null) { return; }
            Es2File rest = f.Without(tag);
            if (rest.Records.Count == 0) { files.Remove(file); } else { files[file] = rest; }
        }

        // Deletes a whole file on writing, also one that is not readable (deleting a file is how the
        // game resets an entry, and needs no knowledge of its content).
        public void DeleteFile(string name)
        {
            SplitKey(name, out string file, out string tag);
            if (tag.Length > 0) { throw new ArgumentException("A file name, not a tagged key: \"" + name + "\".", nameof(name)); }
            files.Remove(file);
            if (unreadable.Contains(file, StringComparer.OrdinalIgnoreCase)) { deletedUnreadable.Add(file); }
        }

        readonly HashSet<string> deletedUnreadable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // True when the file exists on disk as loaded (readable or not) and is not deleted.
        public bool FileExists(string name) => files.ContainsKey(name) || (unreadable.Contains(name, StringComparer.OrdinalIgnoreCase) && !deletedUnreadable.Contains(name));

        // Files whose bytes differ from the loaded ones, with their new bytes (null: delete the file).
        public IDictionary<string, byte[]> Changes()
        {
            var changes = new SortedDictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in files)
            {
                byte[] now = pair.Value.ToBytes();
                if (!loaded.TryGetValue(pair.Key, out byte[] before) || !Same(before, now)) { changes[pair.Key] = now; }
            }
            foreach (string name in loaded.Keys)
            {
                if (!files.ContainsKey(name) && (!unreadable.Contains(name, StringComparer.OrdinalIgnoreCase) || deletedUnreadable.Contains(name))) { changes[name] = null; }
            }
            return changes;
        }

        public bool HasChanges => Changes().Count > 0;

        // The keys whose record differs from the save as loaded: added, changed, or deleted. A
        // deleted file that was not readable counts as its file name.
        public IList<string> ChangedKeys()
        {
            var keys = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string file in Changes().Keys)
            {
                Es2File before = Es2File.Empty;
                byte[] data = LoadedBytes(file);
                if (data != null)
                {
                    try { before = Es2File.Parse(data); }
                    catch (InvalidDataException) { keys.Add(file); continue; }
                }
                Es2File now = GetFile(file) ?? Es2File.Empty;
                foreach (string tag in before.Records.Concat(now.Records).Select(r => r.Tag).Distinct())
                {
                    Es2Record a = before.Find(tag), b = now.Find(tag);
                    if (a == null ? b != null : !a.SameBytes(b)) { keys.Add(tag.Length == 0 ? file : file + "?tag=" + tag); }
                }
            }
            return keys.ToList();
        }

        // The bytes of a file as loaded (null when it did not exist).
        public byte[] LoadedBytes(string name) => loaded.TryGetValue(name, out byte[] data) ? data : null;

        // "file?tag=name" into file and tag; a key without "?tag=" is a file with the empty tag.
        public static void SplitKey(string key, out string file, out string tag)
        {
            if (string.IsNullOrEmpty(key)) { throw new ArgumentException("Empty key.", nameof(key)); }
            int q = key.IndexOf("?tag=", StringComparison.Ordinal);
            file = q < 0 ? key : key.Substring(0, q);
            tag = q < 0 ? "" : key.Substring(q + 5);
            if (file.Length == 0 || file == "." || file == ".." || file.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || file.IndexOfAny(new[] { '/', '\\' }) >= 0)
            {
                throw new ArgumentException("Not a save file name: \"" + key + "\".", nameof(key));
            }
        }

        void Guard(string file)
        {
            if (unreadable.Contains(file, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("\"" + file + "\" is not a readable save file and is left as it is.");
            }
        }

        internal static bool Same(byte[] a, byte[] b)
        {
            if (a == null || b == null) { return a == b; }
            if (a.Length != b.Length) { return false; }
            for (int i = 0; i < a.Length; i++) { if (a[i] != b[i]) { return false; } }
            return true;
        }
    }
}
