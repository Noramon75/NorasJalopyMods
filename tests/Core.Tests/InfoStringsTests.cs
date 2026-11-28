namespace NorasJalopyMods.Core.Tests
{
    public class InfoStringsTests
    {
        [Theory]
        [InlineData(0, false, "Germany")]
        [InlineData(1, false, "Czechoslovakia")]
        [InlineData(5, false, "Turkey")]
        [InlineData(1, true, "Germany")]
        [InlineData(6, true, "Turkey")]
        [InlineData(3, true, "Hungary")]
        public void Country_follows_the_route_level_and_direction(int level, bool home, string expected)
        {
            Assert.Equal(expected, InfoStrings.Country(level, home));
        }

        [Fact]
        public void Country_is_clamped()
        {
            Assert.Equal("Germany", InfoStrings.Country(0, true));
            Assert.Equal("Turkey", InfoStrings.Country(6, false));
        }

        [Fact]
        public void Lines_of_the_info_text()
        {
            Assert.Equal("Region: Hungary", InfoStrings.Region(2, false));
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
            Assert.Equal("Route 2: 350 km (5 segments), scrapyard, light rain, poor road", InfoStrings.Route(2, 5, 1, 2, 1));
            Assert.Equal("Route 1: 210 km (3 segments), no stop, sun, good road", InfoStrings.Route(1, 3, 0, 0, 0));
            Assert.Equal("Route 1: 210 km (3 segments), no stop, unknown weather, unknown road", InfoStrings.Route(1, 3, 0, 9, -1));
        }
    }
}
