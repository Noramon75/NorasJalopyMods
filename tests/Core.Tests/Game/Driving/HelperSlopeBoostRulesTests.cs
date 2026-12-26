namespace NorasJalopyMods.Core.Tests
{
    // How much Slopes brake less and Uphill speed kept at about 30 km/h raise the game's torque.
    public class HelperSlopeBoostRulesTests
    {
        [Theory]
        [InlineData(0f)]
        [InlineData(0.01f)]
        [InlineData(-0.2f)]
        public void Flat_or_downhill_changes_nothing(float slope)
        {
            Assert.Equal(0f, HelperSlopeBoostRules.Extra(true, true, 10f, slope));
            Assert.Equal(0f, HelperSlopeBoostRules.Extra(true, true, 80f, slope));
        }

        [Fact]
        public void Less_slope_braking_grows_with_the_slope_up_to_half_again()
        {
            Assert.Equal(0.25f, HelperSlopeBoostRules.Extra(true, false, 50f, 0.05f), 4);
            Assert.Equal(0.5f, HelperSlopeBoostRules.Extra(true, false, 50f, 0.1f), 4);
            Assert.Equal(0.5f, HelperSlopeBoostRules.Extra(true, false, 50f, 0.3f), 4);
        }

        [Fact]
        public void Minimum_uphill_speed_doubles_at_most_and_only_below_30()
        {
            Assert.Equal(0.5f, HelperSlopeBoostRules.Extra(false, true, 20f, 0.05f), 4);
            Assert.Equal(1f, HelperSlopeBoostRules.Extra(false, true, 20f, 0.3f), 4);
            Assert.Equal(0f, HelperSlopeBoostRules.Extra(false, true, 30f, 0.3f));
            // Above 30 Slopes brake less takes over when it is on.
            Assert.Equal(0.5f, HelperSlopeBoostRules.Extra(true, true, 30f, 0.3f), 4);
        }

        [Fact]
        public void Without_either_mod_nothing_is_added()
        {
            Assert.Equal(0f, HelperSlopeBoostRules.Extra(false, false, 10f, 0.3f));
        }

        [Fact]
        public void A_kerb_hardly_moves_the_smoothed_slope()
        {
            float s = 0f;
            // 0.1 s on a kerb that reads 0.8, in 50 physics steps per second.
            for (int i = 0; i < 5; i++) { s = HelperSlopeBoostRules.Smooth(s, 0.8f, 0.02f); }
            Assert.Equal(0f, HelperSlopeBoostRules.Extra(true, true, 10f, s));
        }

        [Fact]
        public void A_steady_climb_reaches_its_slope_within_a_few_seconds()
        {
            float s = 0f;
            for (int i = 0; i < 250; i++) { s = HelperSlopeBoostRules.Smooth(s, 0.08f, 0.02f); }
            Assert.InRange(s, 0.078f, 0.08f);
        }
    }
}
