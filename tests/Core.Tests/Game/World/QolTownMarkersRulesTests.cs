using Xunit;

namespace NorasJalopyMods.Core.Tests
{
    public class QolTownMarkersRulesTests
    {
        // A building of 40 x 20 game units around (100, -50); 15 m are 37.5 units.
        [Theory]
        [InlineData(100f, -50f, false)]   // inside
        [InlineData(157f, -50f, false)]   // 37 from the wall
        [InlineData(158f, -50f, true)]    // 38
        [InlineData(43f, -50f, false)]
        [InlineData(42f, -50f, true)]
        [InlineData(100f, -3f, false)]
        [InlineData(100f, -2f, true)]
        [InlineData(146f, -14f, false)]   // over the corner: 26 and 26
        [InlineData(147f, -13f, true)]    // 27 and 27
        public void Shown_from_15_metres_off_the_wall(float x, float z, bool shown) =>
            Assert.Equal(shown, QolTownMarkersRules.Shown(x, z, 100f, -50f, 20f, 10f));
    }
}
