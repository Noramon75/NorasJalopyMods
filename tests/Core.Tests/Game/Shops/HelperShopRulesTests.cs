using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class HelperShopRulesTests
    {
        [Theory]
        [InlineData("PetrolStation", true)]
        [InlineData("PetrolStation_CSFR(Clone)", true)]
        [InlineData("Market", false)]
        [InlineData("Market_TURK(Clone)", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void Petrol_station_is_told_by_the_prefab_name(string name, bool petrol)
        {
            Assert.Equal(petrol, HelperShopRules.IsPetrolStation(name));
        }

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
        [InlineData("game", 0, 6, 0)]      // the game's roll stays, even none
        [InlineData("game", 3, 6, 3)]
        [InlineData("", 2, 6, 2)]          // key missing: the game's roll
        [InlineData("min", 0, 6, 1)]       // at least one
        [InlineData("min", 4, 6, 4)]       // a higher roll stays
        [InlineData("min", 0, 0, 0)]       // no place for it: none
        [InlineData("min", 9, 4, 4)]       // never more than the places
        [InlineData("max", 0, 6, 6)]       // every place
        [InlineData("max", 2, 18, 18)]     // every place, above the game's own limits
        [InlineData("max", 3, 0, 0)]
        [InlineData("max", 0, -1, 0)]      // no places (Random.Range(0, places + 1) with max 0)
        public void Stock_keeps_the_roll_makes_it_at_least_one_or_fills_every_place(string value, int roll, int places, int expected)
        {
            Assert.Equal(expected, HelperShopRules.Stock(value, roll, places));
        }

        [Theory]
        [InlineData(1, 2, 1, 6, 1)]
        [InlineData(1, 2, 2, 6, 2)]
        [InlineData(1, 2, 2, 1, 1)]        // never more than the places
        [InlineData(1, 3, 3, 0, 0)]        // a kind without places stays empty
        [InlineData(0, 1, 0, 4, 0)]        // Hard+: none possible
        [InlineData(0, 2, 5, 4, 2)]        // a draw outside the range is kept inside it
        [InlineData(1, 2, -1, 4, 1)]
        [InlineData(1, 2, 2, -1, 0)]
        public void Hard_stock_stays_in_the_range_and_the_places(int min, int max, int draw, int places, int expected)
        {
            Assert.Equal(expected, HelperShopRules.HardStock(min, max, draw, places));
        }

        [Fact]
        public void Every_shop_stock_switch_has_the_three_positions()
        {
            string[] keys = { ModKeys.ShopTyres, ModKeys.ShopPetrolCans, ModKeys.ShopRepairKits, ModKeys.ShopTyreRepairKits, ModKeys.ShopWater, ModKeys.ShopOil, ModKeys.ShopTradeGoods };
            foreach (string key in keys)
            {
                ModInfo mod = ModCatalog.Current.Find(key);
                Assert.NotNull(mod);
                Assert.True(mod.ThreeWay, key);
                Assert.Equal(new[] { "game", "min", "max" }, mod.Options.Select(o => o.Value));
                Assert.Equal(new[] { "game", "at least 1", "full" }, mod.Options.Select(o => o.Label));
                Assert.Equal(ModApplies.NextGeneration, mod.Applies);
                Assert.Equal("Shops", mod.Category);
            }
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
