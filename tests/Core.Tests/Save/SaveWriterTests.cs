using System;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // Writing the save with a backup first, the refusals, the rollback on a failure, and restoring
    // and pruning backups; on temporary folders with a fake "game running" check.
    public class SaveWriterTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 6, 18, 30, 0);
        static readonly Func<bool> NotRunning = () => false;

        static (string Saves, string Backups) MakeSave(TempDir dir)
        {
            string saves = dir.Sub("saves");
            Directory.CreateDirectory(saves);
            File.WriteAllBytes(Path.Combine(saves, "moneyAmount"), Es2Record.Create("", 923).ToBytes());
            File.WriteAllBytes(Path.Combine(saves, "daysPassed"), Es2Record.Create("", 46).ToBytes());
            File.WriteAllBytes(Path.Combine(saves, "broken"), new byte[] { 1, 2, 3 });
            return (saves, dir.Sub("backups"));
        }

        static int Read(string saves, string name) => Es2File.Parse(File.ReadAllBytes(Path.Combine(saves, name))).Records[0].AsInt();

        [Fact]
        public void Changes_are_written_after_a_full_backup()
        {
            using var dir = new TempDir();
            var (saves, backups) = MakeSave(dir);
            SaveGame save = SaveGame.Load(saves);
            save.Set("moneyAmount", save.Get("moneyAmount").With(5000));
            save.Set("cleanedTimes", Es2Record.Create("", 50));
            save.Delete("daysPassed");

            SaveWriter.Result result = SaveWriter.Write(save, backups, Now, NotRunning);

            Assert.Equal(5000, Read(saves, "moneyAmount"));
            Assert.Equal(50, Read(saves, "cleanedTimes"));
            Assert.False(File.Exists(Path.Combine(saves, "daysPassed")));
            Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(saves, "broken")));
            Assert.Equal(new[] { "cleanedTimes", "daysPassed", "moneyAmount" }, result.Written);
            Assert.Equal(Path.Combine(backups, "2026-12-06_183000"), result.Backup);
            Assert.True(SaveBackup.Verify(result.Backup));
            Assert.Equal(923, Read(result.Backup, "moneyAmount"));
            Assert.Equal(46, Read(result.Backup, "daysPassed"));
            Assert.True(SaveBackup.Verify(Path.Combine(backups, SaveBackup.FirstName)));
            Assert.Empty(Directory.GetFiles(saves, "*.njm-tmp"));
        }

        [Fact]
        public void Nothing_to_write_makes_no_backup()
        {
            using var dir = new TempDir();
            var (saves, backups) = MakeSave(dir);

            SaveWriter.Result result = SaveWriter.Write(SaveGame.Load(saves), backups, Now, NotRunning);

            Assert.Null(result.Backup);
            Assert.False(Directory.Exists(backups));
        }

        [Fact]
        public void A_running_game_or_a_save_changed_meanwhile_is_refused_without_writing()
        {
            using var dir = new TempDir();
            var (saves, backups) = MakeSave(dir);
            SaveGame save = SaveGame.Load(saves);
            save.Set("moneyAmount", save.Get("moneyAmount").With(5000));

            Assert.Throws<InvalidOperationException>(() => SaveWriter.Write(save, backups, Now, () => true));
            File.WriteAllBytes(Path.Combine(saves, "moneyAmount"), Es2Record.Create("", 1).ToBytes());
            Assert.Throws<InvalidOperationException>(() => SaveWriter.Write(save, backups, Now, NotRunning));

            Assert.Equal(1, Read(saves, "moneyAmount"));
            Assert.False(Directory.Exists(backups));
        }

        [Fact]
        public void A_failure_while_writing_puts_the_touched_files_back()
        {
            using var dir = new TempDir();
            var (saves, backups) = MakeSave(dir);
            SaveGame save = SaveGame.Load(saves);
            save.Set("daysPassed", save.Get("daysPassed").With(1));
            save.Set("moneyAmount", save.Get("moneyAmount").With(5000));
            save.Set("newEntry", Es2Record.Create("", 7));
            int calls = 0;
            void FailOnThird(string path, byte[] data)
            {
                if (++calls == 3) { throw new IOException("disk full"); }
                FileUtil.ReplaceAtomic(path, data);
            }

            var e = Assert.Throws<IOException>(() => SaveWriter.Write(save, backups, Now, NotRunning, FailOnThird));

            Assert.Contains("disk full", e.Message);
            Assert.Equal(46, Read(saves, "daysPassed"));
            Assert.Equal(923, Read(saves, "moneyAmount"));
            Assert.False(File.Exists(Path.Combine(saves, "newEntry")));
        }

        [Fact]
        public void A_restore_brings_the_folder_back_and_backs_up_the_current_state_first()
        {
            using var dir = new TempDir();
            var (saves, backups) = MakeSave(dir);
            SaveGame save = SaveGame.Load(saves);
            save.Set("moneyAmount", save.Get("moneyAmount").With(5000));
            save.Set("cleanedTimes", Es2Record.Create("", 50));
            string backup = SaveWriter.Write(save, backups, Now, NotRunning).Backup;

            string before = SaveBackup.Restore(backup, saves, backups, Now.AddMinutes(1), NotRunning);

            Assert.Equal(923, Read(saves, "moneyAmount"));
            Assert.False(File.Exists(Path.Combine(saves, "cleanedTimes")));
            Assert.Equal(5000, Read(before, "moneyAmount"));
            Assert.Equal(new[] { before, backup, Path.Combine(backups, SaveBackup.FirstName) }, SaveBackup.List(backups));
            Assert.Throws<InvalidOperationException>(() => SaveBackup.Restore(backup, saves, backups, Now, () => true));
        }

        [Fact]
        public void A_changed_backup_is_not_restored()
        {
            using var dir = new TempDir();
            var (saves, backups) = MakeSave(dir);
            string backup = SaveBackup.Create(saves, backups, Now);
            File.WriteAllBytes(Path.Combine(backup, "moneyAmount"), new byte[] { 0 });

            Assert.False(SaveBackup.Verify(backup));
            Assert.Throws<InvalidDataException>(() => SaveBackup.Restore(backup, saves, backups, Now, NotRunning));
            Assert.Equal(923, Read(saves, "moneyAmount"));
        }

        [Fact]
        public void Pruning_keeps_the_newest_the_first_and_foreign_folders()
        {
            using var dir = new TempDir();
            var (saves, backups) = MakeSave(dir);
            for (int i = 0; i < 5; i++) { SaveBackup.Create(saves, backups, Now.AddMinutes(i)); }
            Directory.CreateDirectory(Path.Combine(backups, "2026-01-01_000000"));

            SaveBackup.Prune(backups, 2);

            Assert.Equal(new[] { "2026-12-06_183400", "2026-12-06_183300", SaveBackup.FirstName }, SaveBackup.List(backups).Select(Path.GetFileName));
            Assert.True(Directory.Exists(Path.Combine(backups, "2026-01-01_000000")));
        }

        [Fact]
        public void Two_backups_in_the_same_second_get_their_own_folders()
        {
            using var dir = new TempDir();
            var (saves, backups) = MakeSave(dir);

            string a = SaveBackup.Create(saves, backups, Now);
            string b = SaveBackup.Create(saves, backups, Now);

            Assert.NotEqual(a, b);
            Assert.True(SaveBackup.Verify(a) && SaveBackup.Verify(b));
        }
    }
}
