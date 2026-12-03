namespace NorasJalopyMods.Core.Tests
{
    public class FixGateOpeningRulesTests
    {
        [Theory]
        [InlineData(true, true, true)]
        [InlineData(true, false, false)]
        [InlineData(false, true, false)]
        [InlineData(false, false, false)]
        public void Only_a_closing_shop_gate_stops_when_hit(bool shopGate, bool closing, bool expected)
        {
            Assert.Equal(expected, FixGateOpeningRules.Stops(shopGate, closing));
        }
    }
}
