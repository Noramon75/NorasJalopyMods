using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class EcoMondayEconomyRulesTests
    {
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void Every_draw_gives_another_state_and_each_other_state_once(int old)
        {
            Assert.Equal(4, EcoMondayEconomyRules.Draws(old));
            var states = Enumerable.Range(0, 4).Select(d => EcoMondayEconomyRules.Next(old, d)).ToList();
            Assert.DoesNotContain(old, states);
            Assert.Equal(Enumerable.Range(1, 5).Where(s => s != old), states.OrderBy(s => s));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        public void Without_a_valid_old_state_all_five_can_come(int old)
        {
            Assert.Equal(5, EcoMondayEconomyRules.Draws(old));
            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, Enumerable.Range(0, 5).Select(d => EcoMondayEconomyRules.Next(old, d)));
        }
    }
}
