using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    public class GameFolderTests
    {
        [Fact]
        public void Normalize_accepts_the_game_folder_and_its_subfolders()
        {
            using var dir = new TempDir();
            string game = dir.MakeGame(new byte[] { 1, 2, 3 });
            Assert.Equal(game, GameFolder.Normalize(game));
            Assert.Equal(game, GameFolder.Normalize(game + Path.DirectorySeparatorChar));
            Assert.Equal(game, GameFolder.Normalize(Path.Combine(game, "Jalopy_Data")));
            Assert.Equal(game, GameFolder.Normalize(Path.Combine(game, "Jalopy_Data", "Managed")));
            Assert.Equal(game, GameFolder.Normalize(Path.Combine(game, "Jalopy.exe")));
            Assert.Null(GameFolder.Normalize(dir.Path));
            Assert.Null(GameFolder.Normalize(""));
        }

        [Fact]
        public void Unknown_dll_without_original_is_unsupported()
        {
            using var dir = new TempDir();
            string game = dir.MakeGame(new byte[] { 1, 2, 3 });
            var g = GameFolder.Inspect(game, new AppPaths(dir.Sub("appdata")));
            Assert.Equal(DllState.Unsupported, g.State);
            Assert.Null(g.OriginalSource);
        }

        [Fact]
        public void Steam_libraries_and_build_info_are_found()
        {
            using var dir = new TempDir();
            string steam = dir.Sub("Steam");
            string library = dir.Path;   // MakeGame puts the game in <dir>/steamapps/common/Jalopy
            string game = dir.MakeGame(new byte[] { 1 });
            Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
            File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"),
                "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"" + steam.Replace("\\", "\\\\") + "\"\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"" + library.Replace("\\", "\\\\") + "\"\n\t}\n}\n");
            File.WriteAllText(Path.Combine(library, "steamapps", "appmanifest_446020.acf"),
                "\"AppState\"\n{\n\t\"appid\"\t\t\"446020\"\n\t\"buildid\"\t\t\"3760563\"\n\t\"UserConfig\"\n\t{\n\t\t\"BetaKey\"\t\t\"original_jalopy\"\n\t}\n}\n");

            Assert.Equal(new[] { game }, SteamLocator.FindJalopy(new[] { steam, null }));
            Assert.Equal("Steam 1.0, build 3760563, branch original_jalopy", SteamLocator.BuildInfo(game));
            Assert.Empty(SteamLocator.FindJalopy(new[] { dir.Sub("nothing") }));
        }

        [Fact]
        public void Gog_build_info_comes_from_the_info_file_in_the_game_folder()
        {
            using var dir = new TempDir();
            string game = dir.Sub("Jalopy");
            Directory.CreateDirectory(game);
            Assert.Null(GogInfo.BuildInfo(game));
            File.WriteAllText(Path.Combine(game, "goggame-1268302405.info"), "{\n    \"buildId\": \"52411319887024697\",\n    \"gameId\": \"1268302405\"\n}\n");
            Assert.Equal("GOG 1.104, build 52411319887024697", GogInfo.BuildInfo(game));
            File.WriteAllText(Path.Combine(game, "goggame-1268302405.info"), "{ }");
            Assert.Equal("GOG", GogInfo.BuildInfo(game));
        }

        [Theory]
        [InlineData("51584900223857389", "GOG 1.09 (= 1.0), build 51584900223857389")]
        [InlineData("52411319887024697", "GOG 1.104, build 52411319887024697")]
        [InlineData("1", "GOG build 1")]
        public void Gog_builds_name_their_version(string build, string expected) => Assert.Equal(expected, StoreBuilds.GogText(build));

        [Theory]
        [InlineData("3960062", "public", "Steam 1.105, build 3960062, branch public")]
        [InlineData("3960062", "original_jalopy", "Steam 1.0, build 3960062, branch original_jalopy")]
        [InlineData("1", "public", "Steam build 1, branch public")]
        public void Steam_builds_name_their_version(string build, string branch, string expected) => Assert.Equal(expected, StoreBuilds.SteamText(build, branch));
    }
}
