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
            var settings = new ModSettings(new[] { ModKeys.PriceInfo, ModKeys.NoWearWater }, debugMessages: true);
            settings.Save(file, ModCatalog.Current);

            var lines = File.ReadAllLines(file);
            Assert.Contains("Version=1", lines);
            Assert.Contains("PriceInfo=1", lines);
            Assert.Contains("NoWear.Tyres=0", lines);
            Assert.Contains("DebugMessages=1", lines);
            Assert.Equal(ModCatalog.Current.Mods.Count, lines.Count(l => !l.StartsWith("#") && l != "Version=1" && !l.StartsWith("DebugMessages")));
            Assert.True(ModSettings.Load(file, ModCatalog.Current).SameAs(settings));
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
