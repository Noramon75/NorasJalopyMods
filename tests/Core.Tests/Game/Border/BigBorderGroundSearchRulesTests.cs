using static NorasJalopyMods.BigBorderGroundSearchRules;

namespace NorasJalopyMods.Core.Tests
{
    // Ground search at the border: what the guard takes from around the post (BigBorderGroundSearchRules).
    public class BigBorderGroundSearchRulesTests
    {
        static Item Loose(bool tradeGood, bool banned = false, bool purchased = false) =>
            new Item { Name = "Thing", ObjectID = 5, Free = true, InRadius = true, TradeGood = tradeGood, Banned = banned, Purchased = purchased };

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
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.InRadius = false; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.Baseline = true; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.InEngine = true; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.InGateLock = true; return i; })));
            Assert.Equal(Find.Ignore, Classify(Changed(i => { i.BeingRemoved = true; return i; })));
        }

        [Theory]
        [InlineData(3f, 4f, 0f, 5f, true)]
        [InlineData(3f, 4f, 0.1f, 5f, false)]
        [InlineData(-100f, 0f, 0f, 125f, true)]
        [InlineData(0f, 0f, -125.5f, 125f, false)]
        public void Radius_includes_its_edge(float dx, float dy, float dz, float radius, bool inside) =>
            Assert.Equal(inside, InRadius(dx, dy, dz, radius));
    }
}
