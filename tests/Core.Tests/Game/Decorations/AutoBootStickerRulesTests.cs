namespace NorasJalopyMods.Core.Tests
{
    public class AutoBootStickerRulesTests
    {
        [Theory]
        [InlineData(false, 0, null)]
        [InlineData(false, 1, "Hard Mode")]
        [InlineData(false, 2, "Hard+ Mode")]
        [InlineData(true, 0, "Cheater Edition")]
        [InlineData(true, 1, "Cheater Edition")]
        [InlineData(true, 2, "Cheater Edition")]
        public void The_bottom_line_follows_the_cheats_and_the_Hard_mode_level(bool cheats, int level, string line)
        {
            Assert.Equal(line, AutoBootStickerRules.BottomLine(cheats, level));
        }
    }
}
