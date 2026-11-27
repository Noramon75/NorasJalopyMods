namespace NorasJalopyMods.Core.Tests
{
    public class PriceRatingTests
    {
        [Theory]
        [InlineData(4, 7.3f, true, ">>>")]     // tobacco, cheap buy: good
        [InlineData(4, 3.6f, false, "<<<")]    // tobacco, cheap sell: bad
        [InlineData(0, 51.2f, true, "Ø")] // alcohol, middle band
        [InlineData(0, 82.5f, true, "<<<")]    // alcohol, buy at the maximum
        [InlineData(0, 110f, false, ">>>")]    // alcohol, sell at the maximum
        [InlineData(2, 4.5f, false, ">>>")]    // coffee sells in the buy range
        [InlineData(0, 500f, true, "<<<")]     // above the range: clamped
        [InlineData(0, 1f, true, ">>>")]       // below the range: clamped
        [InlineData(0, 40f, true, ">")]        // alcohol, a bit cheap
        public void Rates_the_price_against_the_regular_range(int good, float value, bool buy, string expected)
        {
            Assert.Equal(expected, PriceRating.Arrows(good, value, buy));
        }

        [Theory]
        [InlineData(-1, 5f)]
        [InlineData(6, 5f)]
        [InlineData(0, 0f)]
        public void No_rating_for_unknown_goods_or_no_price(int good, float value)
        {
            Assert.Equal("", PriceRating.Arrows(good, value, true));
        }

        [Fact]
        public void Mean_is_the_middle_of_the_regular_range()
        {
            Assert.Equal("Ø13.8", PriceRating.Mean(4, true));
            Assert.Equal("Ø16.3", PriceRating.Mean(4, false));
        }

        const string Buy = "Einkaufswert", Sell = "Verkaufswert";

        [Fact]
        public void Neither_mod_keeps_the_game_text()
        {
            Assert.Null(PriceRating.Notepad(Buy, Sell, 7.3f, 3.6f, 4, true, false, false));
        }

        [Fact]
        public void Rating_marks_the_buy_value_in_a_shop()
        {
            Assert.Equal("Einkaufswert : 7.3 >>>", PriceRating.Notepad(Buy, Sell, 7.3f, 3.6f, 4, false, true, false));
        }

        [Fact]
        public void Rating_marks_the_sell_value_of_a_purchased_good_and_keeps_the_buy_line()
        {
            Assert.Equal("Verkaufswert : 3.6 <<<\n(Einkaufswert : 7.3)", PriceRating.Notepad(Buy, Sell, 7.3f, 3.6f, 4, true, true, false));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Both_values_put_buy_first_without_brackets(bool purchased)
        {
            Assert.Equal("Einkaufswert : 7.3\nVerkaufswert : 3.6", PriceRating.Notepad(Buy, Sell, 7.3f, 3.6f, 4, purchased, false, true));
            Assert.Equal("Einkaufswert : 7.3 >>>  Ø13.8\nVerkaufswert : 3.6 <<<  Ø16.3", PriceRating.Notepad(Buy, Sell, 7.3f, 3.6f, 4, purchased, true, true));
        }
    }
}
