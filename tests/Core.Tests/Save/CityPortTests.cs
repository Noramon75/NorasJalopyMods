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
            File.WriteAllBytes(Path.Combine(saves, CityPort.RouteLevel), Level(level));
            File.WriteAllBytes(Path.Combine(saves, CityPort.TownLayout), new byte[] { 9 });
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

            Assert.Equal(Level(to), File.ReadAllBytes(Path.Combine(saves, CityPort.RouteLevel)));
            Assert.False(File.Exists(Path.Combine(saves, CityPort.TownLayout)));
            Assert.Equal(True, File.ReadAllBytes(Path.Combine(saves, CityPort.TutorialEntry)));
            Assert.Equal(new byte[] { 7 }, File.ReadAllBytes(Path.Combine(saves, "daysPassed")));
            string backup = Path.Combine(backups, BackupName);
            Assert.Equal(Level(from), File.ReadAllBytes(Path.Combine(backup, CityPort.RouteLevel)));
            Assert.Equal(new byte[] { 9 }, File.ReadAllBytes(Path.Combine(backup, CityPort.TownLayout)));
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
            File.WriteAllBytes(Path.Combine(saves, AutoStoryRestartRules.FinishedKey), new byte[] { 0x7E, 1 });

            Assert.Equal(CityPort.Result.Ported, CityPort.Run(saves, backups, Now, 3));

            Assert.True(File.Exists(Path.Combine(saves, AutoStoryRestartRules.FinishedKey)));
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

            Assert.Equal(Level(0), File.ReadAllBytes(Path.Combine(saves, CityPort.RouteLevel)));
            Assert.True(File.Exists(Path.Combine(saves, CityPort.TownLayout)));
            Assert.False(Directory.Exists(backups));
        }

        [Fact]
        public void A_missing_or_unknown_route_level_changes_nothing()
        {
            using var dir = new TempDir();
            string saves = Saves(dir, 2), backups = dir.Sub("backups");
            byte[] odd = Level(2);
            odd[7] = 0x11;
            File.WriteAllBytes(Path.Combine(saves, CityPort.RouteLevel), odd);

            Assert.Equal(CityPort.Result.UnknownRouteLevel, CityPort.Run(saves, backups, Now, 5));
            Assert.Equal(odd, File.ReadAllBytes(Path.Combine(saves, CityPort.RouteLevel)));
            Assert.True(File.Exists(Path.Combine(saves, CityPort.TownLayout)));

            File.Delete(Path.Combine(saves, CityPort.RouteLevel));
            Assert.Equal(CityPort.Result.UnknownRouteLevel, CityPort.Run(saves, backups, Now, 5));
            Assert.False(File.Exists(Path.Combine(saves, CityPort.RouteLevel)));
            Assert.True(File.Exists(Path.Combine(saves, CityPort.TownLayout)));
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
            Assert.Equal(Level(0), File.ReadAllBytes(Path.Combine(saves, CityPort.RouteLevel)));
        }
    }
}
