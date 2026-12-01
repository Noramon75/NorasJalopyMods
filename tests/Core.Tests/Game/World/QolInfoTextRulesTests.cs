namespace NorasJalopyMods.Core.Tests
{
    public class QolInfoTextRulesTests
    {
        [Fact]
        public void A_town_area_covers_its_points_and_the_margin()
        {
            var area = QolInfoTextRules.Around(new[] { new[] { 0f, 0f }, new[] { 100f, -50f }, new[] { 40f, 20f } }, 30f);
            Assert.True(area.Contains(50f, 0f));
            Assert.True(area.Contains(-30f, 50f));
            Assert.True(area.Contains(130f, -80f));
            Assert.False(area.Contains(131f, 0f));
            Assert.False(area.Contains(0f, 51f));
            Assert.False(area.Contains(0f, -81f));
        }

        [Fact]
        public void No_points_give_no_area()
        {
            Assert.Null(QolInfoTextRules.Around(new float[0][], 30f));
            Assert.Null(QolInfoTextRules.Around(null, 30f));
        }
    }
}
