namespace NorasJalopyMods.Core.Tests
{
    public class QolRadioKeyOffRulesTests
    {
        [Fact]
        public void Radio_stays_on_with_a_charged_battery()
        {
            Assert.True(QolRadioKeyOffRules.KeepOn(true, 12f, 80f));
        }

        [Fact]
        public void Radio_goes_off_without_a_battery()
        {
            Assert.False(QolRadioKeyOffRules.KeepOn(false, 12f, 80f));
        }

        [Theory]
        [InlineData(0f, 80f)]
        [InlineData(-1f, 80f)]
        [InlineData(12f, 0f)]
        public void Radio_goes_off_when_the_battery_is_empty_or_worn_out(float charge, float condition)
        {
            Assert.False(QolRadioKeyOffRules.KeepOn(true, charge, condition));
        }
    }
}
