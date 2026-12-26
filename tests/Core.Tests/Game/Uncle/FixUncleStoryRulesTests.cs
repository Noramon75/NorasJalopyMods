namespace NorasJalopyMods.Core.Tests
{
    // The rules of Fix: Uncle's story skipped by leaving him.
    public class FixUncleStoryRulesTests
    {
        [Theory]
        [InlineData(false, true, 2, 3, true)]   // left in Sturovo, player in Letenye
        [InlineData(false, true, 2, 0, true)]   // left in Sturovo, player at home
        [InlineData(false, true, 2, 2, false)]  // in his town
        [InlineData(false, false, 0, 3, false)] // no entry: the game as it is
        [InlineData(true, true, 2, 3, false)]   // after the story
        public void The_uncle_is_kept_away_only_outside_his_town(bool gone, bool hasStored, int stored, int town, bool hides)
        {
            Assert.Equal(hides, FixUncleStoryRules.Hides(gone, hasStored, stored, town));
        }

        [Theory]
        [InlineData(false, 1f, true, false, false, true)]
        [InlineData(false, 1f, false, true, false, true)]
        [InlineData(false, 1f, false, false, true, true)]
        [InlineData(false, 1f, false, false, false, false)]  // left elsewhere
        [InlineData(true, 1f, true, false, false, false)]    // not joined since the load
        [InlineData(false, -1000f, true, false, false, false)] // hidden
        public void The_night_counts_only_with_the_uncle_along(bool atHome, float height, bool bed, bool car, bool near, bool with)
        {
            Assert.Equal(with, FixUncleStoryRules.WithPlayer(atHome, height, bed, car, near));
        }

        [Theory]
        [InlineData(false, true, true)]
        [InlineData(false, false, false)] // waits somewhere, also in the player's town
        [InlineData(true, true, false)]   // after the story
        public void Returning_home_takes_him_along_only_when_he_travels_with_the_player(bool gone, bool with, bool comes)
        {
            Assert.Equal(comes, FixUncleStoryRules.ComesHome(gone, with));
        }

        [Theory]
        [InlineData(false, true, 2, 2, -1000f, true)]
        [InlineData(false, true, 2, 3, -1000f, false)]
        [InlineData(false, true, 2, 2, 5f, false)]     // already there
        [InlineData(false, false, 0, 2, -1000f, false)]
        [InlineData(true, true, 2, 2, -1000f, false)]
        public void Arriving_at_his_motel_brings_him_back(bool gone, bool hasStored, int stored, int town, float height, bool picks)
        {
            Assert.Equal(picks, FixUncleStoryRules.PicksUp(gone, hasStored, stored, town, height, 9f));
            Assert.Equal(picks, FixUncleStoryRules.WaitsHere(gone, hasStored, stored, town, height));
        }

        [Theory]
        [InlineData(6.6f, true)]
        [InlineData(9.99f, true)]
        [InlineData(10f, false)]
        [InlineData(18.4f, false)]
        public void After_ten_an_arrival_does_not_bring_him_out(float hour, bool picks)
        {
            Assert.Equal(picks, FixUncleStoryRules.PicksUp(false, true, 1, 1, -1000f, hour));
        }
    }
}
