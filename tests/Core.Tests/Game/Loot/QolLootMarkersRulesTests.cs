using Xunit;

namespace NorasJalopyMods.Core.Tests
{
    public class QolLootMarkersRulesTests
    {
        [Theory]
        [InlineData(2.9f, false, 0f)]
        [InlineData(3f, false, 1f)]
        [InlineData(50f, false, 1f)]
        [InlineData(51f, false, 0.95f)]
        [InlineData(72.5f, false, 0.95f)]
        [InlineData(73f, false, 0.9f)]
        [InlineData(275f, false, 0.5f)]
        [InlineData(477f, false, 0.05f)]
        [InlineData(499f, false, 0f)]
        [InlineData(500f, false, 0f)]
        [InlineData(2.9f, true, 0f)]
        [InlineData(20f, true, 1f)]
        [InlineData(26.5f, true, 0.95f)]
        [InlineData(85f, true, 0.5f)]
        [InlineData(143f, true, 0.05f)]
        [InlineData(150f, true, 0f)]
        public void The_marker_fades_in_steps_of_five_percent(float metres, bool hard, float alpha)
        {
            Assert.Equal(alpha, QolLootMarkersRules.Alpha(metres, hard), 3);
        }
    }
}
