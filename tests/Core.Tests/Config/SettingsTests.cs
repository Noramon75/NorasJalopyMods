using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class SettingsTests
    {
        [Fact]
        public void Parses_keys_case_insensitively_and_skips_comments()
        {
            var values = SettingsFormat.Parse(new[] { "# comment", "", " PriceInfo = 1 ", "nowear.tyres=true", "broken line", "=x" });
            Assert.True(SettingsFormat.IsOn(values, "priceinfo"));
            Assert.True(SettingsFormat.IsOn(values, ModKeys.NoWearTyres));
            Assert.False(SettingsFormat.IsOn(values, ModKeys.DoorIcons));
            Assert.Equal(2, values.Count);
        }

        [Fact]
        public void A_renamed_key_is_read_as_its_current_key()
        {
            var values = SettingsFormat.Parse(new[] { "NoDustClouds=1" });
            Assert.True(SettingsFormat.IsOn(values, ModKeys.NoCarParticles));
            Assert.False(values.ContainsKey("NoDustClouds"));
            Assert.Contains(ModKeys.NoCarParticles, ModSettingsOf("NoDustClouds=1").Selected);
        }

        [Fact]
        public void The_current_key_wins_over_a_renamed_one()
        {
            var values = SettingsFormat.Parse(new[] { "NoCarParticles=0", "NoDustClouds=1" });
            Assert.False(SettingsFormat.IsOn(values, ModKeys.NoCarParticles));
        }

        [Theory]
        [InlineData("1", "both")]
        [InlineData("TRUE", "both")]
        [InlineData("0", "game")]
        [InlineData("forwards", "forwards")]
        [InlineData("both", "both")]
        public void Automatic_route_selection_reads_the_old_switch_as_a_setting(string old, string current)
        {
            Assert.Equal(current, SettingsFormat.Get(SettingsFormat.Parse(new[] { "AutoRoute=" + old }), ModKeys.AutoRoute));
            var settings = ModSettingsOf("AutoRoute=" + old);
            Assert.Equal(current, settings.Choice(ModCatalog.Current.Find(ModKeys.AutoRoute)));
            Assert.Contains(ModKeys.AutoRoute + "=" + current, settings.Format(ModCatalog.Current));
        }

        [Theory]
        [InlineData("MotelRoom1A=1", "1a")]
        [InlineData("MotelRoom1A=true", "1a")]
        [InlineData("MotelRoom1A=0", "game")]
        [InlineData("MotelRoom=2b", "2b")]
        [InlineData("MotelRoom1A=1|MotelRoom=2c", "2c")]
        public void Always_room_1A_is_read_as_the_motel_room_choice(string lines, string current)
        {
            string[] file = lines.Split('|');
            Assert.Equal(current, SettingsFormat.Get(SettingsFormat.Parse(file), ModKeys.MotelRoom));
            var settings = ModSettingsOf(file);
            Assert.Equal(current, settings.Choice(ModCatalog.Current.Find(ModKeys.MotelRoom)));
            Assert.DoesNotContain("MotelRoom1A", settings.Format(ModCatalog.Current));
        }

        [Theory]
        [InlineData("FourTyresPerKind=1", "max")]
        [InlineData("FourTyresPerKind=true", "max")]
        [InlineData("FourTyresPerKind=0", "game")]
        [InlineData("ShopTyres=min", "min")]
        [InlineData("FourTyresPerKind=1|ShopTyres=min", "min")]
        public void Four_tyres_per_kind_is_read_as_full_tyre_stock(string lines, string current)
        {
            string[] file = lines.Split('|');
            Assert.Equal(current, SettingsFormat.Get(SettingsFormat.Parse(file), ModKeys.ShopTyres));
            var settings = ModSettingsOf(file);
            Assert.Equal(current, settings.Choice(ModCatalog.Current.Find(ModKeys.ShopTyres)));
            Assert.DoesNotContain("FourTyresPerKind", settings.Format(ModCatalog.Current));
        }

        [Theory]
        [InlineData("HighAcceleration=1", "3")]
        [InlineData("HighAcceleration=TRUE", "3")]
        [InlineData("HighAcceleration=0", "game")]
        [InlineData("HighAcceleration=4.5", "4.5")]
        public void High_acceleration_reads_the_old_switch_as_three_times(string line, string current)
        {
            Assert.Equal(current, SettingsFormat.Get(SettingsFormat.Parse(new[] { line }), ModKeys.HighAcceleration));
            Assert.Equal(current, ModSettingsOf(line).Choice(ModCatalog.Current.Find(ModKeys.HighAcceleration)));
        }

        static ModSettings ModSettingsOf(params string[] lines)
        {
            using var dir = new TempDir();
            string file = dir.Sub("NorasJalopyMods", "mods.ini");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file, lines);
            return ModSettings.Load(file, ModCatalog.Current);
        }

        [Theory]
        [InlineData("0", false)]
        [InlineData("1", true)]
        [InlineData("TRUE", true)]
        [InlineData("yes", false)]
        public void Flag_values(string value, bool on)
        {
            Assert.Equal(on, SettingsFormat.IsOn(SettingsFormat.Parse(new[] { "X=" + value }), "X"));
        }

        [Fact]
        public void Written_settings_list_every_mod_and_load_back()
        {
            using var dir = new TempDir();
            string file = dir.Sub("NorasJalopyMods", "mods.ini");
            var settings = new ModSettings(new[] { ModKeys.PriceInfo, ModKeys.NoDrainWater }, debugMessages: true, moreDetails: true);
            settings.Save(file, ModCatalog.Current);

            var lines = File.ReadAllLines(file);
            Assert.Contains("Version=1", lines);
            Assert.Contains("PriceInfo=1", lines);
            Assert.Contains("NoWear.Tyres=0", lines);
            Assert.Contains("DebugMessages=1", lines);
            Assert.Contains("MoreDetails=1", lines);
            Assert.Equal(ModCatalog.Current.Mods.Count, lines.Count(l => !l.StartsWith("#") && l != "Version=1" && !l.StartsWith("DebugMessages") && !l.StartsWith("MoreDetails") && !l.StartsWith("CheatsActive") && !l.StartsWith("AnyModActive")));
            Assert.True(ModSettings.Load(file, ModCatalog.Current).SameAs(settings));
            Assert.False(ModSettings.Load(file, ModCatalog.Current).SameAs(new ModSettings(settings.Selected, true)));
        }

        [Fact]
        public void Cheats_active_is_written_when_a_cheat_is_on()
        {
            var settings = new ModSettings(new[] { ModKeys.PriceInfo, ModKeys.InfiniteMoney }, false);
            Assert.True(settings.AnyCheat(ModCatalog.Current));
            Assert.Contains("CheatsActive=1", settings.Format(ModCatalog.Current).Split(new[] { "\r\n" }, System.StringSplitOptions.None));
        }

        [Fact]
        public void Any_mod_active_follows_the_mods()
        {
            var on = new ModSettings(new[] { ModKeys.PriceInfo }, false);
            Assert.True(on.AnyModActive(ModCatalog.Current));
            Assert.Contains("AnyModActive=1", on.Format(ModCatalog.Current).Split(new[] { "\r\n" }, System.StringSplitOptions.None));
            // Debug messages alone are a setting, not a mod (the state Reset leaves behind).
            var off = new ModSettings(System.Linq.Enumerable.Empty<string>(), true);
            Assert.False(off.AnyModActive(ModCatalog.Current));
            Assert.Contains("AnyModActive=0", off.Format(ModCatalog.Current).Split(new[] { "\r\n" }, System.StringSplitOptions.None));
        }

        [Fact]
        public void Cheats_active_is_off_without_a_cheat()
        {
            var settings = new ModSettings(new[] { ModKeys.PriceInfo }, true);
            Assert.False(settings.AnyCheat(ModCatalog.Current));
            Assert.Contains("CheatsActive=0", settings.Format(ModCatalog.Current).Split(new[] { "\r\n" }, System.StringSplitOptions.None));
        }

        [Fact]
        public void A_cheat_with_options_at_the_game_default_counts_as_off()
        {
            var atDefault = new ModSettings(new[] { ModKeys.PriceInfo }, false,
                new Dictionary<string, string> { [ModKeys.MotelGuestMoney] = "game", [ModKeys.ScrapyardParts] = "game" });
            Assert.False(atDefault.AnyCheat(ModCatalog.Current));
            var changed = new ModSettings(new string[0], false, new Dictionary<string, string> { [ModKeys.ScrapyardParts] = "all" });
            Assert.True(changed.AnyCheat(ModCatalog.Current));
        }

        [Fact]
        public void Cheats_active_follows_the_tab_of_the_catalog()
        {
            var catalog = new ModCatalog(new[]
            {
                new ModInfo { Key = "Qol", Name = "Qol", Tab = ModTab.QualityOfLife },
                new ModInfo { Key = "Cheat", Name = "Cheat", Tab = ModTab.Cheats, Options = { new ModOption("game", "Game"), new ModOption("x", "X") } },
            });
            Assert.False(new ModSettings(new[] { "Qol" }, false).AnyCheat(catalog));
            Assert.False(new ModSettings(new string[0], false, new Dictionary<string, string> { ["Cheat"] = "game" }).AnyCheat(catalog));
            Assert.True(new ModSettings(new string[0], false, new Dictionary<string, string> { ["Cheat"] = "x" }).AnyCheat(catalog));
        }

        static ModCatalog WithOptions() => new ModCatalog(new[]
        {
            new ModInfo { Key = "Flag", Name = "Flag" },
            new ModInfo
            {
                Key = "Weather", Name = "Weather",
                Options = { new ModOption("default", "Game default"), new ModOption("sun", "Always sun"), new ModOption("heavyrain", "Always heavy rain") },
            },
        });

        [Fact]
        public void Options_are_written_by_value_and_count_as_selected()
        {
            using var dir = new TempDir();
            string file = dir.Sub("mods.ini");
            var catalog = WithOptions();
            var settings = new ModSettings(new[] { "Flag" }, false, new Dictionary<string, string> { ["Weather"] = "sun" });
            Assert.Contains("Weather", settings.Selected);
            settings.Save(file, catalog);
            Assert.Contains("Weather=sun", File.ReadAllLines(file));

            var loaded = ModSettings.Load(file, catalog);
            Assert.True(loaded.SameAs(settings));
            Assert.Equal("sun", loaded.Choice(catalog.Find("Weather")));
        }

        [Theory]
        [InlineData("Weather=default")]
        [InlineData("Weather=snow")]
        [InlineData("Weather=1")]
        public void Default_or_unknown_option_values_mean_off(string line)
        {
            using var dir = new TempDir();
            string file = dir.Sub("mods.ini");
            File.WriteAllLines(file, new[] { line });
            var catalog = WithOptions();
            var loaded = ModSettings.Load(file, catalog);
            Assert.False(loaded.AnyMod);
            Assert.Equal("default", loaded.Choice(catalog.Find("Weather")));
            Assert.False(loaded.SameAs(new ModSettings(new string[0], false, new Dictionary<string, string> { ["Weather"] = "sun" })));
        }

        [Fact]
        public void Missing_file_means_all_off()
        {
            using var dir = new TempDir();
            var s = ModSettings.Load(dir.Sub("mods.ini"), ModCatalog.Current);
            Assert.False(s.AnyMod);
            Assert.False(s.DebugMessages);
        }

        [Fact]
        public void A_key_of_a_removed_mod_loads_and_is_dropped_on_the_next_write()
        {
            using var dir = new TempDir();
            string file = dir.Sub("mods.ini");
            File.WriteAllLines(file, new[] { "MirrorPosition=1", "OpenDoors=1" });
            var s = ModSettings.Load(file, ModCatalog.Current);
            Assert.Equal(new[] { ModKeys.OpenDoors }, s.Selected.ToArray());
            s.Save(file, ModCatalog.Current);
            var lines = File.ReadAllLines(file);
            Assert.DoesNotContain(lines, l => l.StartsWith("MirrorPosition"));
            Assert.Contains("OpenDoors=1", lines);
        }

        [Fact]
        public void Unknown_keys_in_the_file_are_ignored()
        {
            using var dir = new TempDir();
            string file = dir.Sub("mods.ini");
            File.WriteAllLines(file, new[] { "SomethingElse=1", "OpenDoors=1" });
            var s = ModSettings.Load(file, ModCatalog.Current);
            Assert.Equal(new[] { ModKeys.OpenDoors }, s.Selected.ToArray());
        }

        [Fact]
        public void App_settings_keep_the_game_path()
        {
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Path);
            Assert.Null(AppSettings.LoadGamePath(paths));
            AppSettings.SaveGamePath(paths, @"D:\Games\Jalopy");
            Assert.Equal(@"D:\Games\Jalopy", AppSettings.LoadGamePath(paths));
        }

        [Fact]
        public void Backup_folders_differ_per_game_folder()
        {
            Assert.Equal(AppPaths.FolderId("/games/Jalopy"), AppPaths.FolderId("/games/Jalopy/"));
            Assert.Equal(AppPaths.FolderId("/games/Jalopy"), AppPaths.FolderId("/GAMES/jalopy"));
            Assert.NotEqual(AppPaths.FolderId("/games/Jalopy"), AppPaths.FolderId("/other/Jalopy"));
        }
    }
}
