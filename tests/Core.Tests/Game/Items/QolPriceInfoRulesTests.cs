namespace NorasJalopyMods.Core.Tests
{
    public class QolPriceInfoRulesTests
    {
        [Theory]
        [InlineData(4, 7.3f, true, "\u22D9")]     // tobacco, cheap buy: good
        [InlineData(4, 3.6f, false, "\u22D8")]    // tobacco, cheap sell: bad
        [InlineData(0, 51.2f, true, "")] // alcohol, middle band
        [InlineData(0, 82.5f, true, "\u22D8")]    // alcohol, buy at the maximum
        [InlineData(0, 110f, false, "\u22D9")]    // alcohol, sell at the maximum
        [InlineData(2, 4.5f, false, "\u22D9")]    // coffee sells in the buy range
        [InlineData(0, 500f, true, "\u22D8")]     // above the range: clamped
        [InlineData(0, 1f, true, "\u22D9")]       // below the range: clamped
        [InlineData(0, 40f, true, ">")]        // alcohol, a bit cheap
        public void Rates_the_price_against_the_regular_range(int good, float value, bool buy, string expected)
        {
            Assert.Equal(expected, QolPriceInfoRules.Arrows(good, value, buy));
        }

        [Theory]
        [InlineData(-1, 5f)]
        [InlineData(6, 5f)]
        [InlineData(0, 0f)]
        public void No_rating_for_unknown_goods_or_no_price(int good, float value)
        {
            Assert.Equal("", QolPriceInfoRules.Arrows(good, value, true));
        }

        const string Buy = "Einkaufswert", Sell = "Verkaufswert";

        [Fact]
        public void Neither_mod_keeps_the_game_text()
        {
            Assert.Null(QolPriceInfoRules.Notepad(Buy, Sell, 7.3f, 3.6f, 4, true, false, false));
        }

        [Fact]
        public void Rating_marks_the_buy_value_in_a_shop()
        {
            Assert.Equal("Eink.: 7.3 \u22D9 \u00D813.8", QolPriceInfoRules.Notepad(Buy, Sell, 7.3f, 3.6f, 4, false, true, false));
        }

        [Fact]
        public void Rating_marks_the_sell_value_of_a_purchased_good_and_keeps_the_buy_line()
        {
            Assert.Equal("Verk.: 3.6 \u22D8 \u00D816.3\n(Eink.: 7.3)", QolPriceInfoRules.Notepad(Buy, Sell, 7.3f, 3.6f, 4, true, true, false));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Both_values_put_buy_first_without_brackets(bool purchased)
        {
            Assert.Equal("Eink.: 7.3\nVerk.: 3.6", QolPriceInfoRules.Notepad(Buy, Sell, 7.3f, 3.6f, 4, purchased, false, true));
            Assert.Equal("Eink.: 7.3 \u22D9 \u00D813.8\nVerk.: 3.6 \u22D8 \u00D816.3", QolPriceInfoRules.Notepad(Buy, Sell, 7.3f, 3.6f, 4, purchased, true, true));
        }

        [Theory]
        [InlineData("Einkaufswert", "Eink.")]
        [InlineData("Verkaufswert", "Verk.")]
        [InlineData("Buy Value", "Buy")]
        [InlineData("Sell Value", "Sell")]
        [InlineData("Preis", "Preis")]
        public void Labels_are_shortened(string label, string expected)
        {
            Assert.Equal(expected, QolPriceInfoRules.Short(label));
        }

        [Fact]
        public void The_middle_band_shows_only_the_average()
        {
            Assert.Equal("Eink.: 51.2 \u00D851.3", QolPriceInfoRules.Notepad(Buy, Sell, 51.2f, 0f, 0, false, true, false));
        }

        [Theory]
        [InlineData(4, 7.3f, true)]
        [InlineData(0, 999.99f, false)]
        [InlineData(0, 82.5f, true)]
        public void A_rated_line_fits_the_notepad(int good, float value, bool buy)
        {
            string text = QolPriceInfoRules.Notepad(Buy, Sell, buy ? value : 1f, buy ? 1f : value, good, !buy, true, false);
            Assert.True(text.Split('\n')[0].Length <= 23, text);
        }
    }
}
