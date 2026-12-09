namespace NorasJalopyMods.Core.Tests
{
    public class QolNoTippingRulesTests
    {
        [Theory]
        [InlineData(4f, 2f)]    // within the limit: free
        [InlineData(-5f, -2f)]  // at the limit: free
        [InlineData(8f, -1f)]   // beyond, rolling back: free
        [InlineData(-8f, 1f)]
        [InlineData(8f, 0f)]
        public void Within_the_limit_or_rolling_back_nothing_is_taken_out(float roll, float rate)
        {
            Assert.Equal(0f, QolNoTippingRules.OutwardRate(roll, rate, 5f));
        }

        [Theory]
        [InlineData(8f, 1.5f)]
        [InlineData(-8f, -1.5f)]
        [InlineData(40f, 3f)]
        public void Beyond_the_limit_every_outward_roll_speed_is_taken_out(float roll, float rate)
        {
            Assert.Equal(rate, QolNoTippingRules.OutwardRate(roll, rate, 5f));
        }
    }
}
