namespace NorasJalopyMods.Core.Tests
{
    public class EcoMoneyCentsRulesTests
    {
        static (int Whole, int Cents) Pay(int cents, float price)
        {
            EcoMoneyCentsRules.Pay(cents, price, out int whole, out int rest);
            return (whole, rest);
        }

        [Theory]
        // A purchase: the whole units leave the wallet, the cents are carried.
        [InlineData(0, 12.3f, -13, 70)]
        [InlineData(0, 10f, -10, 0)]
        [InlineData(50, 0.05f, 0, 45)]
        [InlineData(0, 0.05f, -1, 95)]
        [InlineData(5, 0.05f, 0, 0)]
        [InlineData(99, 0.01f, 0, 98)]
        [InlineData(0, 0.01f, -1, 99)]
        // A sale (negative net price) pays out.
        [InlineData(0, -12.3f, 12, 30)]
        [InlineData(80, -0.25f, 1, 5)]
        [InlineData(99, -0.01f, 1, 0)]
        [InlineData(0, -0.05f, 0, 5)]
        // No change.
        [InlineData(37, 0f, 0, 37)]
        // Float noise: 12.3f * 100 is 1230.0000x, 1.1f * 100 is 110.00000x.
        [InlineData(0, 1.1f, -2, 90)]
        [InlineData(0, 4.35f, -5, 65)]
        [InlineData(0, 0.1f, -1, 90)]
        public void Pay_carries_the_exact_remainder(int cents, float price, int whole, int rest)
        {
            Assert.Equal((whole, rest), Pay(cents, price));
        }

        [Fact]
        public void Pay_crossing_zero_keeps_cents_between_0_and_99()
        {
            // 0.30 held, a net sale of 0.70 gives exactly 1.00; a net purchase of 0.31 leaves -0.01 = whole -1, 99 cents.
            Assert.Equal((1, 0), Pay(30, -0.70f));
            Assert.Equal((-1, 99), Pay(30, 0.31f));
        }

        [Fact]
        public void Pay_in_sequence_matches_the_sum_of_prices()
        {
            int cents = 0, wealth = 100;
            float[] prices = { 0.05f, 2.35f, -1.1f, 0.05f, 0.05f, 7.9f, -0.15f };
            foreach (float p in prices)
            {
                EcoMoneyCentsRules.Pay(cents, p, out int whole, out int rest);
                wealth += whole;
                cents = rest;
            }
            // 100 - 0.05 - 2.35 + 1.10 - 0.05 - 0.05 - 7.90 + 0.15 = 90.85
            Assert.Equal((90, 85), (wealth, cents));
        }

        [Theory]
        [InlineData(12.3f, 1230)]
        [InlineData(-12.3f, -1230)]
        [InlineData(0.05f, 5)]
        [InlineData(0.006f, 1)]
        [InlineData(0.004f, 0)]
        [InlineData(0f, 0)]
        public void PriceCents_rounds_to_the_nearest_cent(float price, int expected)
        {
            Assert.Equal(expected, EcoMoneyCentsRules.PriceCents(price));
        }

        [Fact]
        public void Funds_count_the_cents_with_a_tolerance_below_half_a_cent()
        {
            Assert.True(EcoMoneyCentsRules.Funds(10, 50) >= 10.5f);
            Assert.True(EcoMoneyCentsRules.Funds(10, 0) >= 9.9f + 0.1f);
            Assert.False(EcoMoneyCentsRules.Funds(10, 0) >= 10.01f);
            Assert.False(EcoMoneyCentsRules.Funds(10, 49) >= 10.5f);
        }

        [Theory]
        [InlineData(123, 45, "123.45")]
        [InlineData(0, 5, "0.05")]
        [InlineData(7, 0, "7.00")]
        [InlineData(10000, 99, "10000.99")]
        // A debt: the whole part rounded down plus the cents, shown without a minus sign.
        [InlineData(-7, 50, "6.50")]
        [InlineData(-7, 0, "7.00")]
        [InlineData(-1, 50, "0.50")]
        [InlineData(-1, 99, "0.01")]
        [InlineData(-15, 30, "14.70")]
        public void Text_has_two_decimals(int whole, int cents, string expected)
        {
            Assert.Equal(expected, EcoMoneyCentsRules.Text(whole, cents));
        }

        [Fact]
        public void Text_ignores_the_culture()
        {
            var old = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                Assert.Equal("1234.50", EcoMoneyCentsRules.Text(1234, 50));
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        }

        [Theory]
        [InlineData(123, 45, 12345)]
        [InlineData(0, 5, 5)]
        [InlineData(7, 0, 700)]
        [InlineData(30000000, 0, 0)]
        [InlineData(-7, 50, -650)]
        [InlineData(-7, 0, -700)]
        [InlineData(-1, 99, -1)]
        [InlineData(-30000000, 0, 0)]
        public void Encode_stores_the_amount_in_cents(int whole, int cents, int expected)
        {
            Assert.Equal(expected, EcoMoneyCentsRules.Encode(whole, cents));
        }

        [Theory]
        [InlineData(12345, 123, 45)]
        [InlineData(5, 0, 5)]
        [InlineData(700, 7, 0)]
        // Left from a save made while the mod was off: the whole part differs.
        [InlineData(12345, 124, 0)]
        [InlineData(12345, 0, 0)]
        [InlineData(-1, 0, 0)]
        // A debt: the whole part is rounded down.
        [InlineData(-650, -7, 50)]
        [InlineData(-700, -7, 0)]
        [InlineData(-1, -1, 99)]
        [InlineData(-650, -6, 0)]
        // A save that stored 0 for a debt keeps no cents.
        [InlineData(0, -7, 0)]
        public void Decode_uses_the_value_only_for_the_same_whole_part(int stored, int whole, int expected)
        {
            Assert.Equal(expected, EcoMoneyCentsRules.Decode(stored, whole));
        }

        [Theory]
        [InlineData(-7, 50)]
        [InlineData(-1, 1)]
        [InlineData(0, 0)]
        [InlineData(42, 7)]
        public void A_saved_amount_loads_as_it_was(int whole, int cents)
        {
            Assert.Equal(cents, EcoMoneyCentsRules.Decode(EcoMoneyCentsRules.Encode(whole, cents), whole));
        }
    }
}
