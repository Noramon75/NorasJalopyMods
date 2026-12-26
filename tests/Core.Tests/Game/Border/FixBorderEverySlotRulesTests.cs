namespace NorasJalopyMods.Core.Tests
{
    // Fix: Border search checks every slot size (FixBorderEverySlotRules).
    public class FixBorderEverySlotRulesTests
    {
        [Theory]
        [InlineData(1, true)]    // the boot search is completed
        [InlineData(2, false)]   // the crate search of the game's roll stays
        [InlineData(0, false)]   // no search
        public void Only_the_boot_search_is_completed(int searchState, bool completes)
        {
            Assert.Equal(completes, FixBorderEverySlotRules.Completes(searchState));
        }

        [Theory]
        // leaving, fitted, personal, trade good, banned, purchased -> find
        [InlineData(false, false, false, true, true, true, "Banned")]    // banned good
        [InlineData(false, false, false, true, false, true, "Ignore")]   // allowed good
        [InlineData(false, false, false, true, false, false, "Ignore")]  // trade goods are tested only for being banned
        [InlineData(false, false, false, false, false, false, "Stolen")] // unpaid tyre or repair kit
        [InlineData(false, false, false, false, false, true, "Ignore")]  // paid item
        [InlineData(true, false, false, true, true, true, "Ignore")]     // the game's search took it already
        [InlineData(true, false, false, false, false, false, "Ignore")]
        [InlineData(false, true, false, false, false, false, "Ignore")]  // fitted part
        [InlineData(false, false, true, false, false, false, "Ignore")]  // key, passport, wallet
        public void Items_are_tested_as_in_a_small_slot(bool leaving, bool fitted, bool personal, bool tradeGood, bool banned, bool purchased, string expected)
        {
            Assert.Equal(expected, FixBorderEverySlotRules.Classify(leaving, fitted, personal, tradeGood, banned, purchased).ToString());
        }

        [Theory]
        [InlineData("Stolen", 1, true)]   // an unpaid basket with the player's goods stays
        [InlineData("Stolen", 0, false)]  // an empty one, or one whose goods are all taken, goes
        [InlineData("Banned", 2, true)]
        [InlineData("Ignore", 3, false)]  // nothing to take
        public void A_container_stays_while_it_holds_goods_that_stay(string found, int staying, bool keeps)
        {
            Assert.Equal(keeps, FixBorderEverySlotRules.Keeps((FixBorderEverySlotRules.Find)System.Enum.Parse(typeof(FixBorderEverySlotRules.Find), found), staying));
        }
    }
}
