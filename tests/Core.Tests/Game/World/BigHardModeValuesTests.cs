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
        [InlineData(HardPlus, 4)]
        public void Rotation_days(int level, int days) => Assert.Equal(days, BigHardModeRules.RotationDays(level));

        [Theory]
        [InlineData(Off, 3)]
        [InlineData(Hard, 4)]
        [InlineData(HardPlus, 5)]
        public void Route_segments(int level, int min)
        {
            BigHardModeRules.RouteSegments(level, out int lo, out int hi);
            Assert.Equal(min, lo);
            Assert.Equal(6, hi);
        }

        [Theory]
        // level, game roll, draw -> length
        [InlineData(Off, 3, 0.9, 3)]
        [InlineData(Off, 6, 0.1, 6)]
        [InlineData(Hard, 3, 0.0, 4)]
        [InlineData(Hard, 6, 0.33, 4)]
        [InlineData(Hard, 3, 0.34, 5)]
        [InlineData(Hard, 4, 0.66, 5)]
        [InlineData(Hard, 4, 0.67, 6)]
        [InlineData(Hard, 4, 0.999, 6)]
        [InlineData(HardPlus, 3, 0.0, 5)]
        [InlineData(HardPlus, 6, 0.49, 5)]
        [InlineData(HardPlus, 3, 0.5, 6)]
        [InlineData(HardPlus, 5, 0.999, 6)]
        public void Route_length(int level, int gameRoll, double draw, int length) => Assert.Equal(length, BigHardModeRules.RouteLength(level, gameRoll, draw));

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
        [InlineData(Hard, 1.10f)]
        [InlineData(HardPlus, 1.25f)]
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

        // The fine test "fine > wallet" never refuses in Hard mode, so a fine takes the wallet below 0.
        [Theory]
        [InlineData(Off, 5, 5)]
        [InlineData(Off, -3, -3)]
        [InlineData(Hard, 5, int.MaxValue)]
        [InlineData(HardPlus, -15, int.MaxValue)]
        public void Fine_funds(int level, int wealth, int funds)
        {
            Assert.Equal(funds, BigHardModeRules.FineFunds(level, wealth));
            Assert.Equal(level != Off, 20 <= BigHardModeRules.FineFunds(level, 5));
        }

        // The checkout's test "wallet < total" refuses: in Hard mode never a net sale (total <= 0),
        // so a sale pays a debt off, also partly; a purchase keeps the game's test.
        [Theory]
        [InlineData(Off, -20f, -15f, -20f)]
        [InlineData(Hard, -20f, -15f, -15f)]
        [InlineData(HardPlus, -20f, -25f, -20f)]
        [InlineData(Hard, -20f, 0f, 0f)]
        [InlineData(Hard, -20f, 5f, -20f)]
        [InlineData(Hard, 10f, -15f, 10f)]
        [InlineData(Hard, 10f, 5f, 10f)]
        public void Checkout_funds(int level, float funds, float total, float compared)
        {
            Assert.Equal(compared, BigHardModeRules.CheckoutFunds(level, funds, total));
            bool accepted = !(BigHardModeRules.CheckoutFunds(level, funds, total) < total);
            Assert.Equal(level != Off && total <= 0f || funds >= total, accepted);
        }

        [Theory]
        // level, tyres, petrol station, changes, min, max
        [InlineData(Off, false, false, false, 0, 0)]
        [InlineData(Off, true, false, false, 0, 0)]
        [InlineData(Off, true, true, false, 0, 0)]
        [InlineData(Hard, false, false, true, 1, 2)]
        [InlineData(Hard, false, true, true, 1, 2)]
        [InlineData(Hard, true, true, true, 1, 3)]     // petrol station: 1 to 3 per kind
        [InlineData(Hard, true, false, true, 4, 4)]    // town shop: always 4
        [InlineData(HardPlus, false, false, true, 0, 1)]
        [InlineData(HardPlus, true, true, true, 0, 0)] // petrol station: none
        [InlineData(HardPlus, true, false, true, 4, 4)]
        public void Stock_range(int level, bool tyres, bool petrol, bool changes, int min, int max)
        {
            Assert.Equal(changes, BigHardModeRules.StockRange(level, tyres ? BigHardModeRules.StockKind.Tyres : BigHardModeRules.StockKind.Item, petrol, out int lo, out int hi));
            if (changes) { Assert.Equal(min, lo); Assert.Equal(max, hi); }
        }

        [Theory]
        [InlineData(Off, false)]
        [InlineData(Hard, true)]
        [InlineData(HardPlus, false)]
        public void Tyres_one_hardness(int level, bool one) => Assert.Equal(one, BigHardModeRules.TyresOneHardness(level));

        [Theory]
        [InlineData(Off, 25, 25)]
        [InlineData(Hard, 20, 10)]
        [InlineData(Hard, 25, 12)]
        [InlineData(Hard, 45, 22)]
        [InlineData(HardPlus, 45, 0)]
        public void Guest_cash_under_the_door(int level, int gameCash, int cash)
        {
            Assert.Equal(cash, BigHardModeRules.GuestMoney(level, gameCash));
        }

        [Theory]
        [InlineData(Off, 35, 35)]
        [InlineData(Hard, 35, 35)]
        [InlineData(HardPlus, 30, 45)]
        [InlineData(HardPlus, 35, 53)]   // 52.5 rounded up
        [InlineData(HardPlus, 45, 68)]
        public void Motel_price(int level, int gamePrice, int price)
        {
            Assert.Equal(price, BigHardModeRules.MotelPrice(level, gamePrice));
        }

        [Fact]
        public void Banned_goods_by_border()
        {
            for (int routeLevel = 1; routeLevel <= 6; routeLevel++)
            {
                for (int state = 1; state <= 6; state++)
                {
                    int byBorder = FixBannedGoodsRules.Banned(routeLevel - 1, state);
                    // The same with and without a load (the game's slot n or n - 1).
                    Assert.Equal(byBorder, BigHardModeRules.FirstBanned(Hard, routeLevel, routeLevel, state));
                    Assert.Equal(byBorder, BigHardModeRules.FirstBanned(HardPlus, routeLevel - 1, routeLevel, state));
                    Assert.Equal(-1, BigHardModeRules.SecondBanned(Hard, routeLevel, state));
                    int second = BigHardModeRules.SecondBanned(HardPlus, routeLevel, state);
                    Assert.Equal(FixBannedGoodsRules.Banned(routeLevel, state), second);
                    Assert.NotEqual(byBorder, second);
                }
            }
            // Off: the game's slot.
            Assert.Equal(FixBannedGoodsRules.Banned(4, 2), BigHardModeRules.FirstBanned(Off, 4, 5, 2));
            Assert.Equal(-1, BigHardModeRules.SecondBanned(Off, 5, 2));
        }

        [Fact]
        public void Wreck_extra_part_only_when_no_engine_part_is_present()
        {
            var none = new bool[7];
            var all = Enumerable.Repeat(true, 7).ToArray();
            var one = new[] { false, false, true, false, false, false, false };
            Assert.Equal(-1, BigHardModeRules.WreckExtraPart(Off, none, all, 3));
            Assert.Equal(3, BigHardModeRules.WreckExtraPart(Hard, none, all, 3));
            Assert.Equal(6, BigHardModeRules.WreckExtraPart(HardPlus, none, all, 6));
            Assert.Equal(-1, BigHardModeRules.WreckExtraPart(Hard, one, all, 3));
            // Only a part the wreck has a place for.
            var onlyBattery = new[] { false, false, false, false, false, true, false };
            Assert.Equal(5, BigHardModeRules.WreckExtraPart(Hard, none, onlyBattery, 2));
            Assert.Equal(-1, BigHardModeRules.WreckExtraPart(Hard, none, new bool[7], 2));
        }

        [Fact]
        public void Crate_count_keeps_each_crate_with_the_chance()
        {
            var draws = new System.Collections.Generic.Queue<double>(new[] { 0.1, 0.7, 0.49, 0.5 });
            Assert.Equal(2, BigHardModeRules.CrateCount(HardPlus, 4, () => draws.Dequeue()));
            Assert.Empty(draws);
            Assert.Equal(4, BigHardModeRules.CrateCount(Hard, 4, () => throw new System.InvalidOperationException()));
            Assert.Equal(4, BigHardModeRules.CrateCount(Off, 4, () => throw new System.InvalidOperationException()));
            Assert.Equal(0, BigHardModeRules.CrateCount(HardPlus, 0, () => throw new System.InvalidOperationException()));
        }

        [Theory]
        // level, the game's count, slots, count
        [InlineData(Off, 12, 12, 12)]
        [InlineData(Hard, 12, 12, 9)]       // 80 % of 12, rounded down
        [InlineData(Hard, 7, 12, 7)]        // below the cap: the game's count
        [InlineData(Hard, 6, 6, 4)]         // 4.8 down
        [InlineData(Hard, 3, 3, 2)]
        [InlineData(Hard, 1, 1, 1)]         // never below one good
        [InlineData(Hard, 5, 10, 5)]
        [InlineData(HardPlus, 12, 12, 8)]   // 8.4 down
        [InlineData(HardPlus, 10, 10, 7)]   // exactly 7, not 6 by float error
        [InlineData(HardPlus, 6, 6, 4)]
        [InlineData(HardPlus, 3, 3, 2)]
        [InlineData(HardPlus, 1, 1, 1)]
        [InlineData(HardPlus, 3, 12, 3)]
        [InlineData(HardPlus, 0, 12, 0)]
        public void Crate_goods_count(int level, int gameCount, int slots, int count)
        {
            Assert.Equal(count, BigHardModeRules.CrateGoodsCount(level, gameCount, slots));
        }

        [Theory]
        // good, box size, slots -> the slots the good fills
        [InlineData(0, 2, 12, 6)]
        [InlineData(0, 1, 12, 3)]
        [InlineData(0, 0, 12, 1)]
        [InlineData(0, 2, 4, 4)]    // never more than the slots
        [InlineData(1, 2, 12, 12)]
        [InlineData(5, 0, 1, 1)]
        public void Crate_slots(int good, int boxSize, int slots, int used)
        {
            Assert.Equal(used, BigHardModeRules.CrateSlots(good, boxSize, slots));
        }

        [Theory]
        // level, the game's good, keep draw, other good -> good
        [InlineData(Off, 0, 0.9, 3, 0)]
        [InlineData(Hard, 0, 0.9, 3, 0)]
        [InlineData(HardPlus, 0, 0.49, 3, 0)]   // alcohol kept with 50 %
        [InlineData(HardPlus, 0, 0.5, 3, 3)]    // else another good
        [InlineData(HardPlus, 4, 0.9, 3, 4)]    // the other goods stay
        public void Crate_good(int level, int gameGood, double keep, int other, int good)
        {
            Assert.Equal(good, BigHardModeRules.CrateGood(level, gameGood, keep, other));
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
        [InlineData(Off, "Condition : 3/10")]
        [InlineData(Hard, "Condition : 3/10")]
        [InlineData(HardPlus, "")]
        public void The_notepad_shows_no_durability_in_Hard_plus(int level, string shown)
        {
            Assert.Equal(shown, BigHardModeRules.NotepadDurability(level, "Condition : 3/10"));
        }

        [Theory]
        [InlineData(Off, true)]
        [InlineData(Hard, true)]
        [InlineData(HardPlus, false)]
        public void Returning_home_is_forbidden_in_Hard_plus(int level, bool allowed)
        {
            Assert.Equal(allowed, BigHardModeRules.ReturnHomeAllowed(level));
            Assert.Equal(allowed, BigHardModeRules.OneTimeActionsAllowed(level));
            var settings = new ModSettings(new string[0], false, level == Off ? null : new System.Collections.Generic.Dictionary<string, string> { [ModKeys.HardMode] = level == Hard ? BigHardModeRules.Hard : BigHardModeRules.HardPlus });
            Assert.Equal(allowed ? null : BigHardModeRules.OneTimeActionsBlocked, OneTimeActions.BlockedReason(settings));
        }

        [Theory]
        [InlineData(Off, true)]
        [InlineData(Hard, true)]
        [InlineData(HardPlus, false)]
        public void Digital_dash_offered(int level, bool offered)
        {
            Assert.Equal(offered, BigHardModeRules.DashOffered(level));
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
        [InlineData(Hard, 37.5f, "Carburettor", false, 37.5f)]    // engine parts stay
        [InlineData(Hard, 20f, "", true, 10f)]                   // a tyre pays half
        [InlineData(Hard, 7.5f, "", true, 3.75f)]
        [InlineData(Hard, 0.01f, "", true, 0.01f)]               // at least one cent
        [InlineData(Hard, 0f, "", true, 0f)]                     // a refused tyre stays refused
        [InlineData(Hard, 8f, "", false, 8f)]
        [InlineData(Off, 20f, "", true, 20f)]
        public void Part_sell_value(int level, float gameValue, string engineString, bool tyre, float value)
        {
            Assert.Equal(value, BigHardModeRules.PartSellValue(level, gameValue, engineString, tyre));
        }

        [Fact]
        public void Seven_engine_parts() => Assert.Equal(7, BigHardModeRules.EngineParts.Distinct().Count());

        [Theory]
        [InlineData(Off, 1f)]
        [InlineData(Hard, 0.8f)]
        [InlineData(HardPlus, 0.7f)]
        public void Crate_fill(int level, float fill) => Assert.Equal(fill, BigHardModeRules.CrateFill(level));

        [Theory]
        [InlineData(Off, true, true, true)]
        [InlineData(Hard, true, true, true)]
        [InlineData(HardPlus, false, false, true)]
        public void Road_allowed(int level, bool good, bool poor, bool bad)
        {
            Assert.Equal(new[] { good, poor, bad }, BigHardModeRules.RoadAllowed(level));
        }

        [Theory]
        [InlineData(5, 3, 7, 1.5f, 9)]
        [InlineData(2, 2, 5, 1.5f, 4)]
        [InlineData(5, 3, 7, 1f, 5)]
        [InlineData(2, 2, 5, 1f, 2)]
        public void Worse_road_count(int count, int low, int high, float factor, int worse) => Assert.Equal(worse, BigHardModeRules.WorseRoadCount(count, low, high, factor));

        [Theory]
        // level, game kind, draw, route pieces -> kind
        [InlineData(Off, BigHardModeRules.ScrapyardStop, 0.1, 4, BigHardModeRules.ScrapyardStop)]
        [InlineData(Off, BigHardModeRules.PetrolStationStop, 0.9, 4, BigHardModeRules.PetrolStationStop)]
        [InlineData(Hard, BigHardModeRules.ScrapyardStop, 0.49, 5, BigHardModeRules.PetrolStationStop)]
        [InlineData(Hard, BigHardModeRules.ScrapyardStop, 0.5, 5, BigHardModeRules.NoStopOff)]
        [InlineData(Hard, BigHardModeRules.ScrapyardStop, 0.49, 4, BigHardModeRules.NoStopOff)]
        [InlineData(Hard, BigHardModeRules.PetrolStationStop, 0.9, 5, BigHardModeRules.PetrolStationStop)]
        [InlineData(Hard, BigHardModeRules.PetrolStationStop, 0.9, 6, BigHardModeRules.PetrolStationStop)]
        [InlineData(Hard, BigHardModeRules.PetrolStationStop, 0.9, 4, BigHardModeRules.NoStopOff)]
        [InlineData(Hard, BigHardModeRules.NoStopOff, 0.1, 5, BigHardModeRules.NoStopOff)]
        [InlineData(HardPlus, BigHardModeRules.PetrolStationStop, 0.1, 6, BigHardModeRules.PetrolStationStop)]
        [InlineData(HardPlus, BigHardModeRules.PetrolStationStop, 0.1, 5, BigHardModeRules.NoStopOff)]
        [InlineData(HardPlus, BigHardModeRules.ScrapyardStop, 0.1, 6, BigHardModeRules.NoStopOff)]
        [InlineData(HardPlus, BigHardModeRules.ScrapyardStop, 0.1, 5, BigHardModeRules.NoStopOff)]
        [InlineData(HardPlus, BigHardModeRules.NoStopOff, 0.1, 6, BigHardModeRules.NoStopOff)]
        public void Stop_off(int level, int gameKind, double draw, int segments, int kind)
        {
            Assert.Equal(kind, BigHardModeRules.StopOff(level, gameKind, draw, segments));
        }

        [Theory]
        [InlineData(Off, false)]
        [InlineData(Hard, false)]
        [InlineData(HardPlus, true)]
        public void Only_Hard_plus_holds_the_traffic(int level, bool held) => Assert.Equal(held, BigHardModeRules.HoldsTraffic(level));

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
