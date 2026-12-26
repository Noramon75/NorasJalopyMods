using System.Collections.Generic;
using System.Linq;
using R = NorasJalopyMods.AutoStoryRestartRules;
using KeyOp = NorasJalopyMods.EcoLaikaFanRules.KeyOp;

namespace NorasJalopyMods.Core.Tests
{
    // The rules of Restart story: points, prices, what can be picked, and what the save becomes.
    public class AutoStoryRestartRulesTests
    {
        const int Engine = 0, DashExtra = R.FirstExtra + 3, RackExtra = R.FirstExtra + 5;

        static R.State State(int level, int finished, int rack = 1, bool fitted = true)
        {
            var s = new R.State { Level = level, Finished = finished, RackLevel = rack };
            for (int i = 0; i < s.Fitted.Length; i++) { s.Fitted[i] = fitted; }
            return s;
        }

        static IEnumerable<int> Listed(R.State s, int first, int end) { return Enumerable.Range(first, end - first).Where(i => R.Listed(s, i)); }

        static bool[] Picks(params int[] items)
        {
            var p = new bool[R.Count];
            foreach (int i in items) { p[i] = true; }
            return p;
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(3, 1)]
        [InlineData(4, 2)]
        [InlineData(19, 7)]
        [InlineData(37, 13)]
        public void Every_third_restart_brings_a_point_more(int restart, int points)
        {
            Assert.Equal(points, R.PointsOf(restart));
            int next = R.NextStep(restart);
            Assert.Equal(points + 1, R.PointsOf(next));
            Assert.Equal(points, R.PointsOf(next - 1));
        }

        [Fact]
        public void A_finished_story_brings_its_points_once()
        {
            R.State s = State(1, 6);
            Assert.Equal(2, s.Points);
            s.Used = 6;
            Assert.Equal(0, s.Points);
            Assert.Equal(0, State(0, 6).Points);
        }

        [Theory]
        [InlineData(1, "Points left: 1 of 1", "After 4 completed stories you get 2 points.")]
        [InlineData(6, "Points left: 2 of 2", "After 7 completed stories you get 3 points.")]
        [InlineData(0, "Points left: 0 of 0", "After 1 completed story you get 1 point.")]
        public void The_page_says_when_more_points_come(int finished, string left, string next)
        {
            Assert.Equal(left, R.PointsText(State(1, finished), new bool[R.Count]));
            Assert.Equal(next, R.NextPointsText(State(1, finished)));
        }

        [Fact]
        public void All_parts_and_extras_cost_one_point_each()
        {
            R.State s = State(1, 37);
            var picked = new bool[R.Count];
            for (int i = 0; i < R.FirstUpgrade; i++) { Assert.Null(R.Toggle(s, picked, i)); }
            Assert.Equal(0, R.Left(s, picked));
            Assert.True(R.Valid(s, picked));
        }

        [Fact]
        public void More_than_the_points_allow_is_refused()
        {
            R.State s = State(1, 1);
            var picked = new bool[R.Count];
            Assert.Null(R.Toggle(s, picked, Engine));
            Assert.NotNull(R.Toggle(s, picked, 1));
            Assert.False(picked[1]);
            Assert.False(R.Valid(s, Picks(0, 1)));
        }

