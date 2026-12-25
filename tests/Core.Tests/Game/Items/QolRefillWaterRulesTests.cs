namespace NorasJalopyMods.Core.Tests
{
    public class QolRefillWaterRulesTests
    {
        [Theory]
        [InlineData(12, 12, 4)]
        [InlineData(4, 4, 4)]
        [InlineData(3, 8, 3)]
        [InlineData(8, 1, 1)]
        [InlineData(0, 8, 0)]   // empty source
        [InlineData(8, 0, 0)]   // full target
        [InlineData(8, -1, 0)]
        public void A_portion_is_a_third_of_a_bottle_or_the_rest(int left, int room, int units)
        {
            Assert.Equal(units, QolRefillWaterRules.Portion(left, room));
        }
    }
}
