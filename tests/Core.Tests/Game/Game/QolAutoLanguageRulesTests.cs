using System;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class QolAutoLanguageRulesTests
    {
        [Theory]
        [InlineData("last", "DE", "DE")]
        [InlineData("last", "", null)]    // never chosen: the game asks
        [InlineData("fr", "DE", "FR")]
        [InlineData("pt_br", "DE", "PT_BR")]
        [InlineData("game", "DE", null)]
        [InlineData("", "DE", null)]
        [InlineData("xx", "DE", null)]
        public void The_value_gives_the_language_or_lets_the_game_ask(string value, string last, string code)
        {
            Assert.Equal(code, QolAutoLanguageRules.Code(value, last));
        }

        [Fact]
        public void The_list_starts_with_the_last_language_and_holds_every_flag()
        {
            ModInfo mod = ModCatalog.Current.Find(ModKeys.AutoLanguage);
            Assert.Equal("last", mod.Options[mod.DefaultIndex].Value);
            Assert.Equal(2 + 19, mod.Options.Count);
            Assert.Equal(mod.Options.Skip(2).Select(o => o.Label).OrderBy(l => l, StringComparer.Ordinal), mod.Options.Skip(2).Select(o => o.Label));
        }
    }
}
