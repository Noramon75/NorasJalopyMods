using System;
using System.Threading;
using System.Threading.Tasks;

namespace NorasJalopyMods.Core.Tests
{
    // The version comparison and the answer of GitHub's releases/latest, without network: the HTTP
    // part is injected.
    public class UpdateCheckTests
    {
        [Theory]
        [InlineData("2.6.0", "2.5.0", true)]
        [InlineData("2.5.1", "2.5.0", true)]
        [InlineData("3.0.0", "2.9.9", true)]
        [InlineData("2.10.0", "2.9.0", true)]
        [InlineData("2.5.0", "2.5.0", false)]
        [InlineData("2.4.0", "2.5.0", false)]
        // A preview of a version is older than its release.
        [InlineData("2.5.0", "2.5.0-prev", true)]
        [InlineData("2.5", "2.5.0-prev", true)]
        [InlineData("2.5.0", "2.6.0-prev", false)]
        [InlineData("2.6.0", "2.5.0-prev", true)]
        // The same number with a suffix on the release side is not newer than the plain build.
        [InlineData("2.5.0-prev", "2.5.0", false)]
        [InlineData("2.5.0-prev", "2.5.0-prev", false)]
        [InlineData("v2.6.0", "2.5.0+abc123", true)]
        [InlineData("2.5", "2.5.0", false)]
        public void IsNewer_compares_numbers_and_treats_a_preview_as_older(string release, string current, bool expected)
        {
            Assert.Equal(expected, UpdateCheck.IsNewer(release, current));
        }

        [Theory]
        [InlineData(null, "2.5.0")]
        [InlineData("2.6.0", null)]
        [InlineData("latest", "2.5.0")]
        [InlineData("2.6.0", "")]
        public void IsNewer_is_false_when_a_version_cannot_be_read(string release, string current)
        {
            Assert.False(UpdateCheck.IsNewer(release, current));
        }

        [Fact]
        public void ParseLatest_reads_the_tag_and_the_release_page()
        {
            var release = UpdateCheck.ParseLatest("{\"tag_name\":\"v2.6.0\",\"html_url\":\"https://github.com/Noramon75/NorasJalopyMods/releases/tag/v2.6.0\",\"name\":\"x\"}");
            Assert.Equal("2.6.0", release.Version);
            Assert.Equal("https://github.com/Noramon75/NorasJalopyMods/releases/tag/v2.6.0", release.Url);
        }

        [Fact]
        public void ParseLatest_does_not_follow_a_link_outside_the_project()
        {
            var release = UpdateCheck.ParseLatest("{\"tag_name\":\"v2.6.0\",\"html_url\":\"https://example.com/evil\"}");
            Assert.Equal("https://github.com/Noramon75/NorasJalopyMods/releases/tag/v2.6.0", release.Url);
            release = UpdateCheck.ParseLatest("{\"tag_name\":\"2.6\"}");
            Assert.Equal("2.6", release.Version);
            Assert.Equal("https://github.com/Noramon75/NorasJalopyMods/releases/tag/v2.6", release.Url);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("{}")]
        [InlineData("{\"tag_name\":5}")]
        [InlineData("{\"tag_name\":\"nightly\"}")]
        [InlineData("{\"message\":\"API rate limit exceeded\"}")]
        public void ParseLatest_gives_null_for_anything_else(string json)
        {
            Assert.Null(UpdateCheck.ParseLatest(json));
        }

        [Fact]
        public async Task NewerRelease_returns_a_newer_release_and_asks_the_releases_api()
        {
            string asked = null;
            var release = await UpdateCheck.NewerRelease("2.5.0-prev", (url, cancel) => { asked = url; return Task.FromResult("{\"tag_name\":\"v2.5.0\"}"); });
            Assert.Equal(UpdateCheck.LatestReleaseApi, asked);
            Assert.Equal("2.5.0", release.Version);
        }

        [Fact]
        public async Task NewerRelease_gives_null_when_the_app_is_current()
        {
            Assert.Null(await UpdateCheck.NewerRelease("2.5.0", (url, cancel) => Task.FromResult("{\"tag_name\":\"v2.5.0\"}")));
        }

        [Fact]
        public async Task NewerRelease_gives_null_on_any_failure()
        {
            Assert.Null(await UpdateCheck.NewerRelease("2.5.0", (url, cancel) => throw new System.Net.Http.HttpRequestException("offline")));
            Assert.Null(await UpdateCheck.NewerRelease("2.5.0", (url, cancel) => Task.FromResult("{ broken")));
            Assert.Null(await UpdateCheck.NewerRelease("2.5.0", (url, cancel) => Task.FromResult<string>(null)));
            Assert.Null(await UpdateCheck.NewerRelease("2.5.0", (url, cancel) => throw new OperationCanceledException()));
        }

        [Fact]
        public void The_timeout_is_ten_seconds()
        {
            Assert.Equal(TimeSpan.FromSeconds(10), UpdateCheck.Timeout);
        }
    }
}
