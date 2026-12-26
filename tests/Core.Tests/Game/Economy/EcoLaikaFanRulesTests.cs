using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class EcoLaikaFanRulesTests
    {
        [Theory]
        [InlineData(0, 1, "Laika-Fan (Lv. 1)")]
        [InlineData(1, 2, "Laika-Fan (Lv. 2)")]
        [InlineData(4, 5, "Laika-Fan (Lv. 5)")]
        [InlineData(-3, 1, "Laika-Fan (Lv. 1)")]
        public void The_level_starts_at_one_and_rises_with_every_sale(int sales, int level, string name)
        {
            Assert.Equal(level, EcoLaikaFanRules.Level(sales));
            Assert.Equal(name, EcoLaikaFanRules.NameText(sales));
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(3, 2)]
        [InlineData(0, 0)]
        public void A_level_sets_one_sale_less(int level, int sales)
        {
            Assert.Equal(sales, EcoLaikaFanRules.SalesForLevel(level));
        }

        // The game's sell value of a part by condition (ObjectPickup): 0 broken, 34 % and 67 % below
        // a third and two thirds of the durability, else the full value; Mathf.Round rounds halves to even.
        [Theory]
        [InlineData(100f, 0f, 100f, 0f)]
        [InlineData(100f, 20f, 100f, 34f)]
        [InlineData(100f, 50f, 100f, 67f)]
        [InlineData(100f, 70f, 100f, 100f)]
        [InlineData(100f, 100f, 100f, 100f)]
        [InlineData(50f, 1f, 3f, 17f)]
        [InlineData(75f, 1.5f, 3f, 50f)]    // 50.25
        [InlineData(0f, 3f, 3f, 0f)]
        public void A_parts_sell_value_follows_its_condition(float original, float condition, float durability, float expected)
        {
            Assert.Equal(expected, EcoLaikaFanRules.SellValue(original, condition, durability));
        }

        [Fact]
        public void An_original_part_is_worth_nothing()
        {
            var item = EcoLaikaFanRules.Part("engine", EcoLaikaFanRules.StarterLoadId, 200f, 3f, 3f);
            Assert.Equal(0m, item.Value);
            Assert.Equal("original", item.Note);
            Assert.Equal(100m, EcoLaikaFanRules.Part("engine", 2, 100f, 3f, 3f).Value);
        }

        [Theory]
        [InlineData(0, 1.0)]
        [InlineData(1, 1.5)]
        [InlineData(2, 2.0)]
        [InlineData(5, 3.5)]
        [InlineData(-1, 1.0)]
        public void Every_sale_adds_half_to_the_factor(int sales, double factor)
        {
            Assert.Equal((decimal)factor, EcoLaikaFanRules.Factor(sales));
            Assert.Equal((int)(factor * 100), EcoLaikaFanRules.Percent(sales));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(3, 1)]
        [InlineData(401, 200)]
        [InlineData(400.5, 200)]
        public void The_fan_pays_half_rounded_down(double value, int price)
        {
            Assert.Equal(price, EcoLaikaFanRules.Price((decimal)value));
        }

        [Fact]
        public void The_offer_adds_parts_and_extras_and_halves_the_sum()
        {
            var items = new[]
            {
                EcoLaikaFanRules.Part("engine", 1, 50f, 3f, 3f),
                EcoLaikaFanRules.Part("carburettor", 3, 75f, 1.5f, 3f),
                EcoLaikaFanRules.ExtraItem("roof rack", 300f),
                EcoLaikaFanRules.ExtraItem("bull bar", 0f),
            };
            var offer = EcoLaikaFanRules.Build(items, 2);
            Assert.Equal(350m, offer.Value);
            Assert.Equal(175, offer.Price);
            Assert.True(offer.Cargo);
            Assert.Equal("price not found", offer.Items.Last().Note);
        }

        [Fact]
        public void Only_original_parts_give_no_offer()
        {
            var offer = EcoLaikaFanRules.Build(new[] { EcoLaikaFanRules.Part("engine", 1, 50f, 3f, 3f), EcoLaikaFanRules.Part("battery", 1, 20f, 3f, 3f) }, 0);
            Assert.Equal(0, offer.Price);
            Assert.False(offer.Cargo);
            Assert.Contains("no offer", EcoLaikaFanRules.Describe(offer));
        }

        [Fact]
        public void A_tool_rack_has_cost_every_level_up_to_its_own()
        {
            var prices = new[] { 100f, 150f, 200f };
            Assert.Equal(0f, EcoLaikaFanRules.ToolRackPrice(0, prices));
            Assert.Equal(100f, EcoLaikaFanRules.ToolRackPrice(1, prices));
            Assert.Equal(450f, EcoLaikaFanRules.ToolRackPrice(3, prices));
            Assert.Equal(450f, EcoLaikaFanRules.ToolRackPrice(4, prices));
            // Levels owned for good are left out.
            Assert.Equal(350f, EcoLaikaFanRules.ToolRackPrice(3, prices, 1));
            Assert.Equal(0f, EcoLaikaFanRules.ToolRackPrice(2, prices, 2));
        }

        [Fact]
        public void The_line_names_the_offer_and_the_question_warns_of_the_cargo()
        {
            Assert.Equal("Nice Laika 601! Do you want to sell it? I'll pay 1200.", EcoLaikaFanRules.OfferText(1200));
            Assert.Equal("Sell Laika for 1200? Cargo is lost and you get a new one.", EcoLaikaFanRules.QuestionText(1200));
        }

        [Theory]
        [InlineData(null, 0)]
        [InlineData("", 0)]
        [InlineData("sales=3\n", 3)]
        [InlineData("# comment\r\nother=1\r\nsales = 2\r\n", 2)]
        [InlineData("sales=-4", 0)]
        [InlineData("sales=x", 0)]
        public void The_sales_file_is_read_leniently(string text, int sales)
        {
            Assert.Equal(sales, EcoLaikaFanRules.ParseSales(text));
        }

        [Fact]
        public void The_sales_file_reads_back_what_it_writes()
        {
            string text = EcoLaikaFanRules.FormatSales(4);
            Assert.StartsWith("#", text);
            Assert.Equal(4, EcoLaikaFanRules.ParseSales(text));
            Assert.Equal(0, EcoLaikaFanRules.ParseSales(EcoLaikaFanRules.FormatSales(-2)));
        }
        [Fact]
        public void The_reset_empties_every_slot_and_wheel_and_dents_the_door()
        {
            var keys = EcoLaikaFanRules.ResetKeys();
            foreach (string slot in new[] { "carEngine", "ignitionCoil", "fuelTank", "carburettor", "airFilter", "waterTank", "battery" })
            {
                Assert.Contains(keys, k => k.Key == slot + "ID" && k.Op == EcoLaikaFanRules.KeyOp.Int && k.Value == 0);
                Assert.Contains(keys, k => k.Key == slot + "Condition" && k.Op == EcoLaikaFanRules.KeyOp.Delete);
            }
            foreach (string wheel in new[] { "fl", "fr", "rl", "rr" })
            {
                Assert.Contains(keys, k => k.Key == wheel + "WheelID" && k.Op == EcoLaikaFanRules.KeyOp.Int && k.Value == 0);
            }
            foreach (string extra in new[] { "roofRack", "bullBar", "mudGuards", "dashUI", "lightRack", "toolRack" })
            {
                Assert.Contains(keys, k => k.Key == extra + "Installed" && k.Op == EcoLaikaFanRules.KeyOp.Delete);
                Assert.Contains(keys, k => k.Key == extra + "Weight" && k.Op == EcoLaikaFanRules.KeyOp.Delete);
            }
            Assert.Contains(keys, k => k.Key == "doorFitted" && k.Op == EcoLaikaFanRules.KeyOp.Bool && k.Value == 1);
            Assert.Contains(keys, k => k.Key == "carDoorRepaired" && k.Op == EcoLaikaFanRules.KeyOp.Bool && k.Value == 0);
            Assert.Contains(keys, k => k.Key == "trabbiPaint.txt" && k.Op == EcoLaikaFanRules.KeyOp.Delete);
            Assert.Contains(keys, k => k.Key == "customDecal" && k.Op == EcoLaikaFanRules.KeyOp.Delete);
            Assert.Equal(keys.Count, keys.Select(k => k.Key).Distinct().Count());
        }

        // Money, odometer, statistics, story, and the save tags behind achievements stay.
        [Theory]
        [InlineData("moneyAmount")]
        [InlineData("norasMoneyInCents")]
        [InlineData("odometerTotalDistance")]
        [InlineData("daysPassed")]
        [InlineData("footStepsCounter")]
        [InlineData("fuelUsedStats")]
        [InlineData("tyrePoppedStats")]
        [InlineData("topSpeedStats")]
        [InlineData("repairKitsUsedStats")]
        [InlineData("cleanedTimes")]
        [InlineData("gerGoodTracker")]
        [InlineData("uncleStoryCompleted")]
        [InlineData("uncleTutorialCompleted")]
        [InlineData("stampSave5")]
        [InlineData("routeLevel")]
        [InlineData("economyState")]
        [InlineData("plateStringID")]
        public void The_reset_leaves_money_progress_and_statistics_alone(string key)
        {
            Assert.DoesNotContain(EcoLaikaFanRules.ResetKeys(), k => k.Key == key);
        }
    }
}
