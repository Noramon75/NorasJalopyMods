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
    }
}
