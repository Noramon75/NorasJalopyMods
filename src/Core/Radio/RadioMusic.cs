using System;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core
{
    // The app's side of Radio plays your own music: whether Windows can decode MP3, the source chosen in the app
    // (app.ini), and the track list written for the game (RadioList, next to mods.ini).
    public static class RadioMusic
    {
        const string SourceKey = "RadioSource";

        // Null when Windows has an MP3 decoder, else why the mod cannot be switched on.
        public static string DecoderMissing()
        {
            string reason;
            return Mp3Decoder.Available(out reason) ? null : reason + ".";
        }

        public static string ListFile(AppPaths paths) => Path.Combine(paths.Root, RadioList.FileName);

        public static string LoadSource(AppPaths paths) => AppSettings.Load(paths, SourceKey);

        public static void SaveSource(AppPaths paths, string source) => AppSettings.Save(paths, SourceKey, source);

        // Reads the source and writes the track list; returns the result for Summary.
        public static RadioSource.Result Read(AppPaths paths, string source)
        {
            var result = new RadioSource().Build(source);
            Directory.CreateDirectory(paths.Root);
            RadioSource.Write(paths.Root, result);
            return result;
        }

        // Tracks in the written list (0 when there is none).
        public static int ListedTracks(AppPaths paths)
        {
            string file = ListFile(paths);
            return File.Exists(file) ? RadioList.Parse(File.ReadAllLines(file, Encoding.UTF8)).Count(RadioList.Playable) : 0;
        }

        // "4902 tracks. Left out: 12 incompatible or no music files, 3 missing." The formats left out
        // are only in the app log (FormatsLeftOut).
        public static string Summary(RadioSource.Result r)
        {
            var sb = new StringBuilder(r.Tracks.Count + (r.Tracks.Count == 1 ? " track." : " tracks."));
            var left = new System.Collections.Generic.List<string>();
            if (r.UnsupportedTotal > 0) { left.Add(r.UnsupportedTotal + " incompatible or no music " + (r.UnsupportedTotal == 1 ? "file" : "files")); }
            if (r.Missing > 0) { left.Add(r.Missing + " missing"); }
            if (r.UnreadableFolders > 0) { left.Add(r.UnreadableFolders + (r.UnreadableFolders == 1 ? " folder" : " folders") + " not readable"); }
            if (left.Count > 0) { sb.Append(" Left out: ").Append(string.Join(", ", left.ToArray())).Append('.'); }
            return sb.ToString();
        }

        // For the app log: the files left out per extension (".flac 1, .jpg 20"), or "".
        public static string FormatsLeftOut(RadioSource.Result r) => r.UnsupportedText;
    }
}
