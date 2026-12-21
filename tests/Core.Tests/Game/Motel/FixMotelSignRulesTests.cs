namespace NorasJalopyMods.Core.Tests
{
    public class FixMotelSignRulesTests
    {
        static bool FontWithoutCAcute(char c) => c != 'ć';

        [Fact]
        public void A_letter_the_font_lacks_becomes_its_base_letter()
        {
            Assert.Equal("Za jednu sobu po nocenju", FixMotelSignRules.Printable("Za jednu sobu po noćenju", FontWithoutCAcute));
        }

        [Fact]
        public void Letters_the_font_has_stay()
        {
            Assert.Equal("U jedné místnosti a noc", FixMotelSignRules.Printable("U jedné místnosti a noc", FontWithoutCAcute));
            Assert.Equal("За една стая на нощ", FixMotelSignRules.Printable("За една стая на нощ", FontWithoutCAcute));
        }

        [Fact]
        public void A_letter_without_a_base_letter_in_the_font_stays()
        {
            Assert.Equal("için", FixMotelSignRules.Printable("için", c => c != 'ı' && c != 'ç' && c != 'c'));
            Assert.Equal("ı", FixMotelSignRules.Printable("ı", c => false));
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void Empty_text_stays(string text)
        {
            Assert.Equal(text, FixMotelSignRules.Printable(text, c => false));
        }
    }
}