        [Theory]
        [InlineData(R.MediumTyres, 4, 2)]
        [InlineData(R.HardTyres, 7, 3)]
        [InlineData(R.Money2, 4, 2)]
        [InlineData(R.Money2 + 1, 7, 3)]
        [InlineData(R.Money2 + 2, 10, 4)]
        [InlineData(R.Money5, 13, 5)]
        [InlineData(R.Dash, 10, 4)]
        [InlineData(R.Roof, 10, 4)]
        [InlineData(R.Rack1, 5, 2)]
        [InlineData(R.Rack1 + 1, 10, 4)]
        [InlineData(R.Rack3, 20, 7)]
        public void An_upgrade_can_be_bought_from_its_restart_on_and_is_affordable_then(int item, int from, int price)
        {
            Assert.Equal(price, R.Price(item));
            foreach (int level in new[] { 1, 2 })
            {
                R.State early = State(level, from - 1), now = State(level, from);
                // The higher levels need the one before.
                early.Owned = now.Owned = new R.Upgrades { Tyres = item == R.HardTyres ? 1 : 0, Rack = item > R.Rack1 ? item - R.Rack1 : 0, Money = item > R.Money2 && item <= R.Money5 ? item - R.Money2 : 0 };
                Assert.NotNull(R.Toggle(early, new bool[R.Count], item));
                Assert.Null(R.Toggle(now, new bool[R.Count], item));
            }
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(2, 40)]
        public void The_page_shows_the_first_level_of_every_upgrade_from_the_start(int level, int finished)
        {
            Assert.Equal(new[] { R.MediumTyres, R.Money2, R.Dash, R.Roof, R.Rack1 }, Listed(State(level, finished), R.FirstUpgrade, R.Count));
        }

        [Fact]
        public void On_normal_the_page_only_points_to_the_bonuses_of_hard()
        {
            R.State s = State(0, 40);
            Assert.Empty(Listed(s, 0, R.Count));
            Assert.Contains(R.HardHint, R.Intro(s, new bool[R.Count]));
            Assert.False(R.AsksForLeft(s, new bool[R.Count]));
            Assert.True(R.Valid(s, new bool[R.Count]));
            for (int i = 0; i < R.Count; i++) { Assert.False(R.Valid(s, Picks(i))); }
        }

        [Fact]
        public void The_page_shows_only_parts_and_extras_the_car_has()
        {
            R.State s = State(1, 1, 0, false);
            Assert.Empty(Listed(s, 0, R.FirstUpgrade));
            s.Fitted[Engine] = true;
            Assert.Equal(new[] { Engine }, Listed(s, 0, R.FirstUpgrade));
        }

        [Fact]
        public void An_empty_slot_cannot_be_taken_along()
        {
            Assert.NotNull(R.Toggle(State(1, 10, 0, false), new bool[R.Count], Engine));
        }

        [Theory]
        [InlineData(4, 0, R.MediumTyres, "Medium tyres in Berlin (2 points)")]
        [InlineData(40, 0, R.MediumTyres, "Medium tyres in Berlin (2 points)")]
        [InlineData(7, 1, R.HardTyres, "Upgrade tyres in Berlin to hard (3 points)")]
        [InlineData(40, 2, R.HardTyres, "Hard tyres in Berlin: yours")]
        public void The_tyres_are_bought_level_by_level(int finished, int owned, int shown, string row)
        {
            R.State s = State(1, finished);
            s.Owned = new R.Upgrades { Tyres = owned };
            Assert.Equal(new[] { shown }, new[] { R.MediumTyres, R.HardTyres }.Where(i => R.Listed(s, i)));
            Assert.EndsWith(row, R.RowText(s, new bool[R.Count], shown, null));
            foreach (int i in new[] { R.MediumTyres, R.HardTyres }) { Assert.Equal(i == shown && i > R.MediumTyres + owned - 1, R.Valid(s, Picks(i))); }
        }

        [Theory]
        [InlineData(5, 0, R.Rack1, "Tool rack level 1 (2 points)")]
        [InlineData(40, 0, R.Rack1, "Tool rack level 1 (2 points)")]
        [InlineData(10, 1, R.Rack1 + 1, "Upgrade tool rack to level 2 (4 points)")]
        [InlineData(20, 2, R.Rack3, "Upgrade tool rack to level 3 (7 points)")]
        [InlineData(40, 1, R.Rack1 + 1, "Upgrade tool rack to level 2 (4 points)")]
        [InlineData(40, 3, R.Rack3, "Tool rack level 3: yours")]
        public void The_tool_rack_is_bought_level_by_level(int finished, int owned, int shown, string row)
        {
            R.State s = State(1, finished);
            s.Owned = new R.Upgrades { Rack = owned };
            Assert.Equal(new[] { shown }, new[] { R.Rack1, R.Rack1 + 1, R.Rack3 }.Where(i => R.Listed(s, i)));
            Assert.EndsWith(row, R.RowText(s, new bool[R.Count], shown, null));
            foreach (int i in new[] { R.Rack1, R.Rack1 + 1, R.Rack3 }) { Assert.Equal(i == shown && i > R.Rack1 + owned - 1, R.Valid(s, Picks(i))); }
        }

