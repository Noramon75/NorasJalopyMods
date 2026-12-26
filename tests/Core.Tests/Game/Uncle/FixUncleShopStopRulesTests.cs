namespace NorasJalopyMods.Core.Tests
{
    public class FixUncleShopStopRulesTests
    {
        [Theory]
        [InlineData(-7f, -1.6f, true)]     // the middle of the parking trigger
        [InlineData(0f, 7f, true)]         // the middle of the plot
        [InlineData(10f, -13f, true)]      // the street in front of it
        [InlineData(0f, -18.5f, false)]    // the plot across the narrowest street
        [InlineData(0f, -33f, false)]
        [InlineData(30f, 7f, false)]       // the plot next door
        [InlineData(0f, 37f, false)]
        public void At_the_motel(float x, float y, bool at) => Assert.Equal(at, FixUncleShopStopRules.AtMotel(x, y));

        [Theory]
        [InlineData(5.9f, 30f, false)]
        [InlineData(6f, 30f, true)]
        [InlineData(60f, 3f, false)]       // waiting where he wanted to go
        public void Hangs(float seconds, float toGoal, bool hangs) => Assert.Equal(hangs, FixUncleShopStopRules.Hangs(seconds, toGoal));
    }
}
