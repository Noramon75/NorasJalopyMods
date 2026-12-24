using System.Globalization;

namespace NorasJalopyMods.Core.Tests
{
    public class QolFuelDecimalsRulesTests
    {
        [Theory]
        [InlineData(9.64f, "9.6")]
        [InlineData(0.4f, "0.4")]
        [InlineData(10f, "10.0")]
        [InlineData(0.02f, "0.1")] // the car still runs
        [InlineData(0f, "0")]      // really empty
        public void Litres_have_one_decimal_and_zero_means_empty(float litres, string text)
        {
            Assert.Equal(text, QolFuelDecimalsRules.Litres(litres, true, CultureInfo.InvariantCulture));
        }

        [Fact]
        public void Off_prints_the_game_s_rounded_number() => Assert.Equal("10", QolFuelDecimalsRules.Litres(10f, false, CultureInfo.InvariantCulture));

        [Fact]
        public void The_culture_decides_the_separator() => Assert.Equal("0,4", QolFuelDecimalsRules.Litres(0.4f, true, new CultureInfo("de-DE")));
    }
}
