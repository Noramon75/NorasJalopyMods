namespace NorasJalopyMods.Core.Tests
{
    public class FixEmptyCrateRulesTests
    {
        [Theory]
        [InlineData(0, false, true)]
        [InlineData(-1, false, true)]
        [InlineData(0, true, false)]
        [InlineData(1, false, false)]
        [InlineData(3, true, false)]
        public void An_opened_crate_unfolds_when_it_is_empty_and_has_not_unfolded(int items, bool unfolded, bool expected)
        {
            Assert.Equal(expected, FixEmptyCrateRules.ShouldUnfold(items, unfolded));
        }

        [Theory]
        [InlineData(true, false, 1f, true)]
        [InlineData(true, false, 1.4f, true)]
        [InlineData(true, false, 0.73f, false)]
        [InlineData(true, true, 1f, false)]
        [InlineData(false, false, 5f, false)]
        public void The_crate_waits_until_its_opening_has_played(bool inOpening, bool inTransition, float time, bool expected)
        {
            Assert.Equal(expected, FixEmptyCrateRules.OpeningPlayed(inOpening, inTransition, time));
        }
    }
}
