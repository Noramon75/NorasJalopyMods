namespace NorasJalopyMods.Core.Tests
{
    public class QolPriceInfoRulesTests
    {
        // The symbols of a rated value line: the characters around the average.
        static string Symbols(int good, float value, bool buy)
        {
            string line = QolPriceInfoRules.Column("X", value, good, buy, true).Split('\n')[1];
            int bar = line.IndexOf('|');
            return (line.Substring(bar + 2, 1) + line.Substring(line.Length - 1)).Replace(' ', '_');
        }

        [Theory]
        [InlineData(4, 7.3f, true, "_⋙")]     // tobacco, cheap buy: good
        [InlineData(4, 3.6f, false, "⋘_")]    // tobacco, cheap sell: bad
        [InlineData(0, 51.2f, true, "__")]         // alcohol, middle band
        [InlineData(0, 82.5f, true, "⋘_")]    // alcohol, buy at the maximum
        [InlineData(0, 110f, false, "_⋙")]    // alcohol, sell at the maximum
        [InlineData(2, 4.5f, false, "_⋙")]    // coffee sells in the buy range
        [InlineData(0, 500f, true, "⋘_")]     // above the range: clamped
        [InlineData(0, 1f, true, "_⋙")]       // below the range: clamped
        [InlineData(0, 40f, true, "_>")]           // alcohol, a bit cheap
        [InlineData(0, 70f, true, "≪_")]      // alcohol, a bit dear
        public void Rates_the_price_against_the_regular_range(int good, float value, bool buy, string expected)
        {
            Assert.Equal(expected, Symbols(good, value, buy));
        }

        [Theory]
        [InlineData(-1, 5f)]
        [InlineData(6, 5f)]
        [InlineData(0, 0f)]
        public void No_rating_for_unknown_goods_or_no_price(int good, float value)
        {
            Assert.Equal("Buy:\n" + (value == 0f ? "0.00" : "5.00"), QolPriceInfoRules.Column("Buy", value, good, true, true));
        }

        [Fact]
        public void A_column_has_two_decimals_and_a_rating_with_the_average()
        {
            Assert.Equal("Buy:\n7.30 | _ Ø13.75 ⋙".Replace("_", " "), QolPriceInfoRules.Column("Buy", 7.3f, 4, true, true));
            Assert.Equal("Sell:\n3.60 | ⋘ Ø16.25  ", QolPriceInfoRules.Column("Sell", 3.6f, 4, false, true));
            Assert.Equal("Buy:\n51.20 |   Ø51.25  ", QolPriceInfoRules.Column("Buy", 51.2f, 0, true, true));
            Assert.Equal("Buy:\n7.30", QolPriceInfoRules.Column("Buy", 7.3f, 4, true, false));
        }

        [Fact]
        public void The_decimal_separator_is_a_point()
        {
            var old = System.Threading.Thread.CurrentThread.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            try { Assert.Equal("Buy:\n7.30", QolPriceInfoRules.Column("Buy", 7.3f, 4, true, false)); }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        }

        [Theory]
        [InlineData(4, 7.3f, true)]
        [InlineData(0, 999.99f, false)]
        [InlineData(0, 82.5f, true)]
        [InlineData(0, 51.2f, true)]
        [InlineData(2, 3.6f, false)]
        public void A_rated_line_has_a_constant_length_that_fits_the_label(int good, float value, bool buy)
        {
            string line = QolPriceInfoRules.Column("X", value, good, buy, true).Split('\n')[1];
            string mean = QolPriceInfoRules.Mean(good, buy);
            Assert.Equal(QolPriceInfoRules.Column("X", value, good, buy, false).Split('\n')[1].Length + 7 + mean.Length, line.Length);
            Assert.True(line.Length <= 23, line);
        }

        [Fact]
        public void The_columns_take_the_games_labels_or_the_english_word_without_one()
        {
            Assert.Equal("Einkaufswert:\n7.30", QolPriceInfoRules.Left(" Einkaufswert ", 7.3f, 2, true, false, true));
            Assert.Equal("Verkaufswert:\n3.60", QolPriceInfoRules.Right("Verkaufswert", 3.6f, 2, true, false, true));
            Assert.Equal(PlainBuy, QolPriceInfoRules.Left("", 7.3f, 2, true, false, true));
            Assert.Equal(PlainSell, QolPriceInfoRules.Right(null, 3.6f, 2, true, false, true));
        }

        [Fact]
        public void A_part_shows_buy_over_sell_with_buy_and_sell_value_only()
        {
            Assert.Equal("Einkaufswert: 50.00\nVerkaufswert: 25.00", QolPriceInfoRules.Part("Einkaufswert", "Verkaufswert", 50f, 25f, true));
            Assert.Equal("Buy: 0.00\nSell: 999.99", QolPriceInfoRules.Part("", null, 0f, 999.99f, true));
            Assert.Null(QolPriceInfoRules.Part("Einkaufswert", "Verkaufswert", 50f, 25f, false));
            Assert.True("Verkaufswert: 999.99".Length <= 23);
        }

        [Fact]
        public void Narrower_trade_prices_rate_against_the_narrowed_range()
        {
            // Alcohol buy: 20 - 82.5 regularly, 21.5 - 78 narrowed (base 43 - 52).
            Assert.Equal(-2, QolPriceInfoRules.Goodness(0, 72f, true));
            Assert.Equal(-3, QolPriceInfoRules.Goodness(0, 72f, true, EcoNarrowTradeRules.Share));
            Assert.Equal("\u00D851.25", QolPriceInfoRules.Mean(0, true));
            Assert.Equal("\u00D849.75", QolPriceInfoRules.Mean(0, true, EcoNarrowTradeRules.Share));
            // Pharmaceuticals buy: average 18.75 regularly, 18.25 narrowed.
            Assert.Equal("Buy:\n18.25 |   \u00D818.25  ", QolPriceInfoRules.Left("Buy", 18.25f, 1, false, true, false, EcoNarrowTradeRules.Share));
            Assert.Equal("Buy:\n18.25 |   \u00D818.75  ", QolPriceInfoRules.Left("Buy", 18.25f, 1, false, true, false));
        }

        [Theory]
        [InlineData(47.3f, 0)]
        [InlineData(15.5f, 1)]
        [InlineData(2.2f, 2)]
        [InlineData(0.9f, 3)]
        [InlineData(12f, 4)]
        [InlineData(4.4f, 5)]
        [InlineData(30f, -1)]
        [InlineData(0f, -1)]
        public void A_base_price_tells_its_good(float basePrice, int good)
        {
            Assert.Equal(good, QolPriceInfoRules.GoodOfBase(basePrice));
        }

        [Fact]
        public void The_base_range_is_narrowed_only_on_request()
        {
            QolPriceInfoRules.BaseRange(3, 0f, out float lo, out float hi);
            Assert.Equal((0.5f, 1.25f), (lo, hi));
            QolPriceInfoRules.BaseRange(3, EcoNarrowTradeRules.Share, out lo, out hi);
            Assert.Equal((0.65f, 1.1f), (lo, hi));
        }

        [Fact]
        public void Hard_plus_rates_against_the_quarter_narrowed_range()
        {
            // Alcohol base 40 - 55 narrowed by 0.25: 43.75 - 51.25; buy range 21.875 - 76.875.
            QolPriceInfoRules.BaseRange(0, 0.25f, out float lo, out float hi);
            Assert.Equal((43.75f, 51.25f), (lo, hi));
            Assert.Equal("\u00D849.38", QolPriceInfoRules.Mean(0, true, 0.25f));
        }

        [Fact]
        public void The_longest_rated_line_is_twenty_characters()
        {
            Assert.Equal(20, "999.99 | ⋘ Ø999.99  ".Length);
        }

        [Fact]
        public void Both_mods_off_keep_the_game_text()
        {
            Assert.Null(QolPriceInfoRules.Left("Buy", 7.3f, 2, true, false, false));
            Assert.Null(QolPriceInfoRules.Right("Sell", 3.6f, 2, true, false, false));
        }

        // Coffee (2): buy 7.3 is far above its range, sell 3.6 in the upper part of the buy range.
        const string RatedBuy = "Buy:\n7.30 | ⋘ Ø2.63  ", RatedSell = "Sell:\n3.60 |   Ø2.63 ≫";
        const string PlainBuy = "Buy:\n7.30", PlainSell = "Sell:\n3.60";

        [Fact]
        public void Rating_alone_in_a_shop_rates_the_buy_column_only()
        {
            Assert.Equal(RatedBuy, QolPriceInfoRules.Left("Buy", 7.3f, 2, false, true, false));
            Assert.Null(QolPriceInfoRules.Right("Sell", 3.6f, 2, false, true, false));
        }

        [Fact]
        public void Rating_alone_once_purchased_rates_the_sell_column_only()
        {
            Assert.Equal(PlainBuy, QolPriceInfoRules.Left("Buy", 7.3f, 2, true, true, false));
            Assert.Equal(RatedSell, QolPriceInfoRules.Right("Sell", 3.6f, 2, true, true, false));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Both_values_alone_show_plain_values_in_both_columns(bool purchased)
        {
            Assert.Equal(PlainBuy, QolPriceInfoRules.Left("Buy", 7.3f, 2, purchased, false, true));
            Assert.Equal(PlainSell, QolPriceInfoRules.Right("Sell", 3.6f, 2, purchased, false, true));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Both_mods_rate_both_columns(bool purchased)
        {
            Assert.Equal(RatedBuy, QolPriceInfoRules.Left("Buy", 7.3f, 2, purchased, true, true));
            Assert.Equal(RatedSell, QolPriceInfoRules.Right("Sell", 3.6f, 2, purchased, true, true));
        }
    }
}
