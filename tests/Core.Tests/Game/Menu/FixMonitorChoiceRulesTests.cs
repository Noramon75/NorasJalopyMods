namespace NorasJalopyMods.Core.Tests
{
    public class FixMonitorChoiceRulesTests
    {
        [Theory]
        [InlineData(0, 2, 0)]
        [InlineData(1, 2, 1)]
        [InlineData(2, 3, 2)]
        [InlineData(1, 1, 0)]  // the chosen monitor is not connected
        [InlineData(2, 2, 0)]
        [InlineData(-1, 2, 0)]
        public void The_saved_monitor_counts_while_it_is_connected(int saved, int connected, int index)
        {
            Assert.Equal(index, FixMonitorChoiceRules.Index(saved, connected));
        }
    }
}
