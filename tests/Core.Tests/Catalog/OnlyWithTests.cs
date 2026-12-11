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
        public void It_is_listed_right_after_the_other_mod_also_from_another_category()
        {
            var catalog = new ModCatalog(new[]
            {
                new ModInfo { Key = "Alpha", Name = "Alpha", Tab = ModTab.BigMods, Category = "World" },
                new ModInfo { Key = "Zulu", Name = "Zulu", Tab = ModTab.BigMods, Category = "World" },
                new ModInfo { Key = "Part2", Name = "B part", Tab = ModTab.BigMods, Category = "Border", OnlyWith = "Alpha" },
                new ModInfo { Key = "Part1", Name = "A part", Tab = ModTab.BigMods, Category = "Border", OnlyWith = "Alpha" },
            });
            var category = new ModView(catalog).Tabs.Single().Categories.Single();
            Assert.Equal("World", category.Name);
            Assert.Equal(new[] { "Alpha", "Part1", "Part2", "Zulu" }, category.Mods.Select(m => m.Key));
        }

        [Fact]
        public void Switching_the_other_mod_off_switches_it_off()
        {
            var catalog = Catalog();
            ModSettings off;
            Assert.Null(new ModSettings(new[] { "Main", "Extra" }, false).With(catalog, "Main", "0", out off));
            Assert.Empty(off.Selected);
        }

        // The game's check of a hand-edited mods.ini: only with a mod whose rule it enforces.
        [Fact]
        public void The_game_turns_it_off_while_an_enforcing_mod_is_off()
        {
            var catalog = new ModCatalog(new[]
            {
                new ModInfo { Key = "Main", Name = "Main", LockRule = new ModLockRule { Enforced = true } },
                new ModInfo { Key = "Extra", Name = "Extra", OnlyWith = "Main" },
                new ModInfo { Key = "Free", Name = "Free" },
                new ModInfo { Key = "Other", Name = "Other", OnlyWith = "Free" },
            });
            var values = SettingsFormat.Parse(new[] { "Extra=1", "Other=1" });
            Assert.Equal(new[] { "Extra" }, catalog.Enforce(values, false));
            Assert.Equal(new[] { "Other" }, ModSettings.FromValues(values, catalog).Selected);
            var on = SettingsFormat.Parse(new[] { "Main=1", "Extra=1" });
            Assert.Empty(catalog.Enforce(on, false));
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