        [Theory]
        [InlineData(0, 2, "Start money x2 (2 points)", 200, 100)]
        [InlineData(1, 3, "Upgrade start money to x3 (3 points)", 300, 150)]
        [InlineData(2, 4, "Upgrade start money to x4 (4 points)", 400, 200)]
        [InlineData(3, 5, "Upgrade start money to x5 (5 points)", 500, 250)]
        [InlineData(4, 0, "Start money x5: yours", 0, 0)]
        public void The_start_money_is_bought_level_by_level(int owned, int price, string row, int hard, int hardPlus)
        {
            foreach (int level in new[] { 1, 2 })
            {
                R.State s = State(level, 40);
                s.Owned = new R.Upgrades { Money = owned };
                int shown = Assert.Single(Listed(s, R.Money2, R.Money5 + 1));
                Assert.EndsWith(row, R.RowText(s, new bool[R.Count], shown, null));
                if (price == 0) { continue; }
                Assert.Equal(price, R.Price(shown));
                bool[] picked = Picks(shown);
                Assert.True(R.Valid(s, picked));
                string money = (level == 1 ? hard : hardPlus).ToString();
                Assert.EndsWith(" " + money + ".", R.Intro(s, picked)[0]);
                Assert.Contains(" " + money + " instead of ", R.Describe(s, shown));
            }
        }

        [Fact]
        public void A_permanent_upgrade_replaces_the_extra()
        {
            bool[] picked = Picks(DashExtra, RackExtra);
            R.State s = State(1, 19, 2);
            R.Toggle(s, picked, R.Dash);
            Assert.False(picked[DashExtra]);
            Assert.True(picked[RackExtra]);
            picked = Picks(RackExtra);
            s.Owned = new R.Upgrades { Rack = 1 };
            Assert.Null(R.Toggle(s, picked, R.Rack1 + 1));
            Assert.False(picked[RackExtra]);
            picked = Picks(R.FirstExtra);
            Assert.Null(R.Toggle(s, picked, R.Roof));
            Assert.Equal(Picks(R.Roof), picked);
            // A level 2 rack is more than the permanent level 1.
            picked = Picks(RackExtra);
            Assert.Null(R.Toggle(State(1, 9, 2), picked, R.Rack1));
            Assert.True(picked[RackExtra]);
        }

        [Fact]
        public void Points_left_are_asked_about_only_when_they_buy_something()
        {
            Assert.True(R.AsksForLeft(State(1, 1), new bool[R.Count]));
            Assert.False(R.AsksForLeft(State(1, 1), Picks(Engine)));
            // A bare car has nothing to take along, and the first upgrades cost two points.
            Assert.False(R.AsksForLeft(State(1, 3, 0, false), new bool[R.Count]));
            Assert.True(R.AsksForLeft(State(1, 4, 0, false), new bool[R.Count]));
        }

        [Fact]
        public void The_upgrades_read_back_what_they_write()
        {
            for (int tyres = 0; tyres <= 2; tyres++)
            {
                for (int rack = 0; rack <= 3; rack++)
                {
                    foreach (var (dash, roof, money) in new[] { (false, false, 0), (true, false, 1), (false, true, 4), (true, true, 3) })
                    {
                        R.Upgrades u = R.Upgrades.Decode(new R.Upgrades { Tyres = tyres, HasDash = dash, Rack = rack, HasRoof = roof, Money = money }.Encode());
                        Assert.Equal((tyres, dash, rack, roof, money), (u.Tyres, u.HasDash, u.Rack, u.HasRoof, u.Money));
                    }
                }
            }
            Assert.Equal(0, R.Upgrades.Decode(-5).Encode());
        }

