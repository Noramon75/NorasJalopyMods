using System.Collections.Generic;

namespace NorasJalopyMods.Core.Tests
{
    // Hard mode's newspaper (BigHardModeRules, "Newspaper"): the lines of a town, the saved read, and
    // the post's board.
    public class BigHardModeNewspaperTests
    {
        const int Off = BigHardModeRules.Off, Hard = BigHardModeRules.LevelHard, HardPlus = BigHardModeRules.LevelHardPlus;

        // Economy state 2: slot 0 textiles, 1 pharmaceuticals, 2 alcohol, 3 tobacco, 4 coffee.
        [Fact]
        public void Letenye_names_the_way_out_and_the_way_home()
        {
            Assert.Equal(new List<string> { "Banned in Yugoslavia: alcohol", "Banned in Czechoslovakia: pharmaceuticals" },
                BigHardModeRules.NewsLines(Hard, 3, 2, false));
            Assert.Equal(new List<string> { "Banned in Yugoslavia: alcohol, tobacco", "Banned in Czechoslovakia: pharmaceuticals, alcohol" },
                BigHardModeRules.NewsLines(HardPlus, 3, 2, false));
        }

        [Fact]
        public void The_first_and_last_town_have_one_check()
        {
            Assert.Equal(new List<string> { "Banned in Czechoslovakia: textiles" }, BigHardModeRules.NewsLines(Hard, 1, 2, false));
            Assert.Equal(new List<string> { "Banned in Bulgaria: coffee" }, BigHardModeRules.NewsLines(Hard, 6, 2, false));
            Assert.Equal("Banned in Germany: textiles", BigHardModeRules.NewsLines(Hard, 2, 2, false)[1]);
        }

        [Fact]
        public void Nothing_banned_is_one_line_and_no_town_none()
        {
            Assert.Equal(new List<string> { "Nothing banned" }, BigHardModeRules.NewsLines(Hard, 3, 2, true));
            Assert.Empty(BigHardModeRules.NewsLines(Hard, 0, 2, false));
            Assert.Empty(BigHardModeRules.NewsLines(Hard, -1, 2, false));
        }

        // The newspaper names what the posts ban: both checks of a hub look their goods up by the
        // hub's town, and a town's way home is the previous hub's return check.
        [Fact]
        public void The_lines_match_the_posts()
        {
            for (int state = 1; state <= 6; state++)
            {
                for (int town = 1; town <= 6; town++)
                {
                    List<string> lines = BigHardModeRules.NewsLines(HardPlus, town, state, false);
                    int i = 0;
                    if (town < 6) { Assert.Equal(BigHardModeRules.BannedLine(town + 1, Post(town, state)), lines[i++]); }
                    if (town > 1) { Assert.Equal(BigHardModeRules.BannedLine(town - 1, Post(town - 1, state)), lines[i++]); }
                    Assert.Equal(i, lines.Count);
                }
            }
        }

        static List<int> Post(int hubTown, int state)
        {
            var goods = new List<int> { BigHardModeRules.FirstBanned(HardPlus, 99, hubTown, state) };
            int second = BigHardModeRules.SecondBanned(HardPlus, hubTown, state);
            if (second != goods[0]) { goods.Add(second); }
            return goods;
        }

        [Theory]
        [InlineData(3, 3, false, true)]
        [InlineData(3, 2, true, true)]
        [InlineData(3, 3, true, false)]
        [InlineData(3, 2, false, false)]
        [InlineData(3, 4, false, false)]
        [InlineData(-1, 3, false, false)]
        public void A_read_covers_the_towns_two_checks(int readTown, int postTown, bool homebound, bool covered) =>
            Assert.Equal(covered, BigHardModeRules.ReadCovers(readTown, postTown, homebound));

        [Fact]
        public void The_read_holds_for_its_day()
        {
            int value = BigHardModeRules.NewsReadValue(12, 4);
            Assert.Equal(4, BigHardModeRules.NewsReadTown(value, 12));
            Assert.Equal(-1, BigHardModeRules.NewsReadTown(value, 13));
            Assert.Equal(-1, BigHardModeRules.NewsReadTown(-1, 0));
        }

        [Fact]
        public void The_board_per_level()
        {
            Assert.True(BigHardModeRules.ShowsBannedMarks(Off, -1, 3, false));
            Assert.False(BigHardModeRules.ShowsBannedMarks(Hard, -1, 3, false));
            Assert.True(BigHardModeRules.ShowsBannedMarks(Hard, 3, 3, false));
            Assert.False(BigHardModeRules.ShowsBannedMarks(HardPlus, 3, 3, false));
            Assert.True(BigHardModeRules.ShowsBannedBoard(Hard));
            Assert.False(BigHardModeRules.ShowsBannedBoard(HardPlus));
        }
    }
}
