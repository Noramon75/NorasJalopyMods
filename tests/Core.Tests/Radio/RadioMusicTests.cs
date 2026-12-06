using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    public class RadioMusicTests
    {
        static RadioSource.Result Result(int tracks)
        {
            var r = new RadioSource.Result();
            for (int i = 0; i < tracks; i++) { r.Tracks.Add("t" + i + ".mp3"); }
            return r;
        }

        [Fact]
        public void Summary_of_one_track_is_singular()
        {
            Assert.Equal("1 track.", RadioMusic.Summary(Result(1)));
        }

        [Fact]
        public void Summary_of_no_tracks_is_plural()
        {
            Assert.Equal("0 tracks.", RadioMusic.Summary(Result(0)));
        }

        [Fact]
        public void Summary_lists_what_was_left_out()
        {
            var r = Result(3);
            r.Unsupported[".flac"] = 1;
            r.Unsupported[".m4a"] = 1;
            r.Unsupported[".mpc"] = 10;
            r.Missing = 3;
            Assert.Equal("3 tracks. Left out: 12 incompatible or no music files, 3 missing.", RadioMusic.Summary(r));
            Assert.Equal(".flac 1, .m4a 1, .mpc 10", RadioMusic.FormatsLeftOut(r));
        }

        [Fact]
        public void Summary_of_one_file_left_out_is_singular()
        {
            var r = Result(2);
            r.Unsupported[".jpg"] = 1;
            Assert.Equal("2 tracks. Left out: 1 incompatible or no music file.", RadioMusic.Summary(r));
        }

        [Fact]
        public void Summary_names_unreadable_folders()
        {
            var r = Result(2);
            r.UnreadableFolders = 1;
            Assert.Equal("2 tracks. Left out: 1 folder not readable.", RadioMusic.Summary(r));
            r.UnreadableFolders = 2;
            Assert.Equal("2 tracks. Left out: 2 folders not readable.", RadioMusic.Summary(r));
        }

        [Fact]
        public void Saving_the_source_keeps_the_game_path_and_vice_versa()
        {
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            AppSettings.SaveGamePath(paths, "/games/jalopy");
            RadioMusic.SaveSource(paths, "/music/list.m3u");
            Assert.Equal("/games/jalopy", AppSettings.LoadGamePath(paths));
            Assert.Equal("/music/list.m3u", RadioMusic.LoadSource(paths));
            AppSettings.SaveGamePath(paths, "/other");
            Assert.Equal("/music/list.m3u", RadioMusic.LoadSource(paths));
            Assert.Equal("/other", AppSettings.LoadGamePath(paths));
        }

        [Fact]
        public void Clearing_the_source_leaves_the_game_path()
        {
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            AppSettings.SaveGamePath(paths, "/games/jalopy");
            RadioMusic.SaveSource(paths, "/music");
            RadioMusic.SaveSource(paths, null);
            Assert.Null(RadioMusic.LoadSource(paths));
            Assert.Equal("/games/jalopy", AppSettings.LoadGamePath(paths));
        }

        [Fact]
        public void Without_a_settings_file_nothing_is_loaded()
        {
            using var dir = new TempDir();
            Assert.Null(RadioMusic.LoadSource(new AppPaths(dir.Sub("none"))));
        }
    }
}
