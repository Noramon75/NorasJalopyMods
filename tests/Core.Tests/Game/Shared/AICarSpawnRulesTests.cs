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

        [Theory]
        [InlineData(1, false, 1)]
        [InlineData(1, true, 4)]
        [InlineData(-1, true, 4)]
        [InlineData(-1, false, -1)]
        public void Held_traffic_is_the_maximum_density(int saved, bool hard, int density)
        {
            Assert.Equal(density, AICarSpawnRules.Density(saved, hard));
        }

        // SpawnContinue.SpawnAICars: Random.Range(a, b) leaves out b, so the ranges here end one lower.
        [Theory]
        // Germany, Czechoslovakia, Hungary, both directions
        [InlineData(0, false, 0, 0, 0)]
        [InlineData(0, false, 1, 0, 0)]
        [InlineData(1, false, 2, 0, 2)]
        [InlineData(2, false, 3, 2, 3)]
        [InlineData(0, false, 4, 4, 4)]
        [InlineData(2, false, -1, 2, 3)]
        [InlineData(1, true, 1, 0, 0)]
        [InlineData(2, true, 2, 0, 2)]
        [InlineData(3, true, 3, 2, 3)]
        [InlineData(3, true, 4, 4, 4)]
        [InlineData(1, true, -1, 2, 3)]
        [InlineData(0, false, 7, 0, 0)]
        // Turkey
        [InlineData(5, false, 0, 0, 0)]
        [InlineData(5, false, 1, 1, 1)]
        [InlineData(5, false, 2, 2, 3)]
        [InlineData(5, false, 3, 3, 3)]
        [InlineData(5, false, 4, 4, 4)]
        [InlineData(6, true, 1, 1, 1)]
        [InlineData(6, true, 2, 2, 3)]
        [InlineData(6, true, 3, 3, 3)]
        [InlineData(6, true, 4, 4, 4)]
        [InlineData(6, true, -1, 2, 3)]
        // Legs without a branch in SpawnAICars: Yugoslavia, Bulgaria, and the levels with no leg
        [InlineData(3, false, 4, 0, 0)]
        [InlineData(4, false, 4, 0, 0)]
        [InlineData(6, false, 4, 0, 0)]
        [InlineData(0, true, 4, 0, 0)]
        [InlineData(4, true, 4, 0, 0)]
        [InlineData(5, true, 4, 0, 0)]
        public void Game_count_reproduces_SpawnAICars(int level, bool home, int density, int min, int max)
        {
            int a, b;
            AICarSpawnRules.GameCount(density, level, home, out a, out b);
            Assert.Equal(min, a);
            Assert.Equal(max, b);
        }
    }
}
