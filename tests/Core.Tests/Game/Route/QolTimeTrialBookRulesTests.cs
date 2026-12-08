using System.Linq;
using Book = NorasJalopyMods.QolTimeTrialRules.Book;
using Icons = NorasJalopyMods.QolTimeTrialRules.Icons;
using Record = NorasJalopyMods.QolTimeTrialRules.Record;

namespace NorasJalopyMods.Core.Tests
{
    // The travel book's record line of Time trial: text, layout, and the icons drawn in code.
    public class QolTimeTrialBookRulesTests
    {
        [Fact]
        public void The_time_text_shows_the_record_or_a_dash()
        {
            Assert.Equal("2:03.45", Book.TimeText(new Record { Ms = 123456 }));
            Assert.Equal("--:--.--", Book.TimeText(null));
        }

        [Theory]
        [InlineData(-1, 2)]
        [InlineData(0, 0)]
        [InlineData(4, 4)]
        public void Traffic_never_saved_shows_the_options_default(int traffic, int digit)
        {
            Assert.Equal(digit, Book.TrafficDigit(traffic));
        }

        [Fact]
        public void Route_1_stays_and_routes_2_and_3_move_down()
        {
            Assert.Equal(0f, Book.RouteOffset(1));
            Assert.True(Book.RouteOffset(2) < 0f);
            Assert.Equal(2f * Book.RouteOffset(2), Book.RouteOffset(3));
        }

        [Fact]
        public void The_line_fits_between_the_game_icons_and_the_next_route()
        {
            // The game's icon row ends 66.3 below the pivot; the next route text starts RouteSpacing
            // plus the shift below it (route 1 to 2 and 2 to 3 alike).
            float top = Book.LineY + Book.IconSize / 2f, bottom = Book.LineY - Book.IconSize / 2f;
            Assert.True(top < -66.3f);
            Assert.True(bottom > -(Book.RouteSpacing + Book.Shift));
        }

        [Fact]
        public void The_parts_follow_each_other_without_overlap()
        {
            var p = Book.Place(-1f, -6f, 0f, 3f, -6f, 0f, -6f, true);
            float half = Book.IconSize / 2f, trafficHalf = half * Book.TrafficScale;
            Assert.Equal(Book.StartX, p.Watch);
            float timeLeft = p.TimeX - 1f, timeRight = timeLeft + Book.TimeColumn;
            Assert.True(timeLeft >= p.Watch + half);
            Assert.True(p.OpenX >= timeRight);
            Assert.True(p.Weather - half >= p.OpenX + 3f);
            Assert.True(p.Road - half >= p.Weather + half);
            Assert.True(p.Traffic - trafficHalf >= p.Road + half);
            Assert.True(p.CloseX >= p.Traffic + trafficHalf);
            Assert.Equal(Book.LineY + 6f, p.TimeY);
            Assert.Equal(Book.LineY, p.Y);
        }

        [Fact]
        public void The_parenthesis_and_icons_stand_at_a_fixed_place_whatever_the_time()
        {
            // Only the time's left edge moves the time; nothing behind it moves with the time's width.
            var a = Book.Place(0f, 0f, 0f, 3f, 0f, 0f, 0f, true);
            var b = Book.Place(-2f, 0f, 0f, 3f, 0f, 0f, 0f, true);
            Assert.Equal(a.OpenX, b.OpenX, 3);
            Assert.Equal(a.Weather, b.Weather, 3);
            Assert.Equal(a.TimeX + 2f, b.TimeX, 3);
        }

        [Fact]
        public void Without_a_road_icon_the_traffic_icon_follows_the_weather_icon()
        {
            var with = Book.Place(0f, 0f, 0f, 3f, 0f, 0f, 0f, true);
            var without = Book.Place(0f, 0f, 0f, 3f, 0f, 0f, 0f, false);
            Assert.Equal(with.Traffic - Book.IconSize - Book.Gap, without.Traffic, 3);
            Assert.True(without.Traffic - Book.IconSize / 2f * Book.TrafficScale >= without.Weather + Book.IconSize / 2f);
        }

        [Fact]
        public void The_stopwatch_has_ink_on_the_ring_and_none_in_the_corners()
        {
            float[] a = Icons.Stopwatch();
            int n = Icons.Size;
            Assert.Equal(n * n, a.Length);
            Assert.All(a, v => Assert.InRange(v, 0f, 1f));
            Assert.Equal(1f, a[28 * n + 32 - 21]);
            Assert.Equal(0f, a[0]);
            Assert.Equal(0f, a[n * n - 1]);
        }

        [Fact]
        public void Each_traffic_digit_stands_in_its_ring()
        {
            float[][] icons = Enumerable.Range(0, 10).Select(Icons.Traffic).ToArray();
            for (int i = 0; i < 10; i++)
            {
                for (int j = i + 1; j < 10; j++) { Assert.False(icons[i].SequenceEqual(icons[j]), i + " and " + j + " look alike"); }
            }
            int n = Icons.Size;
            // The ring (centre 52, 25, radius 10.5, 2 wide) is ink, inside it beside the digit is
            // paper, the cars are ink, the corner is paper.
            Assert.Equal(1f, icons[4][25 * n + 52 - 10]);
            Assert.Equal(0f, icons[4][25 * n + 52 - 6]);
            Assert.Equal(1f, icons[4][40 * n + 34]);
            Assert.Equal(0f, icons[4][(n - 1) * n + n - 1]);
        }

        [Fact]
        public void The_rear_car_stops_short_of_the_front_car()
        {
            float[] a = Icons.Traffic(2);
            int n = Icons.Size;
            // On the rear car's body, 2 px left of the front car's body (its left edge at x 19): the margin.
            Assert.Equal(0f, a[40 * n + 17]);
            Assert.Equal(1f, a[40 * n + 13]);
        }
    }
}
