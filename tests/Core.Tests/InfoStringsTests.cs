namespace NorasJalopyMods.Core.Tests
{
    public class InfoStringsTests
    {
        [Theory]
        [InlineData(0, false, false, "Germany")]        // at home before the first trip
        [InlineData(1, false, false, "Germany")]        // still before the border to Czechoslovakia
        [InlineData(1, false, true, "Czechoslovakia")]
        [InlineData(5, false, false, "Bulgaria")]       // in Tarnovo, the night before Turkey
        [InlineData(5, false, true, "Turkey")]
        [InlineData(3, true, false, "Hungary")]         // on the way home as the shops count
        [InlineData(3, true, true, "Hungary")]
        public void Country_follows_the_route_level_the_direction_and_the_border(int level, bool home, bool crossed, string expected)
        {
            Assert.Equal(expected, InfoStrings.Country(level, home, crossed));
        }

        [Fact]
        public void Country_is_clamped()
        {
            Assert.Equal("Germany", InfoStrings.Country(0, true, false));
            Assert.Equal("Turkey", InfoStrings.Country(6, false, true));
        }

        [Fact]
        public void Lines_of_the_info_text()
        {
            Assert.Equal("Region: Hungary", InfoStrings.Region(2, false, true));
            Assert.Equal("Economy: 4", InfoStrings.Economy(4));
        }

        [Theory]
        [InlineData(3, 0, "no stop")]
        [InlineData(4, 0, "petrol station")]
        [InlineData(6, 1, "scrapyard")]
        public void Stop_off_needs_more_than_three_segments(int segments, int stopOff, string expected)
        {
            Assert.Equal(expected, InfoStrings.StopOff(segments, stopOff));
        }

        [Fact]
        public void Route_line_names_length_stop_weather_and_road()
        {
            Assert.Equal("Route 2: 350 km, scrapyard, light rain, poor road", InfoStrings.Route(2, 5, 1, 2, 1));
            Assert.Equal("Route 1: 210 km, no stop, sun, good road", InfoStrings.Route(1, 3, 0, 0, 0));
            Assert.Equal("Route 1: 210 km, no stop, unknown weather, unknown road", InfoStrings.Route(1, 3, 0, 9, -1));
        }
    }
}
