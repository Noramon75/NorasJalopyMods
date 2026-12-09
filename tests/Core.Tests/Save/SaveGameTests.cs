using System;
using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    // The save folder model on synthetic folders: keys, missing records, changes, unreadable files.
    public class SaveGameTests
    {
        static string MakeSave(TempDir dir)
        {
            string saves = dir.Sub("saves");
            Directory.CreateDirectory(saves);
            File.WriteAllBytes(Path.Combine(saves, "moneyAmount"), Es2Record.Create("", 923).ToBytes());
            File.WriteAllBytes(Path.Combine(saves, "carDoorRepaired"), Es2Record.Create("", true).ToBytes());
            Es2File paint = Es2File.Empty
                .With(Es2Record.Create("customPaintRoof", new Es2Color(0.59f, 0.59f, 0.52f, 1f)))
                .With(Es2Record.Create("customPaintBonnet", new Es2Color(0.4f, 0.43f, 0.36f, 1f)));
            File.WriteAllBytes(Path.Combine(saves, "trabbiPaint.txt"), paint.ToBytes());
            File.WriteAllBytes(Path.Combine(saves, "broken"), new byte[] { 0x7E, 0x05 });
            return saves;
        }

        [Fact]
        public void Records_are_found_by_the_game_keys_and_missing_ones_are_null()
        {
            using var dir = new TempDir();
            SaveGame save = SaveGame.Load(MakeSave(dir));

            Assert.Equal(923, save.Get("moneyAmount").AsInt());
            Assert.True(save.Get("carDoorRepaired").AsBool());
            Assert.Equal(0.59f, save.Get("trabbiPaint.txt?tag=customPaintRoof").AsColor().R);
            Assert.Null(save.Get("daysPassed"));
            Assert.Null(save.Get("trabbiPaint.txt?tag=customDecalColor"));
            Assert.Equal(new[] { "broken" }, save.Unreadable);
            Assert.DoesNotContain("broken", save.FileNames);
            Assert.False(save.HasChanges);
        }

        [Fact]
        public void Only_changed_files_are_listed_with_their_new_bytes()
        {
            using var dir = new TempDir();
            string saves = MakeSave(dir);
            SaveGame save = SaveGame.Load(saves);
            byte[] doorBefore = File.ReadAllBytes(Path.Combine(saves, "carDoorRepaired"));

            save.Set("moneyAmount", save.Get("moneyAmount").With(5000));
            save.Set("trabbiPaint.txt?tag=customPaintRoof", save.Get("trabbiPaint.txt?tag=customPaintRoof").With(new Es2Color(1, 0, 0, 1)));
            save.Set("daysPassed", Es2Record.Create("", 3));
            save.Set("carDoorRepaired", save.Get("carDoorRepaired").With(true));

            var changes = save.Changes();
            Assert.Equal(new[] { "daysPassed", "moneyAmount", "trabbiPaint.txt" }, changes.Keys);
            Assert.Equal(5000, Es2File.Parse(changes["moneyAmount"]).Records[0].AsInt());
            Es2File paint = Es2File.Parse(changes["trabbiPaint.txt"]);
            Assert.Equal(1f, paint.Find("customPaintRoof").AsColor().R);
            Assert.Equal(0.4f, paint.Find("customPaintBonnet").AsColor().R);
            Assert.Equal(doorBefore, File.ReadAllBytes(Path.Combine(saves, "carDoorRepaired")));
            Assert.Equal(923, Es2File.Parse(save.LoadedBytes("moneyAmount")).Records[0].AsInt());
        }

        [Fact]
        public void Deleting_the_last_record_deletes_the_file_and_a_tag_alone_leaves_the_rest()
        {
            using var dir = new TempDir();
            SaveGame save = SaveGame.Load(MakeSave(dir));

            save.Delete("moneyAmount");
            save.Delete("trabbiPaint.txt?tag=customPaintRoof");
            save.Delete("notThere");

            var changes = save.Changes();
            Assert.Null(changes["moneyAmount"]);
            Assert.Single(Es2File.Parse(changes["trabbiPaint.txt"]).Records);
            Assert.Null(save.Get("moneyAmount"));
            Assert.Equal(2, changes.Count);
        }

        [Fact]
        public void An_unreadable_file_is_never_changed_and_a_wrong_tag_is_refused()
        {
            using var dir = new TempDir();
            SaveGame save = SaveGame.Load(MakeSave(dir));

            Assert.Throws<InvalidOperationException>(() => save.Set("broken", Es2Record.Create("", 1)));
            Assert.Throws<InvalidOperationException>(() => save.Delete("broken"));
            Assert.Throws<ArgumentException>(() => save.Set("moneyAmount", Es2Record.Create("x", 1)));
            Assert.Throws<ArgumentException>(() => save.Get("../escape"));
            Assert.Throws<ArgumentException>(() => save.Get(""));
            Assert.Throws<ArgumentException>(() => save.Get(".."));
            Assert.Throws<ArgumentException>(() => save.Get("a\\b"));
            Assert.False(save.HasChanges);
        }

        [Fact]
        public void Changed_keys_are_the_records_that_differ_from_the_loaded_save()
        {
            using var dir = new TempDir();
            SaveGame save = SaveGame.Load(MakeSave(dir));
            Assert.Empty(save.ChangedKeys());

            save.Set("moneyAmount", save.Get("moneyAmount").With(5));
            save.Delete("carDoorRepaired");
            save.Set("trabbiPaint.txt?tag=customDecalColor", Es2Record.Create("customDecalColor", new Es2Color(1, 1, 1, 1)));
            save.Set("daysPassed", Es2Record.Create("", 3));
            save.DeleteFile("broken");
            Assert.Equal(new[] { "broken", "carDoorRepaired", "daysPassed", "moneyAmount", "trabbiPaint.txt?tag=customDecalColor" }, save.ChangedKeys());

            // Back to the loaded value: no longer changed.
            save.Set("moneyAmount", save.Get("moneyAmount").With(923));
            Assert.DoesNotContain("moneyAmount", save.ChangedKeys());
        }

        [Fact]
        public void A_missing_folder_loads_as_an_empty_save()
        {
            using var dir = new TempDir();
            SaveGame save = SaveGame.Load(dir.Sub("none"));

            Assert.False(save.Exists);
            Assert.Empty(save.FileNames);
            Assert.Null(save.Get("moneyAmount"));
        }
    }
}
