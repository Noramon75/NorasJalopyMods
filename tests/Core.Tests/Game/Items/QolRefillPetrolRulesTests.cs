namespace NorasJalopyMods.Core.Tests
{
    public class QolRefillPetrolRulesTests
    {
        [Theory]
        [InlineData(9f, 9f, 1f)]
        [InlineData(1f, 1f, 1f)]
        [InlineData(0.6f, 9f, 0.6f)]
        [InlineData(5f, 0.25f, 0.25f)]
        [InlineData(0f, 5f, 0f)]     // empty source
        [InlineData(5f, 0f, 0f)]     // full target
        [InlineData(-0.1f, 5f, 0f)]
        public void A_portion_is_a_litre_or_the_rest(float left, float room, float litres)
        {
            Assert.Equal(litres, QolRefillPetrolRules.Portion(left, room));
        }
    }
}
