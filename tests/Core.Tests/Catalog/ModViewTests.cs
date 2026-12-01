using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class ModViewTests
    {
        [Fact]
        public void Shows_every_mod_once_in_tab_order()
        {
            var view = new ModView(ModCatalog.Current);
            var shown = view.Tabs.SelectMany(t => t.Categories).SelectMany(c => c.Mods).Select(m => m.Key).ToList();
            Assert.Equal(ModCatalog.Current.Mods.Count, shown.Count);
            Assert.Equal(ModCatalog.Current.Mods.Select(m => m.Key).OrderBy(k => k), shown.OrderBy(k => k));
            Assert.Equal(new[] { ModTab.QualityOfLife, ModTab.Cheats, ModTab.Graphics }, view.Tabs.Select(t => t.Tab));
        }

        [Fact]
        public void Weather_has_its_note_and_no_select_all()
        {
            var weather = new ModView(ModCatalog.Current).Tabs.SelectMany(t => t.Categories).Single(c => c.Name == "Weather");
            Assert.NotNull(weather.Note);
            Assert.Empty(weather.SelectAllKeys);
        }

        [Fact]
        public void Select_all_takes_on_off_mods_and_three_way_mods_with_an_on_position()
        {
            var parts = new ModView(ModCatalog.Current).Tabs.SelectMany(t => t.Categories).Single(c => c.Mods.Any(m => m.Key == ModKeys.ScrapyardParts));
            Assert.Contains(ModKeys.ScrapyardParts, parts.SelectAllKeys);
            Assert.Contains(ModKeys.WreckParts, parts.SelectAllKeys);
        }
    }
}
