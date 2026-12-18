using System.Collections.Generic;

namespace NorasJalopyMods.Core
{
    // Known store builds of Jalopy and the game version they install, for the Store row of the
    // app. Information only: the game version the app supports is identified by the hash of
    // Assembly-UnityScript.dll, never by these ids. GOG 1.09 holds the same game files as the
    // Steam beta branch original_jalopy (1.0); GOG 1.104 the same as Steam 1.105.
    public static class StoreBuilds
    {
        static readonly Dictionary<string, string> Gog = new Dictionary<string, string>
        {
            // The same game as Steam 1.0 (branch original_jalopy), the supported version.
            ["51584900223857389"] = "1.09",
            ["52191425228061307"] = "1.1",
            ["52257539637621206"] = "1.102",
            ["52315570133624924"] = "1.103",
            ["52411319887024697"] = "1.104",
        };

        static readonly Dictionary<string, string> SteamBuilds = new Dictionary<string, string>
        {
            ["3960062"] = "1.105",
        };

        static readonly Dictionary<string, string> SteamBranches = new Dictionary<string, string>
        {
            ["original_jalopy"] = "1.0",
        };

        // "GOG 1.104, build 52411319887024697", or "GOG build <id>" for an unknown build.
        public static string GogText(string buildId) =>
            Gog.TryGetValue(buildId, out string version) ? "GOG " + version + ", build " + buildId : "GOG build " + buildId;

        // "Steam 1.105, build 3960062, branch public"; the branch decides where it names a version
        // of its own (original_jalopy), else the build; "Steam build <id>, branch <name>" when unknown.
        public static string SteamText(string buildId, string branch)
        {
            string version = SteamBranches.TryGetValue(branch, out string byBranch) ? byBranch
                : SteamBuilds.TryGetValue(buildId, out string byBuild) ? byBuild : null;
            return "Steam " + (version != null ? version + ", build " : "build ") + buildId + ", branch " + branch;
        }
    }
}
