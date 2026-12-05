namespace NorasJalopyMods.Core.Tests
{
    public class AICarSpawnRulesTests
    {
        [Theory]
        [InlineData(0, false, true)]    // Berlin to Dresden
        [InlineData(1, true, true)]     // Dresden to Berlin
        [InlineData(1, false, false)]   // Czechoslovakia
        [InlineData(0, true, false)]    // home: no leg
        [InlineData(2, true, false)]    // Czechoslovakia homebound
        public void Germany_is_outbound_level_0_and_homebound_level_1(int level, bool home, bool germany)
        {
            Assert.Equal(germany, AICarSpawnRules.Germany(level, home));
        }

        [Theory]
        [InlineData(0, false, true)]
        [InlineData(2, false, true)]
        [InlineData(3, false, false)]   // Yugoslavia: no cars at any density
        [InlineData(5, false, false)]   // Turkey rolls one car at low
        [InlineData(1, true, true)]
        [InlineData(3, true, true)]
        [InlineData(4, true, false)]
        [InlineData(6, true, false)]
        public void Low_is_empty_in_germany_czechoslovakia_and_hungary(int level, bool home, bool empty)
        {
            Assert.Equal(empty, AICarSpawnRules.LowIsEmpty(level, home));
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(1, 1, 3)]
        [InlineData(2, 2, 6)]
        [InlineData(3, 3, 9)]
        [InlineData(4, 4, 12)]
        [InlineData(-1, 2, 6)]   // no density saved: the menu's default, medium
        [InlineData(7, 2, 6)]
        public void Autobahn_density_d_gives_d_to_three_d_cars(int setting, int min, int max)
        {
            int a, b;
            AICarSpawnRules.AutobahnRange(setting, out a, out b);
            Assert.Equal(min, a);
            Assert.Equal(max, b);
        }
    }
}
