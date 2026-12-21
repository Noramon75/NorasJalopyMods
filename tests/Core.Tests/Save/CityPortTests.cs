using System;
using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    // Port to city: writes routeLevel, deletes the town layout, keeps a full backup; combined with Reset
    // story the reset runs first and the chosen town wins.
    public class CityPortTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 29, 14, 5, 9);
        const string BackupName = "2026-11-29_140509";

        // routeLevel as the game writes it (an Easy Save 2 Int32 record).
        static byte[] Level(int level) => new byte[] { 0x7E, 0x00, 0x0A, 0x00, 0x00, 0x00, 0xFF, 0x56, 0x08, 0xA8, 0xE2, (byte)level, 0x00, 0x00, 0x00, 0x7B };
        // A Boolean record holding true, as the game writes uncleTutorialCompleted.
        static readonly byte[] True = { 0x7E, 0x00, 0x07, 0x00, 0x00, 0x00, 0xFF, 0x9C, 0x7C, 0x4D, 0xAD, 0x01, 0x7B };

        static string Saves(TempDir dir, int level)
        {
            string saves = dir.Sub("saves");
            Directory.CreateDirectory(saves);
            File.WriteAllBytes(Path.Combine(saves, CityPort.TutorialEntry), True);
            File.WriteAllBytes(Path.Combine(saves, StoryReset.RouteLevel), Level(level));
            File.WriteAllBytes(Path.Combine(saves, StoryReset.TownLayout), new byte[] { 9 });
            File.WriteAllBytes(Path.Combine(saves, "daysPassed"), new byte[] { 7 });
            return saves;
        }

        [Fact]
        public void The_towns_follow_the_route_levels()
        {
            Assert.Equal(new[] { "Berlin (home)", "Dresden", "Sturovo", "Letenye", "Dubrovnik", "Malko Tarnovo", "Istanbul" }, CityPort.Towns);
        }

        [Theory]
        [InlineData(0, 5)]
        [InlineData(1, 0)]
        [InlineData(4, 6)]
        [InlineData(6, 0)]
        public void A_port_writes_the_route_level_and_drops_the_town_layout_with_a_backup(int from, int to)
        {
            using var dir = new TempDir();
            string saves = Saves(dir, from), backups = dir.Sub("backups");

            Assert.Equal(CityPort.Result.Ported, CityPort.Run(saves, backups, Now, to));

            Assert.Equal(Level(to), File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
            Assert.False(File.Exists(Path.Combine(saves, StoryReset.TownLayout)));
            Assert.Equal(True, File.ReadAllBytes(Path.Combine(saves, CityPort.TutorialEntry)));
            Assert.Equal(new byte[] { 7 }, File.ReadAllBytes(Path.Combine(saves, "daysPassed")));
            string backup = Path.Combine(backups, BackupName);
            Assert.Equal(Level(from), File.ReadAllBytes(Path.Combine(backup, StoryReset.RouteLevel)));
            Assert.Equal(new byte[] { 9 }, File.ReadAllBytes(Path.Combine(backup, StoryReset.TownLayout)));
            // A full copy of the save folder (four files) with its manifest.
            Assert.True(SaveBackup.Verify(backup));
            Assert.Equal(5, Directory.GetFiles(backup).Length);
        }

        [Fact]
        public void A_port_leaves_the_uncle_in_his_town()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 3), backups = dir.Sub("backups");
            File.WriteAllBytes(Path.Combine(saves, FixUncleStoryRules.Key), Level(2));

            Assert.Equal(CityPort.Result.Ported, CityPort.Run(saves, backups, Now, 5));

            Assert.Equal(Level(2), File.ReadAllBytes(Path.Combine(saves, FixUncleStoryRules.Key)));
        }

        [Fact]
        public void A_save_without_the_uncles_town_gets_the_town_left()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 3), backups = dir.Sub("backups");

            Assert.Equal(CityPort.Result.Ported, CityPort.Run(saves, backups, Now, 5));

            Assert.Equal(Level(3), File.ReadAllBytes(Path.Combine(saves, FixUncleStoryRules.Key)));
        }

        [Fact]
        public void A_port_keeps_a_finished_story()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 0), backups = dir.Sub("backups");
            File.WriteAllBytes(Path.Combine(saves, StoryReset.Entry), new byte[] { 0x7E, 1 });

            Assert.Equal(CityPort.Result.Ported, CityPort.Run(saves, backups, Now, 3));

            Assert.True(File.Exists(Path.Combine(saves, StoryReset.Entry)));
        }

        [Fact]
        public void Without_the_tutorial_done_nothing_changes()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 0), backups = dir.Sub("backups");
            byte[] notDone = (byte[])True.Clone();
            notDone[11] = 0;
            File.WriteAllBytes(Path.Combine(saves, CityPort.TutorialEntry), notDone);

            Assert.Equal(CityPort.Result.TutorialNotDone, CityPort.Run(saves, backups, Now, 2));
            File.Delete(Path.Combine(saves, CityPort.TutorialEntry));
            Assert.Equal(CityPort.Result.TutorialNotDone, CityPort.Run(saves, backups, Now, 2));

            Assert.Equal(Level(0), File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
            Assert.True(File.Exists(Path.Combine(saves, StoryReset.TownLayout)));
            Assert.False(Directory.Exists(backups));
        }

        [Fact]
        public void A_missing_or_unknown_route_level_changes_nothing()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 2), backups = dir.Sub("backups");
            byte[] odd = Level(2);
            odd[7] = 0x11;
            File.WriteAllBytes(Path.Combine(saves, StoryReset.RouteLevel), odd);

            Assert.Equal(CityPort.Result.UnknownRouteLevel, CityPort.Run(saves, backups, Now, 5));
            Assert.Equal(odd, File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
            Assert.True(File.Exists(Path.Combine(saves, StoryReset.TownLayout)));

            File.Delete(Path.Combine(saves, StoryReset.RouteLevel));
            Assert.Equal(CityPort.Result.UnknownRouteLevel, CityPort.Run(saves, backups, Now, 5));
            Assert.False(File.Exists(Path.Combine(saves, StoryReset.RouteLevel)));
            Assert.True(File.Exists(Path.Combine(saves, StoryReset.TownLayout)));
            Assert.False(Directory.Exists(backups));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(7)]
        public void A_town_outside_the_route_is_refused(int level)
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => CityPort.Run(saves, dir.Sub("backups"), Now, level));
            Assert.Equal(Level(0), File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
        }

        [Fact]
        public void Reset_and_port_together_reset_the_story_in_the_chosen_town_with_one_backup_of_the_old_save()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 6), backups = dir.Sub("backups");
            File.WriteAllBytes(Path.Combine(saves, StoryReset.Entry), new byte[] { 0x7E, 1 });
            File.WriteAllBytes(Path.Combine(saves, "stampSave5"), new byte[] { 3 });

            var outcome = OneTimeActions.Run(saves, backups, Now, resetStory: true, portTo: 5);

            Assert.Equal(StoryReset.Result.Reset, outcome.Reset);
            Assert.Equal(CityPort.Result.Ported, outcome.Port);
            Assert.False(File.Exists(Path.Combine(saves, StoryReset.Entry)));
            Assert.Equal(Level(5), File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
            Assert.False(File.Exists(Path.Combine(saves, StoryReset.TownLayout)));
            Assert.True(File.Exists(Path.Combine(saves, "stampSave5")));
            // The reset puts the uncle at home, and the port leaves him there.
            Assert.Equal(Level(0), File.ReadAllBytes(Path.Combine(saves, FixUncleStoryRules.Key)));
            // The backup holds the save before the reset, not the routeLevel 0 the reset wrote.
            string backup = Path.Combine(backups, BackupName);
            Assert.Equal(new byte[] { 0x7E, 1 }, File.ReadAllBytes(Path.Combine(backup, StoryReset.Entry)));
            Assert.Equal(Level(6), File.ReadAllBytes(Path.Combine(backup, StoryReset.RouteLevel)));
            Assert.Equal(new byte[] { 9 }, File.ReadAllBytes(Path.Combine(backup, StoryReset.TownLayout)));
            Assert.Equal(new[] { backup, Path.Combine(backups, SaveBackup.FirstName) }, SaveBackup.List(backups));
        }

        [Fact]
        public void Only_the_actions_asked_for_run()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 2), backups = dir.Sub("backups");
            File.WriteAllBytes(Path.Combine(saves, StoryReset.Entry), new byte[] { 0x7E, 1 });

            var port = OneTimeActions.Run(saves, backups, Now, resetStory: false, portTo: 4);
            Assert.Null(port.Reset);
            Assert.Equal(CityPort.Result.Ported, port.Port);
            Assert.True(File.Exists(Path.Combine(saves, StoryReset.Entry)));

            var reset = OneTimeActions.Run(saves, backups, Now.AddSeconds(1), resetStory: true, portTo: null);
            Assert.Equal(StoryReset.Result.Reset, reset.Reset);
            Assert.Null(reset.Port);
            Assert.Equal(Level(0), File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
        }

        [Fact]
        public void A_reset_of_an_unfinished_story_still_ports()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 1), backups = dir.Sub("backups");

            var outcome = OneTimeActions.Run(saves, backups, Now, resetStory: true, portTo: 3);

            Assert.Equal(StoryReset.Result.NotFinished, outcome.Reset);
            Assert.Equal(CityPort.Result.Ported, outcome.Port);
            Assert.Equal(Level(3), File.ReadAllBytes(Path.Combine(saves, StoryReset.RouteLevel)));
        }
    }
}
