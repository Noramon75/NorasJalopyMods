using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // Mods set in the app only (ModInfo.AppOnly): Radio plays your own music.
    public class AppOnlyTests
    {
        [Fact]
        public void The_in_game_view_leaves_app_only_mods_out()
        {
            var appOnly = new ModInfo { Key = "A", Name = "App", Tab = ModTab.Sound, Category = "Radio", AppOnly = true };
            var normal = new ModInfo { Key = "N", Name = "Normal", Tab = ModTab.Sound, Category = "Radio" };
            var catalog = new ModCatalog(new[] { appOnly, normal });
            Assert.Equal(new[] { "App", "Normal" }, new ModView(catalog).Tabs.Single().Categories.Single().Mods.Select(m => m.Name));
            Assert.Equal(new[] { "Normal" }, new ModView(catalog, true).Tabs.Single().Categories.Single().Mods.Select(m => m.Name));
        }

        [Fact]
        public void A_tab_with_only_app_only_mods_is_left_out_in_game()
        {
            var catalog = new ModCatalog(new[] { new ModInfo { Key = "A", Name = "App", Tab = ModTab.Sound, Category = "X", AppOnly = true } });
            Assert.Empty(new ModView(catalog, true).Tabs);
        }

        [Fact]
        public void Own_radio_music_is_a_three_way_switch_with_a_music_source_set_in_the_app_only()
        {
            var music = ModCatalog.Current.Find(ModKeys.RadioMusic);
            Assert.True(music.ThreeWay);
            Assert.True(music.AppOnly);
            Assert.True(music.MusicSource);
            Assert.Equal(new[] { "game", "shuffle", "list" }, music.Options.Select(o => o.Value));
        }

        [Fact]
        public void The_sound_tab_shows_own_radio_music_and_uncle_knows_it_all_without_select_all()
        {
            var radio = new ModView(ModCatalog.Current).Tabs.Single(t => t.Tab == ModTab.Sound).Categories.Single(c => c.Name == "Radio");
            Assert.Equal(new[] { "Radio plays your own music", "Uncle knows it all" }, radio.Mods.Select(m => m.Name));
            Assert.Empty(radio.SelectAllKeys);
        }

        [Fact]
        public void The_in_game_view_shows_only_uncle_knows_it_all_under_radio()
        {
            var view = new ModView(ModCatalog.Current, true);
            var radio = view.Tabs.Single(t => t.Tab == ModTab.Sound).Categories.Single(c => c.Name == "Radio");
            Assert.Equal(new[] { "Uncle knows it all" }, radio.Mods.Select(m => m.Name));
        }
    }
}
