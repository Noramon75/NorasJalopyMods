namespace NorasJalopyMods.Core.Tests
{
    public class GameChoiceTests
    {
        // The build number goes with a -prev version or the debug console build; a release shows its
        // version alone.
        [Theory]
        [InlineData("2.5-prev", "320", false, "v2.5-prev (Build: 320)")]
        [InlineData("2.5-prev", "320", true, "v2.5-prev (Build: 320)")]
        [InlineData("2.5", "400", false, "v2.5")]
        [InlineData("2.5", "400", true, "v2.5 (Build: 400)")]
        [InlineData("2.5-prev", null, true, "v2.5-prev")]
        [InlineData("2.5", "", false, "v2.5")]
        public void The_version_label_shows_the_build_only_for_a_prev_version_or_the_debug_build(string number, string build, bool devBuild, string expected)
            => Assert.Equal(expected, GameChoice.VersionLabel(number, build, devBuild));
    }
}
