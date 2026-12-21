namespace NorasJalopyMods.Core.Tests
{
    public class QolJackOnBricksRulesTests
    {
        [Theory]
        [InlineData(true, false, false, false)]
        [InlineData(false, true, false, false)]
        [InlineData(true, true, false, false)]
        public void A_missing_tyre_with_the_other_tight_or_missing_lets_the_jack_down(bool frontMissing, bool rearMissing, bool frontLoose, bool rearLoose)
        {
            Assert.True(QolJackOnBricksRules.Lowers(frontMissing, rearMissing, frontLoose, rearLoose));
        }

        [Fact]
        public void A_loose_bolt_of_a_missing_tyre_does_not_count()
        {
            Assert.True(QolJackOnBricksRules.Lowers(true, false, true, false));
        }

        [Theory]
        [InlineData(true, false, false, true)]
        [InlineData(false, true, true, false)]
        public void A_fitted_tyre_with_a_loose_bolt_still_sticks_the_jack(bool frontMissing, bool rearMissing, bool frontLoose, bool rearLoose)
        {
            Assert.False(QolJackOnBricksRules.Lowers(frontMissing, rearMissing, frontLoose, rearLoose));
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void Both_tyres_fitted_leaves_the_game_deciding(bool frontLoose, bool rearLoose)
        {
            Assert.False(QolJackOnBricksRules.Lowers(false, false, frontLoose, rearLoose));
        }
    }
}
