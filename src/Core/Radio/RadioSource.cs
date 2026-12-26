using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core
{
    // The chosen source of Radio plays your own music (a playlist file or a folder) turned into the tracks the
    // radio plays.
    public sealed class RadioSource
    {
        public sealed class Result
        {
            // Playable files, in the order the radio gets them.
            public readonly List<string> Tracks = new List<string>();
            // Entries or files found, whatever their format.
            public int Total;
            // Not playable by extension, counted per lower-case extension (e.g. ".flac").
            public readonly SortedDictionary<string, int> Unsupported = new SortedDictionary<string, int>(StringComparer.Ordinal);
            // Playlist entries of a playable format whose file does not exist (not in Tracks).
            public int Missing;
            // Subfolders of a folder source that could not be read.
            public int UnreadableFolders;

            public int UnsupportedTotal { get { return Unsupported.Values.Sum(); } }

            // e.g. ".flac 1, .m4a 1, .mpc 10"; empty when nothing was skipped.
            public string UnsupportedText
            {
                get { return string.Join(", ", Unsupported.Select(kv => kv.Key + " " + kv.Value).ToArray()); }
            }
        }

        readonly Func<string, bool> fileExists;

        // fileExists checks the entries of a playlist; the default asks the file system once per entry.
        public RadioSource(Func<string, bool> fileExists = null)
        {
            this.fileExists = fileExists ?? File.Exists;
        }

        public Result Build(string source)
        {
            if (Directory.Exists(source)) { return FromFolder(source); }
            if (File.Exists(source)) { return FromEntries(PlaylistReader.Read(source)); }
            throw new FileNotFoundException("Radio source not found: " + source);
        }

        public Result FromEntries(IEnumerable<string> entries)
        {
            var r = new Result();
            foreach (string path in entries)
            {
                r.Total++;
                if (!RadioList.Playable(path)) { CountUnsupported(r, path); }
                else if (!fileExists(path)) { r.Missing++; }
                else { r.Tracks.Add(path); }
            }
            return r;
        }

        Result FromFolder(string root)
        {
            var r = new Result();
            var files = new List<string>();
            var pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                string dir = pending.Pop();
                try
                {
                    files.AddRange(Directory.GetFiles(dir));
                    foreach (string sub in Directory.GetDirectories(dir)) { pending.Push(sub); }
                }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException)) { throw; }
                    r.UnreadableFolders++;
                }
            }
            files.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string f in files)
            {
                r.Total++;
                if (RadioList.Playable(f)) { r.Tracks.Add(f); } else { CountUnsupported(r, f); }
            }
            return r;
        }

        static void CountUnsupported(Result r, string path)
        {
            string ext;
            try { ext = Path.GetExtension(path).ToLowerInvariant(); }
            catch (ArgumentException) { ext = ""; }
            if (ext.Length == 0) { ext = "(no extension)"; }
            int n;
            r.Unsupported.TryGetValue(ext, out n);
            r.Unsupported[ext] = n + 1;
        }

        // Writes radio.m3u8 into the folder next to mods.ini.
        public static void Write(string folder, Result result)
        {
            FileUtil.WriteAtomic(Path.Combine(folder, RadioList.FileName), new UTF8Encoding(false).GetBytes(RadioList.Format(result.Tracks)));
        }
    }
}
