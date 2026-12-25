using System.Globalization;

namespace NorasJalopyMods.Core.Tests
{
    public class FixOddDigitsRulesTests
    {
        public FixOddDigitsRulesTests() { CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; }

        [Theory]
        [InlineData(0.01f - 0.01f * 0.8f, "0.002")]    // a worn coil against itself: 0.001999999
        [InlineData(0.125f - 0.625f, "-0.5")]
        [InlineData(0.065f * 0.9f, "0.0585")]
        [InlineData(-0.00001f, "0")]
        [InlineData(24f, "24")]
        [InlineData(12.5f, "12.5")]
        public void Number(float value, string text) => Assert.Equal(text, FixOddDigitsRules.Number(value));

        [Theory]
        [InlineData("-0.050", "-0.05")]      // a cup sold
        [InlineData("-1.250", "-1.25")]
        [InlineData("01.250", "01.25")]
        [InlineData("01.50", "01.50")]
        [InlineData("05.00", "05.00")]
        [InlineData("12.00", "12.00")]
        [InlineData("00.00", "00.00")]
        [InlineData("6.3.00", "06.30")]      // refuelling with goods on the counter
        [InlineData("-9.950001.00", "-9.95")]
        [InlineData("SOLD", "SOLD")]
        [InlineData("", "")]
        public void Price(string game, string text) => Assert.Equal(text, FixOddDigitsRules.Price(game));

        [Fact]
        public void Price_reads_the_comma_of_the_culture()
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("-0.05", FixOddDigitsRules.Price("-0,050"));
            Assert.Equal("0,002", FixOddDigitsRules.Number(0.001999999f));
        }
    }
}
