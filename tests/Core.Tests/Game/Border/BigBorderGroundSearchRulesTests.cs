using static NorasJalopyMods.BigBorderGroundSearchRules;

namespace NorasJalopyMods.Core.Tests
{
    // Border search includes the ground: what the guard takes from around the post (BigBorderGroundSearchRules).
    public class BigBorderGroundSearchRulesTests
    {
        static Item Loose(bool tradeGood, bool banned = false, bool purchased = false) =>
            new Item { Name = "Thing", ObjectID = 5, Free = true, InBox = true, TradeGood = tradeGood, Banned = banned, Purchased = purchased };

        [Fact]
        public void A_banned_trade_good_is_banned() => Assert.Equal(Find.Banned, Classify(Loose(true, banned: true)));

        [Fact]
        public void An_allowed_trade_good_stays_paid_or_not()
        {
            Assert.Equal(Find.Ignore, Classify(Loose(true)));
            Assert.Equal(Find.Ignore, Classify(Loose(true, purchased: true)));
        }

        [Fact]
        public void An_unpaid_item_is_stolen_a_paid_one_stays()
        {
            Assert.Equal(Find.Stolen, Classify(Loose(false)));
            Assert.Equal(Find.Ignore, Classify(Loose(false, purchased: true)));
        }

        [Theory]
        [InlineData("CarKey")]
        [InlineData("PassportStuff")]
        [InlineData("Wallet")]
        public void The_players_papers_stay(string name)
        {
            var item = Loose(false);
            item.Name = name;
            item.ObjectID = 0;
            Assert.Equal(Find.Ignore, Classify(item));
            item.ObjectID = 7;
            Assert.Equal(Find.Stolen, Classify(item));
        }

        [Fact]
        public void Items_not_free_out_of_reach_fitted_or_scenery_stay()
        {
            var banned = Loose(true, banned: true);
            Item Changed(System.Func<Item, Item> change) => change(banned);
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.Free = false; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.InBox = false; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.Baseline = true; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.InEngine = true; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.InGateLock = true; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.BeingRemoved = true; return i; })));
        }

        // The search box: 75 to every side of the post and 25 up and down, aligned with the gate.
        [Theory]
        [InlineData(0f, 0f, 0f, 75f, true)]
        [InlineData(0f, 0f, 75.1f, 75f, false)]
        [InlineData(-75f, 0f, 0f, 75f, true)]
        [InlineData(-75.1f, 0f, 0f, 75f, false)]
        [InlineData(74f, 0f, 74f, 75f, true)]
        [InlineData(76f, 0f, 70f, 75f, false)]
        public void SearchBox_includes_its_edges_along_the_driving_direction(float dx, float dy, float dz, float half, bool inside) =>
            Assert.Equal(inside, InSearchBox(dx, dy, dz, 0f, 1f, half, 25f));

        [Theory]
        [InlineData(25f, true)]
        [InlineData(-25f, true)]
        [InlineData(25.1f, false)]
        [InlineData(-30f, false)]
        public void SearchBox_is_limited_in_height(float dy, bool inside) =>
            Assert.Equal(inside, InSearchBox(0f, dy, 0f, 0f, 1f, 75f, 25f));

        [Fact]
        public void SearchBox_is_a_square_aligned_with_the_gate()
        {
            float c = (float)System.Math.Sqrt(0.5);
            // Driving towards (1, 1); its left is (-1, 1). The corner (along 70, side 70) lies 99
            // units from the post, inside the box though outside a circle of the same half width.
            Assert.True(InSearchBox(0f, 0f, 140f * c, c, c, 75f, 25f));
            // The world point (100, 0) is along 70.7 and to the right by 70.7: inside.
            Assert.True(InSearchBox(100f, 0f, 0f, c, c, 75f, 25f));
            // Beyond the edge along the direction.
            Assert.False(InSearchBox(76f * c, 0f, 76f * c, c, c, 75f, 25f));
        }
    }
}
