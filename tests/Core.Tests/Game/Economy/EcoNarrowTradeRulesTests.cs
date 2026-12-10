namespace NorasJalopyMods.Core.Tests
{
    public class EcoNarrowTradeRulesTests
    {
        // The base ranges of the six trade goods (Store.RandomizeBasePrices) and their narrowed ranges.
        [Theory]
        [InlineData(40f, 55f, 43f, 52f)]      // alcohol
        [InlineData(15f, 20f, 16f, 19f)]      // pharmaceuticals
        [InlineData(1.5f, 3f, 1.8f, 2.7f)]    // coffee
        [InlineData(0.5f, 1.25f, 0.65f, 1.1f)] // textiles
        [InlineData(10f, 15f, 11f, 14f)]      // tobacco
        [InlineData(3f, 5.5f, 3.5f, 5f)]      // meat
        public void Each_end_moves_a_fifth_of_the_range_towards_the_middle(float lo, float hi, float narrowLo, float narrowHi)
        {
            EcoNarrowTradeRules.Narrow(lo, hi, out float l, out float h);
            Assert.Equal(narrowLo, l);
            Assert.Equal(narrowHi, h);
        }

        [Fact]
        public void The_range_keeps_its_middle_and_sixty_percent_of_its_width()
        {
            EcoNarrowTradeRules.Narrow(3f, 5.5f, out float l, out float h);
            Assert.Equal((3f + 5.5f) / 2f, (l + h) / 2f, 5);
            Assert.Equal(0.6f * 2.5f, h - l, 5);
        }

        [Theory]
        [InlineData(0, true, 0f, 0f)]       // the store sells none
        [InlineData(0, false, 86f, 104f)]
        [InlineData(1, true, 64.5f, 78f)]
        [InlineData(2, true, 43f, 52f)]
        [InlineData(3, false, 21.5f, 26f)]
        [InlineData(5, true, 21.5f, 26f)]
        [InlineData(5, false, 10.75f, 13f)]
        [InlineData(6, true, 0f, 0f)]       // unknown tier
        public void A_tier_range_is_the_base_range_times_the_tier_factor(int tier, bool buy, float lo, float hi)
        {
            EcoNarrowTradeRules.TierRange(43f, 52f, tier, buy, out float l, out float h);
            Assert.Equal(lo, l, 4);
            Assert.Equal(hi, h, 4);
        }

        [Theory]
        [InlineData(40f, 55f, 0.25f, 43.75f, 51.25f)]
        [InlineData(40f, 55f, 0.2f, 43f, 52f)]
        [InlineData(0.5f, 1.25f, 0.2f, 0.65f, 1.1f)]
        [InlineData(3f, 5.5f, 0f, 3f, 5.5f)]
        public void Narrow_with_a_share(float lo, float hi, float share, float narrowLo, float narrowHi)
        {
            EcoNarrowTradeRules.Narrow(lo, hi, share, out float l, out float h);
            Assert.Equal((narrowLo, narrowHi), (l, h));
        }
    }
}
