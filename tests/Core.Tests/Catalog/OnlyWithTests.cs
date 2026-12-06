using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // Mods usable only while another one is active (ModInfo.OnlyWith): Uncle knows it all.
    public class OnlyWithTests
    {
        static ModCatalog Catalog() => new ModCatalog(new[]
        {
            new ModInfo { Key = "Main", Name = "Main", Tab = ModTab.Sound, Category = "Radio" },
            new ModInfo { Key = "Extra", Name = "Extra", Tab = ModTab.Sound, Category = "Radio", OnlyWith = "Main" },
        });

        [Fact]
        public void It_is_blocked_while_the_other_mod_is_not_selected()
        {
            Assert.Equal("only with Main.", Catalog().BlockReason("Extra", new HashSet<string>()));
        }

        [Fact]
        public void It_is_free_while_the_other_mod_is_selected()
        {
            Assert.Null(Catalog().BlockReason("Extra", new HashSet<string> { "Main" }));
        }

        [Fact]
        public void An_unknown_mod_is_rejected()
        {
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo { Key = "X", Name = "X", OnlyWith = "Missing" } }));
        }

        [Fact]
        public void It_gets_no_select_all_with_the_other_mod()
        {
            Assert.Empty(new ModView(Catalog()).Tabs.Single().Categories.Single().SelectAllKeys);
        }

        [Fact]
        public void Uncle_knows_it_all_goes_with_own_radio_music_and_is_shown_in_game()
        {
            var uncle = ModCatalog.Current.Find(ModKeys.RadioUncle);
            Assert.Equal(ModKeys.RadioMusic, uncle.OnlyWith);
            Assert.False(uncle.AppOnly);
            Assert.False(uncle.HasOptions);
            Assert.Null(ModCatalog.Current.BlockReason(ModKeys.RadioUncle, new HashSet<string> { ModKeys.RadioMusic }));
        }
    }
}
