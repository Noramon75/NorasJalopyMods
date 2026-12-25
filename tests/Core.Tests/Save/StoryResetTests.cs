using System;
using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    // Reset story: removes the save entry "story finished" and keeps a backup; the rest of the save
    // stays as it is.
    public class StoryResetTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 29, 14, 5, 9);

        // routeLevel 1 (Dresden) as the game writes it (a real save's bytes).
        static readonly byte[] Dresden = { 0x7E, 0x00, 0x0A, 0x00, 0x00, 0x00, 0xFF, 0x56, 0x08, 0xA8, 0xE2, 0x01, 0x00, 0x00, 0x00, 0x7B };

        [Fact]
        public void A_finished_story_is_reset_and_the_save_put_at_home_with_a_backup()
        {
            using var dir = new TempDir();
            string saves = dir.Sub("saves"), backups = dir.Sub("backups");
            Directory.CreateDirectory(saves);
            File.WriteAllBytes(Path.Combine(saves, StoryReset.Entry), new byte[] { 0x7E, 1, 2 });
            File.WriteAllBytes(Path.Combine(saves, StoryReset.RouteLevel), Dresden);
            File.WriteAllBytes(Path.Combine(saves, StoryReset.TownLayout), new byte[] { 9 });
            File.WriteAllBytes(Path.Combine(saves, "stampSave5"), new byte[] { 3 });
            File.WriteAllBytes(Path.Combine(saves, "uncleTutorialCompleted"), new byte[] { 4 });
            File.WriteAllBytes(Path.Combine(saves, FixUncleStoryRules.Key), Dresden);

            Assert.Equal(StoryReset.Result.Reset, StoryReset.Run(saves, backups, Now));

            // The uncle's town of Fix: Uncle's story skipped by leaving him goes too.
            Assert.False(File.Exists(Path.Combine(saves, FixUncleStoryRules.Key)));

            Assert.False(File.Exists(Path.Combine(saves, StoryReset.Entry)));
            Assert.False(File.Exists(Path.Combine(saves, StoryReset.TownLayout)));
            byte[] home = (byte[])Dresden.Clone();
            home[11] = 0;
            Assert.Equal(home, File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
            Assert.True(File.Exists(Path.Combine(saves, "stampSave5")));
            Assert.True(File.Exists(Path.Combine(saves, "uncleTutorialCompleted")));
            string backup = Path.Combine(backups, "2026-11-29_140509");
            Assert.Equal(new byte[] { 0x7E, 1, 2 }, File.ReadAllBytes(Path.Combine(backup, StoryReset.Entry)));
            Assert.Equal(Dresden, File.ReadAllBytes(Path.Combine(backup, StoryReset.RouteLevel)));
            Assert.Equal(new byte[] { 9 }, File.ReadAllBytes(Path.Combine(backup, StoryReset.TownLayout)));
        }

        [Theory]
        [InlineData(null, 1)]   // finished before the vignettes counted
        [InlineData(4, 4)]
        public void The_vignettes_count_of_the_story_stays(int? before, int after)
        {
            using var dir = new TempDir();
            string saves = dir.Sub("saves");
            Directory.CreateDirectory(saves);
            SaveGame save = SaveGame.Load(saves);
            save.Set(StoryReset.Entry, Es2Record.Create("", true));
            if (before.HasValue) { save.Set(AutoStoryVignettesRules.Keys[0], Es2Record.Create("", before.Value)); }

            StoryReset.Apply(save);

            Assert.False(save.FileExists(StoryReset.Entry));
            Assert.Equal(after, save.Get(AutoStoryVignettesRules.Keys[0]).AsInt());
        }

        [Fact]
        public void An_unknown_route_level_file_stays_and_so_does_the_town()
        {
            using var dir = new TempDir();
            string saves = dir.Sub("saves"), backups = dir.Sub("backups");
            Directory.CreateDirectory(saves);
            File.WriteAllBytes(Path.Combine(saves, StoryReset.Entry), new byte[] { 0x7E });
            byte[] odd = { 0x7E, 0x00, 0x0A, 0x00, 0x00, 0x00, 0xFF, 0x11, 0x22, 0x33, 0x44, 0x01, 0x00, 0x00, 0x00, 0x7B };
            File.WriteAllBytes(Path.Combine(saves, StoryReset.RouteLevel), odd);
            File.WriteAllBytes(Path.Combine(saves, StoryReset.TownLayout), new byte[] { 9 });

            Assert.Equal(StoryReset.Result.ResetNotHome, StoryReset.Run(saves, backups, Now));

            Assert.False(File.Exists(Path.Combine(saves, StoryReset.Entry)));
            Assert.Equal(odd, File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
            Assert.True(File.Exists(Path.Combine(saves, StoryReset.TownLayout)));
        }

        [Fact]
        public void A_save_without_a_finished_story_is_left_alone()
        {
            using var dir = new TempDir();
            string saves = dir.Sub("saves"), backups = dir.Sub("backups");
            Directory.CreateDirectory(saves);
            File.WriteAllBytes(Path.Combine(saves, "moneyAmount"), new byte[] { 1 });

            Assert.Equal(StoryReset.Result.NotFinished, StoryReset.Run(saves, backups, Now));
            Assert.True(File.Exists(Path.Combine(saves, "moneyAmount")));
            Assert.False(Directory.Exists(backups));
        }
    }
}
