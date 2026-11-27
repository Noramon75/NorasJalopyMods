using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace NorasJalopyMods.Core
{
    // Finds Jalopy in the Steam libraries and reads the Steam build information. The Steam root
    // comes from the caller (the app reads it from the registry).
    public static class SteamLocator
    {
        public const string AppId = "446020";

        public static IList<string> FindJalopy(IEnumerable<string> steamRoots)
        {
            var result = new List<string>();
            foreach (string library in Libraries(steamRoots))
            {
                string dir = Path.Combine(library, "steamapps", "common", "Jalopy");
                if (GameFolder.LooksLikeGame(dir) && !result.Any(r => string.Equals(Path.GetFullPath(r), Path.GetFullPath(dir), StringComparison.OrdinalIgnoreCase)))
                {
                    result.Add(dir);
                }
            }
            return result;
        }

        static IEnumerable<string> Libraries(IEnumerable<string> steamRoots)
        {
            foreach (string root in steamRoots.Where(r => !string.IsNullOrEmpty(r)))
            {
                yield return root;
                string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                string text = null;
                try { if (File.Exists(vdf)) { text = File.ReadAllText(vdf); } } catch (IOException) { }
                if (text == null) { continue; }
                foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\"")) { yield return m.Groups[1].Value.Replace("\\\\", "\\"); }
            }
        }

        // Steam build id and beta branch from steamapps/appmanifest_446020.acf next to
        // steamapps/common/Jalopy; null when the game is not in a Steam library.
        public static string BuildInfo(string gameDir)
        {
            try
            {
                string steamapps = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(gameDir).TrimEnd('\\', '/')));
                string acf = Path.Combine(steamapps, "appmanifest_" + AppId + ".acf");
                if (!File.Exists(acf)) { return null; }
                string text = File.ReadAllText(acf);
                var build = Regex.Match(text, "\"buildid\"\\s+\"(\\d+)\"");
                var beta = Regex.Match(text, "\"BetaKey\"\\s+\"([^\"]*)\"", RegexOptions.IgnoreCase);
                if (!build.Success) { return null; }
                string branch = beta.Success && beta.Groups[1].Value.Length > 0 ? beta.Groups[1].Value : "public";
                return "Steam build " + build.Groups[1].Value + ", branch " + branch;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return null; }
        }
    }
}
