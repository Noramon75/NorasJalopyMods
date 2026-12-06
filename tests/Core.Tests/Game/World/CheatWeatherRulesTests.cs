namespace NorasJalopyMods.Core.Tests
{
    public class CheatWeatherRulesTests
    {
        // Sun 0..39, fog 40..49, light rain 50..79, heavy rain 80..100.
        static readonly int[] Game = { 39, 49, 79, 100 };

        static bool[] Allowed(bool sun, bool fog, bool light, bool heavy) => new[] { sun, fog, light, heavy };

        [Fact]
        public void All_or_none_allowed_keeps_the_game_thresholds()
        {
            Assert.Null(CheatWeatherRules.Thresholds(Game, Allowed(true, true, true, true)));
            Assert.Null(CheatWeatherRules.Thresholds(Game, Allowed(false, false, false, false)));
        }

        [Theory]
        [InlineData(true, false, false, false, new[] { 100, 100, 100, 100 })]
        [InlineData(false, true, false, false, new[] { -1, 100, 100, 100 })]
        [InlineData(false, false, true, false, new[] { -1, -1, 100, 100 })]
        [InlineData(false, false, false, true, new[] { -1, -1, -1, 100 })]
        public void A_single_weather_takes_every_roll(bool sun, bool fog, bool light, bool heavy, int[] expected)
        {
            Assert.Equal(expected, CheatWeatherRules.Thresholds(Game, Allowed(sun, fog, light, heavy)));
        }

        [Fact]
        public void Left_out_weathers_give_their_share_to_the_others_in_proportion()
        {
            // No fog: sun 40 of 91 rolls, light rain 30, heavy rain 21, scaled to 101 rolls:
            // sun 0..43, light rain 44..77, heavy rain 78..100.
            int[] t = CheatWeatherRules.Thresholds(Game, Allowed(true, false, true, true));
            Assert.Equal(new[] { 43, 43, 77, 100 }, t);
        }

        [Fact]
        public void A_weather_the_game_never_rolls_here_gets_an_equal_share_only_when_alone()
        {
            int[] noHeavy = { 39, 49, 100, 100 };   // the first level never rolls heavy rain
            Assert.Equal(new[] { -1, -1, -1, 100 }, CheatWeatherRules.Thresholds(noHeavy, Allowed(false, false, false, true)));
            Assert.Equal(new[] { 100, 100, 100, 100 }, CheatWeatherRules.Thresholds(noHeavy, Allowed(true, false, false, true)));
        }

        // Road (CheatRoad): good 0..49, poor 50..79, bad 80..100 (the bad band ends at 100).
        [Theory]
        [InlineData(true, false, false, new[] { 100, 100, 100 })]
        [InlineData(false, false, true, new[] { -1, -1, 100 })]
        [InlineData(true, false, true, new[] { 70, 70, 100 })]
        [InlineData(false, true, true, new[] { -1, 58, 100 })]
        public void Three_bands_as_the_road_uses_them(bool good, bool poor, bool bad, int[] expected)
        {
            Assert.Equal(expected, CheatWeatherRules.Thresholds(new[] { 49, 79, 100 }, new[] { good, poor, bad }));
        }
    }
}
