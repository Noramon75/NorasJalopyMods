using System;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace NorasJalopyMods.Core
{
    // The newest release of the project on GitHub, as the app shows it next to its own version. The
    // check is best effort: every failure (offline, rate limit, unexpected answer) gives null.
    public sealed class ReleaseInfo
    {
        public string Version { get; }
        public string Url { get; }
        public ReleaseInfo(string version, string url) { Version = version; Url = url; }
    }

    public static class UpdateCheck
    {
        public const string LatestReleaseApi = "https://api.github.com/repos/Noramon75/NorasJalopyMods/releases/latest";
        // The page links are only opened when they lie in the project's repository.
        const string ReleasePrefix = "https://github.com/Noramon75/NorasJalopyMods/releases/";
        public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        // Reads the answer of releases/latest: tag_name "v2.5.0" gives the version "2.5.0", html_url the
        // release page. Null when the JSON is not a release with a usable tag.
        public static ReleaseInfo ParseLatest(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) { return null; }
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String) { return null; }
                string text = tag.GetString().Trim();
                if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase)) { text = text.Substring(1); }
                if (!TrySplit(text, out _, out _)) { return null; }
                string url = root.TryGetProperty("html_url", out var html) && html.ValueKind == JsonValueKind.String ? html.GetString() : null;
                if (url == null || !url.StartsWith(ReleasePrefix, StringComparison.Ordinal)) { url = ReleasePrefix + "tag/v" + text; }
                return new ReleaseInfo(text, url);
            }
            catch (JsonException) { return null; }
        }

        // Whether the release is newer than the running app. Both are "major.minor[.patch][-suffix]";
        // a suffixed build ("2.5.0-prev") is older than the same number without one, so a preview of
        // 2.5.0 is behind the release 2.5.0. False when either cannot be read.
        public static bool IsNewer(string release, string current)
        {
            if (!TrySplit(Strip(release), out var releaseNumber, out var releaseSuffix) || !TrySplit(Strip(current), out var currentNumber, out var currentSuffix)) { return false; }
            int byNumber = releaseNumber.CompareTo(currentNumber);
            if (byNumber != 0) { return byNumber > 0; }
            if (releaseSuffix.Length == 0) { return currentSuffix.Length > 0; }
            return currentSuffix.Length > 0 && string.CompareOrdinal(releaseSuffix, currentSuffix) > 0;
        }

        // The running assembly's product version without the "+commit" part; null when unreadable.
        public static string CurrentVersion(Assembly app)
        {
            string info = app.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (string.IsNullOrEmpty(info)) { return app.GetName().Version?.ToString(3); }
            int plus = info.IndexOf('+');
            return plus >= 0 ? info.Substring(0, plus) : info;
        }

        // Asks for the latest release (fetch: URL to the JSON text; the default is an HTTPS request with
        // the Timeout and a generic User-Agent) and returns it when it is newer than current, else null.
        // Never throws.
        public static async Task<ReleaseInfo> NewerRelease(string current, Func<string, CancellationToken, Task<string>> fetch = null)
        {
            try
            {
                using var cts = new CancellationTokenSource(Timeout);
                string json = await (fetch ?? Download)(LatestReleaseApi, cts.Token).ConfigureAwait(false);
                var release = ParseLatest(json);
                return release != null && IsNewer(release.Version, current) ? release : null;
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                AppLog.Log(Level.Debug, "update check failed: " + e.Message);
                return null;
            }
        }

        static async Task<string> Download(string url, CancellationToken cancel)
        {
            using var client = new HttpClient { Timeout = Timeout };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("NorasJalopyMods-update-check");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            using var response = await client.GetAsync(url, cancel).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
        }

        static string Strip(string version)
        {
            if (version == null) { return null; }
            version = version.Trim();
            int plus = version.IndexOf('+');
            if (plus >= 0) { version = version.Substring(0, plus); }
            return version.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? version.Substring(1) : version;
        }

        static bool TrySplit(string text, out Version number, out string suffix)
        {
            number = null;
            suffix = "";
            if (string.IsNullOrEmpty(text)) { return false; }
            int dash = text.IndexOf('-');
            string numeric = dash >= 0 ? text.Substring(0, dash) : text;
            if (dash >= 0) { suffix = text.Substring(dash + 1); }
            if (numeric.IndexOf('.') < 0) { return false; }
            if (!Version.TryParse(numeric, out var parsed)) { return false; }
            // "2.5" and "2.5.0" are the same version.
            number = new Version(parsed.Major, parsed.Minor, Math.Max(parsed.Build, 0), Math.Max(parsed.Revision, 0));
            return true;
        }
    }
}
