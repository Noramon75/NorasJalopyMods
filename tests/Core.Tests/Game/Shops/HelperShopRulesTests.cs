namespace NorasJalopyMods.Core.Tests
{
    public class HelperShopRulesTests
    {
        [Theory]
        [InlineData("Road_Tyre_1", 1)]
        [InlineData("Wet_Tyre_2", 2)]
        [InlineData("off_Tyre_3", 3)]
        [InlineData("Road_Tyre_2(Clone)", 2)]
        [InlineData("Road_Tyre_4", 0)]
        [InlineData("Road_Tyre", 0)]
        [InlineData("1", 0)]
        [InlineData("", 0)]
        [InlineData(null, 0)]
        public void Hardness_comes_from_the_name_suffix(string name, int expected)
        {
            Assert.Equal(expected, HelperShopRules.Hardness(name));
        }

        [Theory]
        [InlineData(1, 0)]    // Random.Range(min, places + 1) with no places
        [InlineData(2, 1)]
        [InlineData(4, 3)]
        [InlineData(5, 4)]
        [InlineData(9, 4)]
        [InlineData(0, 0)]
        public void Tyre_count_is_four_but_never_above_the_places(int max, int expected)
        {
            Assert.Equal(expected, HelperShopRules.TyreCount(max));
        }

        [Theory]
        [InlineData(12f, 20f, 40f, 12f)]     // the game's value stays
        [InlineData(0f, 100f, 300f, 34f)]    // 34 % of the original sell value
        [InlineData(0f, 1f, 3f, 1f)]         // at least 1
        [InlineData(0f, 0f, 7.3f, 3.65f)]    // half the buy value
        [InlineData(0f, 0f, 0f, 0f)]       // no price at all (key, passport): still refused
        public void Sell_value_falls_back_when_the_game_gives_zero(float sell, float original, float buy, float expected)
        {
            Assert.Equal(expected, HelperShopRules.SellValue(sell, original, buy), 3);
        }
    }
}
