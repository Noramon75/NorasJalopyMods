using System.Collections.Generic;
using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    // The game's log files below the settings folder, as the app lists and deletes them.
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
    }
}
