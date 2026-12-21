using System.Linq;
using Group = NorasJalopyMods.BigTimeTrialRules.Group;
using Pages = NorasJalopyMods.BigTimeTrialRules.Pages;
using Record = NorasJalopyMods.BigTimeTrialRules.Record;

namespace NorasJalopyMods.Core.Tests
{
    // The records pages of Time trial in the travel book: legs, rows, and the page turns.
    public class BigTimeTrialPagesRulesTests
    {
        static Record R(int from, int to, int segments, long ms, int weather = 0)
        {
            return new Record { Group = new Group { From = from, To = to, Segments = segments, Weather = weather, Road = 1, Traffic = 2 }, Ms = ms };
        }

        [Theory]
        [InlineData(1, false, 0, 1)]
        [InlineData(1, true, 1, 0)]
        [InlineData(6, false, 5, 6)]
        [InlineData(6, true, 6, 5)]
        public void The_left_page_goes_out_and_the_right_page_comes_home(int spread, bool right, int from, int to)
        {
            int f, t;
            Pages.Leg(spread, right, out f, out t);
            Assert.Equal(from, f);
            Assert.Equal(to, t);
        }

        [Fact]
        public void The_title_names_both_towns()
        {
            Assert.Equal("Berlin > Dresden", Pages.Title(0, 1));
            Assert.Equal("Istanbul > Malko Tarnovo", Pages.Title(6, 5));
        }

        [Fact]
        public void Every_rolled_length_has_a_row_even_without_a_record()
        {
            var rows = Pages.Rows(null, 0, 1);
            Assert.Equal(new[] { 3, 4, 5, 6 }, rows.Select(r => r.Segments));
            Assert.All(rows, r => Assert.Null(r.Best));
            Assert.Equal(210, Pages.Km(rows[0].Segments));
            Assert.Equal(420, Pages.Km(rows[3].Segments));
        }

        [Fact]
        public void A_row_shows_the_best_time_of_its_direction_and_length()
        {
            var records = new[]
            {
                R(0, 1, 4, 90000, weather: 1),
                R(0, 1, 4, 80000, weather: 2),
                R(1, 0, 4, 10000),
                R(0, 1, 5, 70000),
                R(1, 2, 4, 5000),
            };
            var rows = Pages.Rows(records, 0, 1);
            Assert.Null(rows[0].Best);
            Assert.Equal(80000, rows[1].Best.Ms);
            Assert.Equal(2, rows[1].Best.Group.Weather);
            Assert.Equal(70000, rows[2].Best.Ms);
            Assert.Null(rows[3].Best);
        }

        [Fact]
        public void A_record_of_another_length_gets_its_own_row_in_order()
        {
            var rows = Pages.Rows(new[] { R(2, 1, 10, 600000), R(2, 1, 1, 30000) }, 2, 1);
            Assert.Equal(new[] { 1, 3, 4, 5, 6, 10 }, rows.Select(r => r.Segments));
            Assert.Equal(30000, rows[0].Best.Ms);
            Assert.Equal(600000, rows[5].Best.Ms);
        }

        [Theory]
        // Routes and stats: the game's own turns, except stats to the right.
        [InlineData(0, 0, true, "Game", 0)]
        [InlineData(0, 0, false, "Game", 0)]
        [InlineData(1, 0, false, "Game", 0)]
        [InlineData(1, 0, true, "FromStats", 1)]
        // Through the records spreads and on to the stamps.
        [InlineData(2, 1, true, "Next", 2)]
        [InlineData(2, 5, true, "Next", 6)]
        [InlineData(2, 6, true, "ToStamps", 7)]
        [InlineData(2, 7, true, "None", 7)]
        // And back.
        [InlineData(2, 7, false, "FromStamps", 6)]
        [InlineData(2, 6, false, "Previous", 5)]
        [InlineData(2, 2, false, "Previous", 1)]
        [InlineData(2, 1, false, "ToStats", 0)]
        // Stamps reached without the records pages (switched on there): the game's turn back.
        [InlineData(2, 0, false, "Game", 0)]
        [InlineData(2, 0, true, "Game", 0)]
        public void A_corner_click_turns_through_the_records_spreads(int pageNumber, int spread, bool right, string turn, int next)
        {
            int n;
            Assert.Equal(turn, Pages.Decide(pageNumber, spread, right, out n).ToString());
            Assert.Equal(next, n);
        }

        [Fact]
        public void A_row_is_placed_like_the_route_line_from_its_own_start()
        {
            var a = BigTimeTrialRules.Book.Place(10f, -50f, 0f, -4f, 0f, 3f, -4f, 0f, -4f, true);
            var b = BigTimeTrialRules.Book.Place(20f, -80f, 0f, -4f, 0f, 3f, -4f, 0f, -4f, true);
            Assert.Equal(10f, b.Watch - a.Watch, 3);
            Assert.Equal(10f, b.Traffic - a.Traffic, 3);
            Assert.Equal(-30f, b.Y - a.Y, 3);
            Assert.Equal(-30f, b.TimeY - a.TimeY, 3);
        }

        [Fact]
        public void The_page_profile_runs_through_its_points_and_beyond()
        {
            float[] xs = { 0f, 100f, 300f }, zs = { 10f, 0f, -10f };
            Assert.Equal(10f, Pages.Z(xs, zs, 0f), 3);
            Assert.Equal(5f, Pages.Z(xs, zs, 50f), 3);
            Assert.Equal(-5f, Pages.Z(xs, zs, 200f), 3);
            Assert.Equal(20f, Pages.Z(xs, zs, -100f), 3);
            Assert.Equal(-15f, Pages.Z(xs, zs, 400f), 3);
        }

        [Fact]
        public void A_text_turns_towards_the_reader_where_the_page_rises()
        {
            float[] xs = { 0f, 100f, 200f }, zs = { 0f, -100f, -100f };
            Assert.Equal(45f, Pages.Angle(xs, zs, 50f), 3);
            Assert.Equal(0f, Pages.Angle(xs, zs, 150f), 3);
        }
    }
}
