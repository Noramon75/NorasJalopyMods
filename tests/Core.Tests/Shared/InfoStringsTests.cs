using System.Linq;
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
        [InlineData(0, "Region: Germany, Berlin")]
        [InlineData(1, "Region: Germany, Dresden")]
        [InlineData(2, "Region: Czechoslovakia, Sturovo")]
        [InlineData(5, "Region: Bulgaria, Malko Tarnovo")]
        [InlineData(6, "Region: Turkey, Istanbul")]
        public void Region_names_the_town_and_takes_its_country(int town, string expected)
        {
            // The route level would say Hungary; in a town its country wins.
            Assert.Equal(expected, InfoStrings.Region(2, false, true, town));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(7)]
        public void Region_without_a_known_town_names_the_country_only(int town)
        {
            Assert.Equal("Region: Hungary", InfoStrings.Region(2, false, true, town));
        }

        [Theory]
        [InlineData(3, 0, "no stop")]
        [InlineData(4, 0, "petrol station")]
        [InlineData(6, 1, "scrapyard")]
        [InlineData(5, -1, "unknown stop")]
        [InlineData(3, -1, "no stop")]
        public void Stop_off_needs_more_than_three_segments(int segments, int kind, string expected)
        {
            Assert.Equal(expected, InfoStrings.StopOff(segments, kind));
        }

        [Fact]
        public void Route_lines_of_a_chosen_route()
        {
            Assert.Equal(
                new[] { "Route: 350 km, poor road", "Petrol stations: 0", "Scrapyards: 1", "Crates: 3 + 1", "Wrecks: 2" },
                InfoStrings.RouteLines(true, 5, 1, 1, 3, 1, 2));
            Assert.Equal(
                new[] { "Route: 280 km, good road", "Petrol stations: 1", "Scrapyards: 0", "Crates: 0 + 0", "Wrecks: 0" },
                InfoStrings.RouteLines(true, 4, 0, 0, 0, 0, 0));
        }

        [Fact]
        public void Tinted_route_lines_colour_the_counts_in_the_marker_colours()
        {
            string[] lines = InfoStrings.RouteLines(true, 5, 1, 1, 3, 1, 2, true);
            Assert.Equal("Crates: <color=#ffd133>3</color> + <color=#59bfff>1</color>", lines[3]);
            Assert.Equal("Wrecks: <color=#ff8026>2</color>", lines[4]);
            Assert.Equal(InfoStrings.RouteLines(true, 5, 1, 1, 3, 1, 2), lines.Select(InfoStrings.Plain));
            // Unknown counts stay a plain dash.
            Assert.Equal("Crates: " + InfoStrings.Unknown, InfoStrings.RouteLines(true, 6, 0, 0, null, null, null, true)[3]);
        }

        [Fact]
        public void Plain_keeps_text_that_only_looks_like_a_tag()
        {
            Assert.Equal("a < b, <b>", InfoStrings.Plain("a < b, <b>"));
            Assert.Equal("x", InfoStrings.Plain("<color=red>x</color>"));
        }

        [Fact]
        public void Route_lines_without_a_stop_off()
        {
            // Three segments: no stop-off, whatever the kind.
            Assert.Equal(
                new[] { "Route: 210 km, bad road", "Petrol stations: 0", "Scrapyards: 0", "Crates: 2 + 0", "Wrecks: 1" },
                InfoStrings.RouteLines(true, 3, 1, 2, 2, 0, 1));
        }

        [Fact]
        public void Route_lines_show_a_dash_for_an_unknown_stop_off()
        {
            string d = InfoStrings.Unknown;
            Assert.Equal(
                new[] { "Route: 350 km, poor road", "Petrol stations: " + d, "Scrapyards: " + d, "Crates: 3 + 1", "Wrecks: 2" },
                InfoStrings.RouteLines(true, 5, InfoStrings.UnknownStop, 1, 3, 1, 2));
            // Without a stop-off the kind does not matter.
            Assert.Equal(
                new[] { "Route: 210 km, poor road", "Petrol stations: 0", "Scrapyards: 0", "Crates: 3 + 1", "Wrecks: 2" },
                InfoStrings.RouteLines(true, 3, InfoStrings.UnknownStop, 1, 3, 1, 2));
        }

        [Fact]
        public void Route_lines_show_a_dash_for_unknown_values()
        {
            string d = InfoStrings.Unknown;
            Assert.Equal(
                new[] { "Route: " + d, "Petrol stations: " + d, "Scrapyards: " + d, "Crates: " + d, "Wrecks: " + d },
                InfoStrings.RouteLines(false, 5, 1, 1, 3, 1, 2));
            Assert.Equal(
                new[] { "Route: 420 km, good road", "Petrol stations: 1", "Scrapyards: 0", "Crates: " + d, "Wrecks: " + d },
                InfoStrings.RouteLines(true, 6, 0, 0, null, null, null));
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
