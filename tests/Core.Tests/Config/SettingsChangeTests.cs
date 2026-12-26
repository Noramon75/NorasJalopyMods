using System;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // ModSettings.With: one mod changed while the game runs (Settings.Apply), under the app's rules.
    public class SettingsChangeTests
    {
        static readonly ModCatalog Catalog = ModCatalog.Current;

        static ModSettings Of(params string[] lines) => ModSettings.FromValues(SettingsFormat.Parse(lines), Catalog);

        static ModSettings Changed(ModSettings settings, string key, string value)
        {
            Assert.Null(settings.With(Catalog, key, value, out var result));
            return result;
        }

        [Theory]
        [InlineData("1", true)]
        [InlineData("on", true)]
        [InlineData("TRUE", true)]
        [InlineData("0", false)]
        [InlineData("off", false)]
        public void Switches_an_on_off_mod(string value, bool on)
        {
            var start = on ? Of() : Of(ModKeys.DoorIcons + "=1");
            Assert.Equal(on, Changed(start, ModKeys.DoorIcons, value).Selected.Contains(ModKeys.DoorIcons));
        }

        [Fact]
        public void Sets_an_option_by_value_and_off_by_the_first_option()
        {
            var seated = Changed(Of(), ModKeys.LaikaDriver, "Seated");
            Assert.Equal("seated", seated.Choice(Catalog.Find(ModKeys.LaikaDriver)));
            var off = Changed(seated, ModKeys.LaikaDriver, "off");
            Assert.False(off.IsActive(Catalog.Find(ModKeys.LaikaDriver)));
            Assert.Equal("7", Changed(Of(), ModKeys.FixedTime, "7").Choice(Catalog.Find(ModKeys.FixedTime)));
        }

        [Theory]
        [InlineData("PriceInfo", "2")]
        [InlineData("LaikaDriver", "fast")]
        [InlineData("NoSuchMod", "1")]
        public void Refuses_unknown_mods_and_values(string key, string value)
        {
            Assert.NotNull(Of().With(Catalog, key, value, out var result));
            Assert.Null(result);
        }

        [Fact]
        public void Refuses_a_conflict_in_both_directions()
        {
            var slope = Of(ModKeys.SlopeAssist + "=1");
            Assert.Equal("Acceleration boosted already gives the car more power uphill too.", slope.With(Catalog, ModKeys.HighAcceleration, "3", out _));
            Assert.NotNull(Of(ModKeys.HighAcceleration + "=1").With(Catalog, ModKeys.SlopeAssist, "1", out _));
        }

        [Fact]
        public void Refuses_to_exclude_the_last_weather()
        {
            var three = Of(ModKeys.WeatherNoSun + "=1", ModKeys.WeatherNoLightRain + "=1", ModKeys.WeatherNoHeavyRain + "=1");
            Assert.Equal("at least one weather has to stay possible.", three.With(Catalog, ModKeys.WeatherNoFog, "1", out _));
        }

        [Fact]
        public void Switches_requirements_on_and_keeps_them_on()
        {
            var wrecks = Changed(Of(), ModKeys.WreckParts, "1");
            Assert.Contains(ModKeys.WreckBootFix, wrecks.Selected);
            Assert.StartsWith("required by ", wrecks.With(Catalog, ModKeys.WreckBootFix, "0", out _));
            Assert.DoesNotContain(ModKeys.WreckParts, Changed(wrecks, ModKeys.WreckParts, "0").Selected);
        }

        [Fact]
        public void Writes_the_same_file_as_the_app_for_the_same_selection()
        {
            var app = new ModSettings(new[] { ModKeys.DoorIcons, ModKeys.NoWearTyres }, true, new System.Collections.Generic.Dictionary<string, string> { [ModKeys.LaikaDriver] = "seated" });
            var game = Changed(Changed(Changed(Of(ModKeys.DebugMessages + "=1"), ModKeys.DoorIcons, "1"), ModKeys.NoWearTyres, "on"), ModKeys.LaikaDriver, "seated");
            Assert.Equal(app.Format(Catalog), game.Format(Catalog));
        }

        [Fact]
        public void A_fix_switches_every_fix_but_not_pre_compile()
        {
            var catalog = ModCatalog.Current;
            Assert.DoesNotContain(ModKeys.PreCompile, catalog.FixKeys);
            Assert.Contains(ModKeys.OdometerFix, catalog.FixKeys);
            var none = new ModSettings(new string[0], false);
            ModSettings on;
            Assert.Null(none.With(catalog, ModKeys.OdometerFix, "1", out on));
            Assert.Subset(on.Selected, new System.Collections.Generic.HashSet<string>(catalog.FixKeys));
            Assert.Equal(catalog.FixKeys.Count, on.Selected.Count);
            ModSettings off;
            Assert.Null(on.With(catalog, ModKeys.TyreSaveFix, "0", out off));
            Assert.Empty(off.Selected);
            ModSettings pre;
            Assert.Null(none.With(catalog, ModKeys.PreCompile, "1", out pre));
            Assert.Equal(new[] { ModKeys.PreCompile }, pre.Selected);
        }

        [Fact]
        public void A_mod_that_requires_a_fix_switches_all_fixes_on_and_keeps_them_on()
        {
            var catalog = ModCatalog.Current;
            var requiring = catalog.Mods.First(m => m.Requires.Any(catalog.IsBundledFix));
            ModSettings on;
            Assert.Null(new ModSettings(new string[0], false).With(catalog, requiring.Key, "1", out on));
            Assert.True(catalog.FixKeys.All(on.Selected.Contains));
            ModSettings off;
            Assert.NotNull(on.With(catalog, catalog.FixKeys[0], "0", out off));
        }

        [Fact]
        public void Only_some_fixes_on_in_the_file_counts_as_all_on()
        {
            var catalog = ModCatalog.Current;
            var values = SettingsFormat.Parse(new[] { ModKeys.OdometerFix + "=1", ModKeys.PreCompile + "=0" });
            var settings = ModSettings.FromValues(values, catalog);
            Assert.True(catalog.FixKeys.All(settings.Selected.Contains));
            Assert.DoesNotContain(ModKeys.PreCompile, settings.Selected);
            Assert.Empty(ModSettings.FromValues(SettingsFormat.Parse(new[] { ModKeys.PreCompile + "=1" }), catalog).Selected.Intersect(catalog.FixKeys));
        }

        [Fact]
        public void Keeps_the_debug_switches_and_reads_renamed_keys()
        {
            var changed = Changed(Of("NoDustClouds=1", ModKeys.DebugMessages + "=1", ModKeys.MoreDetails + "=1"), ModKeys.DoorIcons, "1");
            Assert.True(changed.DebugMessages);
            Assert.True(changed.MoreDetails);
            Assert.Contains(ModKeys.NoCarParticles, changed.Selected);
            Assert.DoesNotContain("NoDustClouds", changed.Format(Catalog));
        }
    }
}
