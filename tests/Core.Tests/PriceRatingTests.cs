namespace NorasJalopyMods.Core.Tests
{
    public class PriceRatingTests
    {
        [Theory]
        [InlineData(4, 7.3f, true, " (\u00D813.8 >>>)")]    // tobacco, cheap buy: good
        [InlineData(4, 3.6f, false, " (<<< \u00D816.3)")]   // tobacco, cheap sell: bad
        [InlineData(0, 51.2f, true, " (\u00D851.3)")]       // alcohol, middle band
        [InlineData(0, 82.5f, true, " (<<< \u00D851.3)")]   // alcohol, buy at the maximum
        [InlineData(0, 110f, false, " (\u00D860.0 >>>)")]   // alcohol, sell at the maximum
        [InlineData(2, 4.5f, false, " (\u00D82.6 >>>)")]    // coffee sells in the buy range
        [InlineData(0, 500f, true, " (<<< \u00D851.3)")]    // above the range: clamped
        [InlineData(0, 1f, true, " (\u00D851.3 >>>)")]      // below the range: clamped
        public void Rates_the_price_against_the_regular_range(int good, float value, bool buy, string expected)
        {
            Assert.Equal(expected, PriceRating.Suffix(good, value, buy));
        }

        [Theory]
        [InlineData(-1, 5f)]
        [InlineData(6, 5f)]
        [InlineData(0, 0f)]
        public void No_text_for_unknown_goods_or_no_price(int good, float value)
        {
            Assert.Equal("", PriceRating.Suffix(good, value, true));
        }
    }
}
