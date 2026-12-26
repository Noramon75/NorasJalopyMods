namespace NorasJalopyMods.Core.Tests
{
    public class QolNewspaperLanguagesRulesTests
    {
        [Fact]
        public void A_headline_inside_the_box_keeps_its_size()
        {
            Assert.Equal(20f, QolNewspaperLanguagesRules.NextSize(20f, 20f, 9f, 3f, 10f, 4f, 1f));
        }

        [Fact]
        public void A_too_wide_headline_shrinks_by_the_width_ratio()
        {
            float next = QolNewspaperLanguagesRules.NextSize(20f, 20f, 12f, 3f, 10f, 4f, 1f);
            Assert.InRange(next, 20f * 10f / 12f * 0.96f, 20f * 10f / 12f);
        }

        [Fact]
        public void A_too_tall_headline_shrinks_by_the_height_ratio()
        {
            float next = QolNewspaperLanguagesRules.NextSize(20f, 20f, 9f, 8f, 10f, 4f, 1f);
            Assert.InRange(next, 20f * 0.5f * 0.96f, 20f * 0.5f);
        }

        [Fact]
        public void The_worse_ratio_decides()
        {
            float next = QolNewspaperLanguagesRules.NextSize(20f, 20f, 12f, 6f, 10f, 4f, 1f);
            Assert.InRange(next, 20f * 4f / 6f * 0.96f, 20f * 4f / 6f);
        }

        [Fact]
        public void The_size_never_goes_below_the_minimum_share()
        {
            Assert.Equal(10f, QolNewspaperLanguagesRules.NextSize(20f, 20f, 100f, 100f, 10f, 4f, 1f));
        }

        [Fact]
        public void The_minimum_follows_the_game_s_size_not_the_current_one()
        {
            Assert.Equal(10f, QolNewspaperLanguagesRules.NextSize(11f, 20f, 100f, 100f, 10f, 4f, 1f));
        }

        [Fact]
        public void Slack_widens_the_box()
        {
            Assert.Equal(20f, QolNewspaperLanguagesRules.NextSize(20f, 20f, 12f, 3f, 10f, 4f, 1.25f));
        }

        [Theory]
        [InlineData(0f, 4f)]
        [InlineData(10f, 0f)]
        public void Without_a_reference_box_nothing_changes(float boxWidth, float boxHeight)
        {
            Assert.Equal(20f, QolNewspaperLanguagesRules.NextSize(20f, 20f, 50f, 50f, boxWidth, boxHeight, 1f));
        }
    }
}
