using System.Collections.Generic;
using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    // The files below the settings folder: the game's log files as the app lists and deletes them,
    // and the mod selection of the release and the debug console build.
    public class AppPathsTests
    {
        [Fact]
        public void Log_files_are_listed_and_deleted_but_nothing_else()
        {
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            Directory.CreateDirectory(paths.LogDir);
            File.WriteAllText(Path.Combine(paths.LogDir, "game-2026-11-28_101500.log"), "a");
            File.WriteAllText(Path.Combine(paths.LogDir, "game-2026-11-28_111500.log"), "b");
            File.WriteAllText(Path.Combine(paths.LogDir, "notes.txt"), "keep");

            Assert.Equal(2, paths.LogFiles().Length);
            Assert.Equal(2, paths.DeleteLogFiles());
            Assert.Empty(paths.LogFiles());
            Assert.True(File.Exists(Path.Combine(paths.LogDir, "notes.txt")));
        }

        [Fact]
        public void Without_a_log_folder_there_is_nothing_to_delete()
        {
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            Assert.Empty(paths.LogFiles());
            Assert.Equal(0, paths.DeleteLogFiles());
        }

        [Fact]
        public void An_open_log_file_is_left_alone()
        {
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            Directory.CreateDirectory(paths.LogDir);
            string open = Path.Combine(paths.LogDir, "game-open.log");
            using (new FileStream(open, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                int deleted = paths.DeleteLogFiles();
                // Windows refuses to delete an open file; other systems allow it.
                Assert.True(deleted == 0 ? File.Exists(open) : !File.Exists(open));
            }
        }

        static readonly KeyValuePair<string, string>[] Folders =
        {
            new("APPDATA", @"C:\Users\Test\AppData\Roaming"),
            new("LOCALAPPDATA", @"C:\Users\Test\AppData\Local"),
            new("USERPROFILE", @"C:\Users\Test\"),
        };

        [Theory]
        [InlineData(@"C:\Users\Test\AppData\Roaming\NorasJalopyMods", @"%APPDATA%\NorasJalopyMods")]
        [InlineData(@"c:\users\test\appdata\roaming\NorasJalopyMods", @"%APPDATA%\NorasJalopyMods")]
        [InlineData(@"C:\Users\Test\AppData\LocalLow\MinskWorks\Jalopy", @"%USERPROFILE%\AppData\LocalLow\MinskWorks\Jalopy")]
        [InlineData(@"C:\Users\Test\AppData\Local", "%LOCALAPPDATA%")]
        [InlineData(@"C:\Users\Tester\Games", @"C:\Users\Tester\Games")]
        [InlineData(@"D:\SteamLibrary\steamapps\common\Jalopy", @"D:\SteamLibrary\steamapps\common\Jalopy")]
        public void Shown_paths_use_the_shortest_user_folder_variable(string path, string shown)
        {
            Assert.Equal(shown, AppPaths.Short(path, Folders));
        }

        [Fact]
        public void The_debug_console_build_keeps_its_selection_in_mod_debug_ini()
        {
            using var dir = new TempDir();
            Assert.Equal("mods.ini", System.IO.Path.GetFileName(new AppPaths(dir.Path).ModSettingsFile));
            var debug = new AppPaths(dir.Path, true);
            Assert.Equal("mod-debug.ini", System.IO.Path.GetFileName(debug.ModSettingsFile));
            Assert.Equal(new AppPaths(dir.Path).KeyBindingsFile, debug.KeyBindingsFile);
        }
    }
}
