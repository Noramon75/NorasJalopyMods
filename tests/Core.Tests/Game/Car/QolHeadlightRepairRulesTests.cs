namespace NorasJalopyMods.Core.Tests
{
    public class QolHeadlightRepairRulesTests
    {
        [Theory]
        [InlineData(false, 0, 0)]
        [InlineData(false, 2, 2)]
        [InlineData(true, 0, 1)]
        [InlineData(true, 3, 1)]
        public void With_the_mod_the_flicker_value_keeps_the_light_on(bool on, int randomizer, int expected)
        {
            Assert.Equal(expected, QolHeadlightRepairRules.Randomizer(on, randomizer));
        }
    }
}
