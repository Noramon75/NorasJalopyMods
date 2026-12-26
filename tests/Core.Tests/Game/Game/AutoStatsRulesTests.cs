using Xunit;

namespace NorasJalopyMods.Core.Tests
{
    public class AutoStatsRulesTests
    {
        [Fact]
        public void The_key_goes_from_hidden_to_short_to_full_and_back()
        {
            Assert.Equal(AutoStatsRules.Short, AutoStatsRules.Next(AutoStatsRules.Hidden));
            Assert.Equal(AutoStatsRules.Full, AutoStatsRules.Next(AutoStatsRules.Short));
            Assert.Equal(AutoStatsRules.Hidden, AutoStatsRules.Next(AutoStatsRules.Full));
        }
    }
}
