
namespace NorasJalopyMods.Core.Tests
{
    // The shared rules of Unpaid crowbar unusable and Unpaid jack unusable, and the note of every refused unpaid item.
    public class HelperUnpaidToolRulesTests
    {
        [Theory]
        [InlineData(true, true, false, true)]
        [InlineData(true, true, true, false)]
        [InlineData(true, false, false, false)]
        [InlineData(false, true, false, false)]
        public void An_unpaid_item_is_refused_only_while_the_mod_is_on(bool on, bool hasPickup, bool purchased, bool refused)
        {
            Assert.Equal(refused, HelperUnpaidToolRules.Refuses(on, hasPickup, purchased));
        }

        [Theory]
        [InlineData(10f, -1f, true)]
        [InlineData(10f, 9f, false)]
        [InlineData(10f, 7.5f, false)]
        [InlineData(10f, 7f, true)]
        [InlineData(2f, 50f, true)]
        public void The_note_shows_again_only_after_the_gap(float now, float last, bool shows)
        {
            Assert.Equal(shows, HelperUnpaidToolRules.ShowsNote(now, last));
        }
    }
}