        [Fact]
        public void Normal_changes_only_the_story_and_washes_the_car()
        {
            List<EcoLaikaFanRules.KeyChange> changes = R.Changes(State(0, 4), new bool[R.Count]);
            Assert.Equal(R.DirtKeys.Concat(new[] { FixUncleStoryRules.Key, "uncleStoryCompleted" }).Select(k => k + " deleted"), changes.Select(c => c.ToString()));
        }

        [Fact]
        public void Every_dirt_entry_of_the_save_is_washed_off()
        {
            var dirt = SaveSchema.Fields.Where(f => f.Group == SaveSchema.Dirt || f.Key.EndsWith("WheelDirt")).Select(f => f.Key);
            Assert.Equal(dirt.OrderBy(k => k), R.DirtKeys.OrderBy(k => k));
            foreach (int level in new[] { 1, 2 })
            {
                var deleted = R.Changes(State(level, 1), new bool[R.Count]).Where(c => c.Op == KeyOp.Delete).Select(c => c.Key);
                Assert.Empty(R.DirtKeys.Except(deleted));
            }
        }

        [Fact]
        public void Hard_empties_the_car_but_for_what_is_taken_along()
        {
            List<EcoLaikaFanRules.KeyChange> changes = R.Changes(State(1, 13), Picks(Engine, 2, RackExtra, R.Money2));
            var keys = changes.ToDictionary(c => c.Key, c => c);
            foreach (string kept in new[] { "carEngineID", "carEngineCondition", "fuelTankID", "fuelTankFuelAmount", "fuelTankFuelMix", "toolRackInstalled", "toolRackLevel", "doorFitted", "carDoorRepaired", "trabbiPaint.txt", "customDecal" })
            {
                Assert.False(keys.ContainsKey(kept), kept);
            }
            foreach (string gone in new[] { "ignitionCoilID", "batteryCharges", "waterTankWaterCharges", "flWheelID", "rrCompoundID", "rlTyrePurist", "dashUIInstalled", "roofRackWeight", "savedStolenGoods" })
            {
                Assert.True(keys.ContainsKey(gone), gone);
            }
            Assert.Equal(200, keys[EcoMoneyCentsRules.WholeKey].Value);
            Assert.Equal(EcoMoneyCentsRules.Encode(200, 0), keys[EcoMoneyCentsRules.SaveKey].Value);
            Assert.Equal(13, keys["norasRestartH"].Value);
            Assert.Equal(10000, keys["norasUpgradesH"].Value);
            Assert.Equal(KeyOp.Delete, changes[changes.Count - 1].Op);
            Assert.Equal("uncleStoryCompleted", changes[changes.Count - 1].Key);
        }

        [Fact]
        public void Every_entry_of_the_fans_reset_is_kept_or_reset_on_purpose()
        {
            var changed = new HashSet<string>(R.Changes(State(2, 1), new bool[R.Count]).Select(c => c.Key));
            var left = EcoLaikaFanRules.ResetKeys().Select(k => k.Key).Where(k => !changed.Contains(k));
            Assert.Equal(new[] { "doorFitted", "carDoorRepaired", "trabbiPaint.txt", "customDecal" }, left);
        }

        [Fact]
        public void The_save_editor_shows_counts_and_upgrades_but_never_changes_them()
        {
            foreach (string key in AutoStoryVignettesRules.Keys.Concat(R.UsedKeys).Concat(R.UpgradeKeys))
            {
                Assert.False(SaveSchema.Fields.Single(f => f.Key == key).Editable, key);
                foreach (string level in new[] { "hard", "hardplus" }) { Assert.DoesNotContain(BigHardModeRules.ResetKeys(level, 100), k => k.Key == key); }
            }
        }
    }
}
