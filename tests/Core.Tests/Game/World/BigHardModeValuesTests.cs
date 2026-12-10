using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // Hard mode's values per level (BigHardModeRules, "Values per level"): 0 off, 1 Hard, 2 Hard+.
    public class BigHardModeValuesTests
    {
        const int Off = BigHardModeRules.Off, Hard = BigHardModeRules.LevelHard, HardPlus = BigHardModeRules.LevelHardPlus;

        [Theory]
        [InlineData("game", Off)]
        [InlineData(null, Off)]
        [InlineData("extreme", Off)]
        [InlineData("hard", Hard)]
        [InlineData("HARD", Hard)]
        [InlineData("hardplus", HardPlus)]
        public void Level_of_a_mods_ini_value(string value, int level)
        {
            Assert.Equal(level, BigHardModeRules.LevelOf(value));
        }

        [Theory]
        [InlineData(Off, 0)]
        [InlineData(Hard, 5)]
        [InlineData(HardPlus, 3)]
        public void Rotation_days(int level, int days) => Assert.Equal(days, BigHardModeRules.RotationDays(level));

        [Theory]
        [InlineData(Off, 3)]
        [InlineData(Hard, 5)]
        [InlineData(HardPlus, 6)]
        public void Route_segments(int level, int min)
        {
            BigHardModeRules.RouteSegments(level, out int lo, out int hi);
            Assert.Equal(min, lo);
            Assert.Equal(6, hi);
        }

        [Theory]
        [InlineData(Off, 0.2f)]
        [InlineData(Hard, 0.2f)]
        [InlineData(HardPlus, 0.25f)]
        public void Trade_share(int level, float share) => Assert.Equal(share, BigHardModeRules.TradeShare(level));

        [Fact]
        public void Trade_share_off_is_the_mods_own() => Assert.Equal(EcoNarrowTradeRules.Share, BigHardModeRules.TradeShare(Off));

        [Theory]
        [InlineData(Off, 0)]
        [InlineData(Hard, 125)]
        [InlineData(HardPlus, 200)]
        public void Fuel_cents(int level, int cents) => Assert.Equal(cents, BigHardModeRules.FuelCents(level));

        [Theory]
        [InlineData(Off, 80, 80)]
        [InlineData(Off, 100, 100)]
        [InlineData(Hard, 80, 125)]
        [InlineData(Hard, 160, 125)]
        [InlineData(HardPlus, 80, 200)]
        public void Fuel_price_wins_over_the_economy_step(int level, int stepCents, int cents) => Assert.Equal(cents, BigHardModeRules.FuelPriceCents(level, stepCents));

        [Theory]
        [InlineData(Off, 1f)]
        [InlineData(Hard, 1.15f)]
        [InlineData(HardPlus, 1.5f)]
        public void Wear_factor(int level, float factor) => Assert.Equal(factor, BigHardModeRules.WearFactor(level));

        [Theory]
        // amount, factor, add -> scaled
        [InlineData(2f, 1.5f, false, 3f)]
        [InlineData(-2f, 1.5f, false, -2f)]
        [InlineData(-2f, 1.5f, true, -3f)]
        [InlineData(2f, 1.5f, true, 2f)]
        [InlineData(0f, 1.5f, false, 0f)]
        [InlineData(2f, 1f, false, 2f)]
        public void Float_wear_is_scaled_only_where_it_lowers(float amount, float factor, bool add, float scaled)
        {
            Assert.Equal(scaled, BigHardModeRules.ScaleWear(amount, factor, add));
        }

        [Fact]
        public void Int_wear_keeps_its_fraction()
        {
            float carry = 0f;
            int sum = 0;
            for (int i = 0; i < 20; i++) { sum += BigHardModeRules.ScaleWear(1, 1.15f, ref carry); }
            Assert.Equal(23, sum);
            carry = 0f;
            Assert.Equal(1, BigHardModeRules.ScaleWear(1, 1.5f, ref carry));
            Assert.Equal(2, BigHardModeRules.ScaleWear(1, 1.5f, ref carry));
            Assert.Equal(0, BigHardModeRules.ScaleWear(0, 1.5f, ref carry));
            Assert.Equal(-1, BigHardModeRules.ScaleWear(-1, 1.5f, ref carry));
            float none = 0f;
            Assert.Equal(3, BigHardModeRules.ScaleWear(3, 1f, ref none));
        }

        [Theory]
        [InlineData(Off, 10, 2, 0)]
        [InlineData(Hard, 8, 2, 1)]
        [InlineData(HardPlus, 5, 1, 1)]
        public void Wrecks(int level, int chance, int limit, int engineParts)
        {
            Assert.Equal(chance, BigHardModeRules.WreckChance(level));
            Assert.Equal(limit, BigHardModeRules.WreckLimit(level));
            Assert.Equal(engineParts, BigHardModeRules.WreckMinEngineParts(level));
        }

        [Theory]
        [InlineData(Off, 1f)]
        [InlineData(Hard, 0.5f)]
        [InlineData(HardPlus, 0f)]
        public void Guest_money(int level, float factor) => Assert.Equal(factor, BigHardModeRules.GuestMoneyFactor(level));

        [Theory]
        [InlineData(Off, 10)]
        [InlineData(Hard, 15)]
        [InlineData(HardPlus, 20)]
        public void Fines(int level, int rate)
        {
            Assert.Equal(rate, BigHardModeRules.FinePerGood(level));
            Assert.Equal(rate, BigHardModeRules.FinePerOffence(level));
        }

        [Theory]
        [InlineData(Off, false, false, 0, 0)]
        [InlineData(Off, true, false, 0, 0)]
        [InlineData(Hard, false, true, 1, 2)]
        [InlineData(Hard, true, true, 1, 3)]
        [InlineData(HardPlus, false, true, 0, 1)]
        [InlineData(HardPlus, true, true, 0, 2)]
        public void Stock_range(int level, bool tyres, bool changes, int min, int max)
        {
            Assert.Equal(changes, BigHardModeRules.StockRange(level, tyres ? BigHardModeRules.StockKind.Tyres : BigHardModeRules.StockKind.Item, out int lo, out int hi));
            if (changes) { Assert.Equal(min, lo); Assert.Equal(max, hi); }
        }

        [Theory]
        // level, the game's count -> count
        [InlineData(Off, 7, 7)]
        [InlineData(Hard, 0, 0)]
        [InlineData(Hard, 1, 0)]
        [InlineData(Hard, 4, 3)]
        [InlineData(Hard, 7, 5)]
        [InlineData(HardPlus, 1, 0)]
        [InlineData(HardPlus, 5, 2)]
        [InlineData(HardPlus, 8, 4)]
        public void Trade_goods_count(int level, int gameCount, int count)
        {
            Assert.Equal(count, BigHardModeRules.TradeGoods(level, gameCount));
        }

        [Theory]
        // level, the car's tool rack level -> offered
        [InlineData(Off, 2, true)]
        [InlineData(Off, 3, true)]
        [InlineData(Hard, 2, true)]
        [InlineData(HardPlus, 0, true)]
        [InlineData(HardPlus, 1, true)]
        [InlineData(HardPlus, 2, false)]
        [InlineData(HardPlus, 3, false)]
        public void Tool_rack_offered(int level, int rackLevel, bool offered)
        {
            Assert.Equal(offered, BigHardModeRules.ToolRackOffered(level, rackLevel));
        }

        [Theory]
        [InlineData(Off, 1f, 1f)]
        [InlineData(Hard, 0.75f, 1f)]
        [InlineData(HardPlus, 0.5f, 1.5f)]
        public void Trade_goods_and_motel(int level, float goods, float motel)
        {
            Assert.Equal(goods, BigHardModeRules.TradeGoodsShare(level));
            Assert.Equal(motel, BigHardModeRules.MotelPriceFactor(level));
        }

        [Theory]
        // level, game slot, route level -> first slot, second slot
        [InlineData(Off, 5, 5, 5, -1)]
        [InlineData(Off, 4, 5, 4, -1)]
        [InlineData(Hard, 5, 5, 4, -1)]
        [InlineData(Hard, 4, 5, 4, -1)]
        [InlineData(HardPlus, 5, 5, 4, 5)]
        [InlineData(HardPlus, 5, 6, 5, 6)]
        public void Illegal_goods(int level, int gameSlot, int routeLevel, int first, int second)
        {
            Assert.Equal(first, BigHardModeRules.FirstBannedSlot(level, gameSlot, routeLevel));
            Assert.Equal(second, BigHardModeRules.SecondBannedSlot(level, routeLevel));
            Assert.Equal(second < 0 ? 1 : 2, BigHardModeRules.IllegalGoods(level));
        }

        [Fact]
        public void Hard_plus_second_good_differs_from_the_first_on_every_post_and_state()
        {
            for (int routeLevel = 1; routeLevel <= 6; routeLevel++)
            {
                for (int state = 1; state <= 6; state++)
                {
                    int first = FixBannedGoodsRules.Banned(BigHardModeRules.FirstBannedSlot(HardPlus, routeLevel, routeLevel), state);
                    int second = FixBannedGoodsRules.Banned(BigHardModeRules.SecondBannedSlot(HardPlus, routeLevel), state);
                    Assert.True(first >= 0 && second >= 0 && first != second, routeLevel + "/" + state);
                }
            }
        }

        [Theory]
        [InlineData(Off, 0f, 1f, 1f, 1f)]
        [InlineData(Hard, 0f, 1f, 1f, 1f)]
        [InlineData(HardPlus, 1f, 0.5f, 0.5f, 1.5f)]
        public void Parts_crates_wine_road(int level, float partPrice, float crates, float wine, float worse)
        {
            Assert.Equal(partPrice, BigHardModeRules.PartSellPrice(level));
            Assert.Equal(crates, BigHardModeRules.CrateChance(level));
            Assert.Equal(wine, BigHardModeRules.WineShare(level));
            Assert.Equal(worse, BigHardModeRules.RoadWorse(level));
        }

        [Theory]
        // level, game value, engineString, tyre -> value
        [InlineData(HardPlus, 37.5f, "Carburettor", false, 1f)]
        [InlineData(HardPlus, 12f, "WaterContainer", false, 1f)]
        [InlineData(HardPlus, 20f, "", true, 1f)]
        [InlineData(HardPlus, 0f, "EngineBlock", false, 0f)]
        [InlineData(HardPlus, 0f, "", true, 0f)]
        [InlineData(HardPlus, 8f, "", false, 8f)]
        [InlineData(HardPlus, 8f, null, false, 8f)]
        [InlineData(Hard, 37.5f, "Carburettor", false, 37.5f)]
        [InlineData(Off, 20f, "", true, 20f)]
        public void Part_sell_value(int level, float gameValue, string engineString, bool tyre, float value)
        {
            Assert.Equal(value, BigHardModeRules.PartSellValue(level, gameValue, engineString, tyre));
        }

        [Fact]
        public void Seven_engine_parts() => Assert.Equal(7, BigHardModeRules.EngineParts.Distinct().Count());

        [Theory]
        [InlineData(Off, false, 0)]
        [InlineData(Hard, false, 0)]
        [InlineData(HardPlus, true, 3)]
        public void Crate_items(int level, bool changes, int max)
        {
            Assert.Equal(changes, BigHardModeRules.CrateItems(level, out int lo, out int hi));
            if (changes) { Assert.Equal(0, lo); Assert.Equal(max, hi); }
        }

        [Theory]
        [InlineData(Off, true, true, true)]
        [InlineData(Hard, false, true, true)]
        [InlineData(HardPlus, false, false, true)]
        public void Road_allowed(int level, bool good, bool poor, bool bad)
        {
            Assert.Equal(new[] { good, poor, bad }, BigHardModeRules.RoadAllowed(level));
        }

        [Theory]
        // level, game kind, draw -> kind
        [InlineData(Off, BigHardModeRules.ScrapyardStop, 0.1, BigHardModeRules.ScrapyardStop)]
        [InlineData(Off, BigHardModeRules.PetrolStationStop, 0.9, BigHardModeRules.PetrolStationStop)]
        [InlineData(Hard, BigHardModeRules.ScrapyardStop, 0.49, BigHardModeRules.PetrolStationStop)]
        [InlineData(Hard, BigHardModeRules.ScrapyardStop, 0.5, BigHardModeRules.NoStopOff)]
        [InlineData(Hard, BigHardModeRules.PetrolStationStop, 0.9, BigHardModeRules.PetrolStationStop)]
        [InlineData(Hard, BigHardModeRules.NoStopOff, 0.1, BigHardModeRules.NoStopOff)]
        [InlineData(HardPlus, BigHardModeRules.PetrolStationStop, 0.1, BigHardModeRules.NoStopOff)]
        [InlineData(HardPlus, BigHardModeRules.ScrapyardStop, 0.1, BigHardModeRules.NoStopOff)]
        public void Stop_off(int level, int gameKind, double draw, int kind)
        {
            Assert.Equal(kind, BigHardModeRules.StopOff(level, gameKind, draw));
        }

        [Fact]
        public void Info_lines_filtered_by_level()
        {
            string[] lines = { "Region", "Economy", "Route", "Fuel stations", "Scrapyards", "Crates", "Wrecks" };
            Assert.Same(lines, BigHardModeRules.InfoLines(Off, lines));
            Assert.Equal(new[] { "Region", "Economy", "Route", "Crates", "Wrecks" }, BigHardModeRules.InfoLines(Hard, lines));
            Assert.Equal(new[] { "Region", "Route" }, BigHardModeRules.InfoLines(HardPlus, lines));
            Assert.Equal(System.Enum.GetValues(typeof(InfoStrings.Line)).Length, 2 + InfoStrings.RouteLines(false, 0, 0, 0, null, null, null).Length);
        }

        [Fact]
        public void Info_lines()
        {
            var all = System.Enum.GetValues(typeof(InfoStrings.Line)).Cast<InfoStrings.Line>().ToArray();
            Assert.DoesNotContain(all, l => BigHardModeRules.InfoLineHidden(Off, l));
            Assert.Equal(new[] { InfoStrings.Line.FuelStations, InfoStrings.Line.Scrapyards }, all.Where(l => BigHardModeRules.InfoLineHidden(Hard, l)));
            Assert.Equal(new[] { InfoStrings.Line.Region, InfoStrings.Line.Route }, all.Where(l => !BigHardModeRules.InfoLineHidden(HardPlus, l)));
        }
    }
}
