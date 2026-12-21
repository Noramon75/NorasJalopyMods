namespace NorasJalopyMods.Core.Tests
{
    public class FixReturnHomeRulesTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(2, 1)]
        [InlineData(3, 2)]
        [InlineData(4, 2)]
        [InlineData(5, 3)]
        [InlineData(6, 3)]
        [InlineData(9, 3)]
        [InlineData(-1, 0)]
        public void Days_per_town_are_half_a_day_per_town_rounded_up(int town, int days)
        {
            Assert.Equal(days, FixReturnHomeRules.DaysFrom(town));
        }

        [Theory]
        [InlineData(0, false, 1)]
        [InlineData(3, false, 4)]
        [InlineData(6, false, 6)]
        [InlineData(6, true, 5)]
        [InlineData(2, true, 1)]
        [InlineData(1, true, 0)]
        [InlineData(0, true, 0)]
        public void The_destination_follows_the_direction(int routeLevel, bool home, int town)
        {
            Assert.Equal(town, FixReturnHomeRules.Destination(routeLevel, home));
        }

        [Fact]
        public void A_town_counts_where_the_player_is_not_where_the_route_level_says()
        {
            // Arrived in Letenye (3) before sleeping: the level is still 2.
            Assert.Equal(2, FixReturnHomeRules.Days(3, 2, false));
            // In Berlin after the road home, the level still says 1.
            Assert.Equal(0, FixReturnHomeRules.Days(0, 1, true));
        }

        [Theory]
        [InlineData(0, false, 1)]
        [InlineData(2, false, 2)]
        [InlineData(4, false, 3)]
        [InlineData(4, true, 2)]
        [InlineData(1, true, 0)]
        public void On_the_road_the_destination_counts(int routeLevel, bool home, int days)
        {
            Assert.Equal(days, FixReturnHomeRules.Days(-1, routeLevel, home));
        }
    }
}
