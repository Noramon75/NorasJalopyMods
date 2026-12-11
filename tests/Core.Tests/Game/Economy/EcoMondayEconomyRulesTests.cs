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

        [Fact]
        public void A_week_is_the_mondays_of_weekdays()
        {
            for (int day = -20; day <= 60; day++) { Assert.Equal(QolWeekdaysRules.IsMonday(day), EcoMondayEconomyRules.IsChangeDay(day, EcoMondayEconomyRules.Week)); }
        }

        [Theory]
        [InlineData(5, new[] { 1, 6, 11, 16 })]
        [InlineData(3, new[] { 1, 4, 7, 10, 13, 16 })]
        public void Hard_mode_periods_change_from_day_1(int period, int[] days)
        {
            Assert.Equal(days, Enumerable.Range(1, 16).Where(d => EcoMondayEconomyRules.IsChangeDay(d, period)));
        }

        [Fact]
        public void No_period_never_changes() => Assert.False(EcoMondayEconomyRules.IsChangeDay(1, 0));

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        [InlineData(6)]
        public void With_state_6_every_draw_gives_another_of_six(int old)
        {
            int last = EcoMondayEconomyRules.LastWithState6;
            Assert.Equal(5, EcoMondayEconomyRules.Draws(old, last));
            var states = Enumerable.Range(0, 5).Select(d => EcoMondayEconomyRules.Next(old, d, last)).ToList();
            Assert.Equal(Enumerable.Range(1, 6).Where(s => s != old), states.OrderBy(s => s));
        }

        [Fact]
        public void With_state_6_and_no_valid_old_state_all_six_can_come()
        {
            Assert.Equal(6, EcoMondayEconomyRules.Draws(0, EcoMondayEconomyRules.LastWithState6));
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, Enumerable.Range(0, 6).Select(d => EcoMondayEconomyRules.Next(0, d, EcoMondayEconomyRules.LastWithState6)));
        }
    }
}
