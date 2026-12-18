
namespace NorasJalopyMods.Core.Tests
{
    // The shared rule of Unpaid crowbar unusable and Unpaid jack unusable.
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
    }
}
