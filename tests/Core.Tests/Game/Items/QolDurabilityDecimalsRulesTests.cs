using System.Globalization;

namespace NorasJalopyMods.Core.Tests
{
    public class QolDurabilityDecimalsRulesTests
    {
        [Theory]
        [InlineData(73.44f, "73.4")]
        [InlineData(73f, "73.0")]
        [InlineData(0.04f, "0.0")]
        [InlineData(100f, "100.0")]
        public void The_condition_gets_one_decimal(float value, string expected)
        {
            Assert.Equal(expected, QolDurabilityDecimalsRules.Condition(value, true, CultureInfo.InvariantCulture));
        }

        [Theory]
        [InlineData(73f, "73")]
        [InlineData(2.5f, "2.5")]
        public void Off_prints_the_float_as_the_game_does(float value, string expected)
        {
            Assert.Equal(expected, QolDurabilityDecimalsRules.Condition(value, false, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void The_separator_follows_the_culture()
        {
            Assert.Equal("73,4", QolDurabilityDecimalsRules.Condition(73.44f, true, new CultureInfo("de-DE")));
        }

        [Theory]
        [InlineData(0f, "remaining: 3.0")]
        [InlineData(1.25f, "remaining: 1.8")]
        [InlineData(2.96f, "remaining: 0.0")]
        [InlineData(3f, "remaining: 0.0")]
        [InlineData(3.2f, "remaining: 0.0")]
        public void The_kit_line_shows_the_budget_left(float spent, string expected)
        {
            Assert.Equal(expected, QolDurabilityDecimalsRules.Remaining(spent, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void The_kit_line_uses_the_culture_s_separator()
        {
            Assert.Equal("remaining: 2,5", QolDurabilityDecimalsRules.Remaining(0.5f, new CultureInfo("de-DE")));
        }
    }
}
