using System;
using System.IO;
using System.Text.RegularExpressions;

namespace NorasJalopyMods.Core
{
    // Reads the GOG build information of a game folder: GOG puts goggame-<product id>.info (JSON)
    // into the folder it installs, with the build id of the installed version.
    public static class GogInfo
    {
        public const string ProductId = "1268302405";

        // The GOG build (StoreBuilds), or null when the folder holds no GOG info file of Jalopy.
        public static string BuildInfo(string gameDir)
        {
            try
            {
                string info = Path.Combine(gameDir, "goggame-" + ProductId + ".info");
                if (!File.Exists(info)) { return null; }
                var build = Regex.Match(File.ReadAllText(info), "\"buildId\"\\s*:\\s*\"(\\d+)\"");
                return build.Success ? StoreBuilds.GogText(build.Groups[1].Value) : "GOG";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return null; }
        }
    }
}
