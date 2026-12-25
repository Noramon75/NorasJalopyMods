using System;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // The schema of known save values, the load checks, and edits through SaveEdit.
    public class SaveSchemaTests
    {
        static SaveGame Save(TempDir dir, params (string Key, Es2Record Record)[] entries)
        {
            string saves = dir.Sub("saves");
            Directory.CreateDirectory(saves);
            SaveGame save = SaveGame.Load(saves);
            foreach (var e in entries) { save.Set(e.Key, e.Record); }
            return save;
        }

        static Es2Record Int(int v) => Es2Record.Create("", v);

        [Fact]
        public void Keys_are_unique_and_every_field_is_consistent()
        {
            Assert.Equal(SaveSchema.Fields.Count, SaveSchema.Fields.Select(f => f.Key).Distinct().Count());
            foreach (SaveField f in SaveSchema.Fields)
            {
                Assert.Contains(f.Group, SaveSchema.Groups);
                Assert.False(string.IsNullOrEmpty(f.Label), f.Key);
                if (!double.IsNaN(f.Min) && !double.IsNaN(f.Max)) { Assert.True(f.Min <= f.Max, f.Key); }
                if (f.Choices.Count > 0) { Assert.Equal(f.Max - (double.IsNaN(f.Min) ? 0 : f.Min) + 1, f.Choices.Count); }
                if (f.Editable && (f.Kind == SaveKind.Int || f.Kind == SaveKind.Float)) { Assert.False(double.IsNaN(f.Min) || double.IsNaN(f.Max), f.Key + " needs a range to be editable"); }
                if (f.IsMod) { Assert.StartsWith("noras", f.Key); }
                SaveGame.SplitKey(f.Key, out _, out _);
                // The values changed with the catalogue are the ones CarEdit changes, read only
                // through SaveEdit, and say both why and what a change brings along.
                Assert.Equal(CarEdit.Handles(f.Key), f.NeedsCatalogue);
                if (f.NeedsCatalogue)
                {
                    Assert.False(f.Editable, f.Key);
                    Assert.False(string.IsNullOrEmpty(f.Note), f.Key);
                    Assert.False(string.IsNullOrEmpty(f.CatalogueNote), f.Key);
                }
            }
        }

        [Fact]
        public void The_tutorial_the_economy_and_part_ids_are_read_only_through_SaveEdit()
        {
            foreach (string key in new[] { "economyState", "uncleTutorialCompleted", "carEngineID", "flWheelID", "roofRackInstalled", "customDecal" })
            {
                Assert.False(SaveSchema.Find(key).Editable, key);
            }
            foreach (string key in new[] { "routeLevel", "uncleStoryCompleted", "stampSave0", "stampSave5" })
            {
                Assert.True(SaveSchema.Find(key).Editable, key);
            }
            Assert.True(SaveSchema.Find("moneyAmount").Editable);
            Assert.Contains("achievement", SaveSchema.Find("odometerTotalDistance").Note);
            Assert.Contains("Purist", SaveSchema.Find("carEnginePurist").Note);
        }

        [Fact]
        public void Entries_list_known_values_first_and_unknown_ones_read_only_by_file()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir,
                ("inventorySave.txt?tag=bootInventorySaveList", Es2Record.Create("bootInventorySaveList", new[] { 151 })),
                ("someNewKey", Int(1)),
                ("norasSomething", Int(2)),
                ("moneyAmount", Int(923)));

            var entries = SaveSchema.Entries(save);

            Assert.Equal("moneyAmount", entries[0].Key.Key);
            var inventory = entries.Single(e => e.Key.Key == "inventorySave.txt?tag=bootInventorySaveList").Key;
            Assert.Equal(SaveSchema.Inventory, inventory.Group);
            Assert.False(inventory.Editable);
            Assert.Equal(SaveSchema.Other, entries.Single(e => e.Key.Key == "someNewKey").Key.Group);
            Assert.True(entries.Single(e => e.Key.Key == "norasSomething").Key.IsMod);
            Assert.Equal(4, entries.Count);
        }

        [Fact]
        public void Check_finds_wrong_types_ranges_and_missing_companions()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir,
                ("moneyAmount", Es2Record.Create("", 1.5f)),
                ("routeLevel", Int(9)),
                ("waterTankID", Int(1)),
                ("roofRackInstalled", Es2Record.Create("", true)),
                ("customDecal", Int(3)),
                ("trabbiPaint.txt?tag=customPaintRoof", Es2Record.Create("customPaintRoof", new Es2Color(1, 1, 1, 1))),
                ("inventorySave.txt?tag=bootInventorySaveList", Es2Record.Create("bootInventorySaveList", new[] { 1, 2 })),
                ("inventorySave.txt?tag=bootInventorySaveLocsSingle", Es2Record.Create("bootInventorySaveLocsSingle", new[] { 0 })));

            var problems = SaveSchema.Check(save);

            Assert.Contains(problems, p => p.Contains("moneyAmount") && p.Contains("type"));
            Assert.Contains(problems, p => p.Contains("Position on the route") && p.Contains("at most 6"));
            Assert.Contains(problems, p => p.StartsWith("waterTankWaterCharges"));
            Assert.Contains(problems, p => p.StartsWith("roofRackWeight"));
            Assert.Contains(problems, p => p.Contains("customDecalColor"));
            Assert.Contains(problems, p => p.Contains("customMetallicPaintRoof"));
            Assert.Contains(problems, p => p.Contains("bootInventorySaveLocsSingle") && p.Contains("2 and 1"));
            Assert.DoesNotContain(problems, p => p.StartsWith("toolRack"));
        }

        [Fact]
        public void A_save_as_the_game_writes_it_has_no_problems()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir,
                ("moneyAmount", Int(923)),
                ("routeLevel", Int(6)),
                ("waterTankID", Int(1)),
                ("waterTankWaterCharges", Int(4)),
                ("toolRackInstalled", Es2Record.Create("", true)),
                ("toolRackWeight", Int(10)),
                ("toolRackLevel", Int(2)),
                ("stampSave0", Es2Record.Create("", true)));

            Assert.Empty(SaveSchema.Check(save));
        }

        // The game wipes dirt past 0, Hard mode's fines leave a debt, and a crash can take the
        // ignition coil below 0; the game loads all of them.
        [Fact]
        public void Values_the_game_writes_below_zero_are_no_problems()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir,
                ("moneyAmount", Int(-7)),
                ("norasMoneyInCents", Int(-650)),
                ("frntDirt", Es2Record.Create("", -0.16f)),
                ("frontWindowDirtSmudge", Es2Record.Create("", -0.33f)),
                ("flWheelDirt", Es2Record.Create("", -0.1f)),
                ("ignitionCoilCondition", Es2Record.Create("", -0.4f)));

            Assert.Empty(SaveSchema.Check(save));
        }

        [Fact]
        public void Other_values_out_of_range_stay_problems_and_typing_keeps_the_limits()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir,
                ("frntDirt", Es2Record.Create("", 1.5f)),
                ("carEngineCondition", Es2Record.Create("", -0.4f)),
                ("daysPassed", Int(-1)));

            var problems = SaveSchema.Check(save);

            Assert.Equal(3, problems.Count);
            SaveField dirt = SaveSchema.Fields.Single(f => f.Key == "frntDirt");
            Assert.NotNull(dirt.CheckRange(-0.1));
            Assert.Null(dirt.CheckStored(-0.1));
        }

        // Local copies of real save folders (SaveSamples), when present: the game's own saves pass
        // the load checks, so the schema's types and ranges match what the game writes. Read only.
        [Fact]
        public void Local_save_copies_have_no_problems()
        {
            Assert.SkipUnless(Directory.Exists(TestData.SaveSamples), "no local save copies (SaveSamples: " + TestData.SaveSamples + ")");
            string[] folders = Directory.GetDirectories(TestData.SaveSamples);
            Assert.SkipWhen(folders.Length == 0, "SaveSamples holds no save folders");
            foreach (string folder in folders)
            {
                SaveGame save = SaveGame.Load(folder);
                Assert.Empty(save.Unreadable);
                Assert.Equal(new string[0], SaveSchema.Check(save));
                Assert.All(SaveSchema.Entries(save), e => Assert.True(e.Key.Matches(e.Value) || !SaveSchema.Fields.Contains(e.Key), e.Key.Key));
            }
        }

        [Fact]
        public void Edits_are_checked_against_the_schema()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, ("moneyAmount", Int(923)), ("routeLevel", Int(2)), ("carEngineCondition", Es2Record.Create("", 3f)));

            SaveEdit.Set(save, "moneyAmount", 5000);
            SaveEdit.Set(save, "carEngineCondition", 4f);
            SaveEdit.Set(save, "daysPassed", 12);
            SaveEdit.Set(save, "lookInvert", true);
            SaveEdit.Set(save, "trabbiPaint.txt?tag=customPaintRoof", new Es2Color(1, 0, 0, 1));

            Assert.Equal(5000, save.Get("moneyAmount").AsInt());
            Assert.Equal(4f, save.Get("carEngineCondition").AsFloat());
            Assert.Equal(12, save.Get("daysPassed").AsInt());
            Assert.True(save.Get("lookInvert").AsBool());
            Assert.Equal(1f, save.Get("trabbiPaint.txt?tag=customPaintRoof").AsColor().R);
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "routeLevel", 3));
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "carEngineCondition", 4.5f));
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "moneyAmount", -1));
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "moneyAmount", 1f));
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "unknownKey", 1));
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "trabbiPaint.txt?tag=customPaintRoof", new Es2Color(2, 0, 0, 1)));
            Assert.Equal(2, save.Get("routeLevel").AsInt());
        }

        [Fact]
        public void The_route_moves_the_save_to_a_town_as_port_to_city_does()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, ("routeLevel", Int(2)), ("hubSpawn.txt?tag=motelRoomAssigned", Es2Record.Create("motelRoomAssigned", 3)));

            Assert.NotNull(SaveEdit.Blocked(save, "routeLevel"));
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "routeLevel", 5));
            Assert.Equal(2, save.Get("routeLevel").AsInt());
            Assert.True(save.FileExists("hubSpawn.txt"));

            save.Set("uncleTutorialCompleted", Es2Record.Create("", true));
            Assert.Null(SaveEdit.Blocked(save, "routeLevel"));
            SaveEdit.Set(save, "routeLevel", 5);
            Assert.Equal(5, save.Get("routeLevel").AsInt());
            Assert.False(save.FileExists("hubSpawn.txt"));
            // The uncle stays in the town left, also after another move.
            Assert.Equal(2, save.Get(FixUncleStoryRules.Key).AsInt());
            SaveEdit.Set(save, "routeLevel", 4);
            Assert.Equal(2, save.Get(FixUncleStoryRules.Key).AsInt());
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "routeLevel", 7));
        }

        [Fact]
        public void Story_and_stamps_are_switched_off_by_deleting_their_key()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, ("uncleStoryCompleted", Es2Record.Create("", true)), ("stampSave1", Es2Record.Create("", true)));

            var missing = SaveSchema.EditorEntries(save).Where(e => e.Value == null).Select(e => e.Key.Key).ToList();
            Assert.Equal(new[] { "stampSave0", "stampSave2", "stampSave3", "stampSave4", "stampSave5" }.Concat(CarEdit.Extras.Select(x => x + "Installed")), missing);

            SaveEdit.Set(save, "uncleStoryCompleted", false);
            SaveEdit.Set(save, "stampSave1", false);
            SaveEdit.Set(save, "stampSave3", true);
            Assert.False(save.FileExists("uncleStoryCompleted"));
            Assert.False(save.FileExists("stampSave1"));
            Assert.True(save.Get("stampSave3").AsBool());
            SaveEdit.Set(save, "uncleStoryCompleted", true);
            Assert.True(save.Get("uncleStoryCompleted").AsBool());
            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "uncleTutorialCompleted", true));
        }

        [Fact]
        public void Key_bindings_are_rows_of_an_action_and_its_two_keys()
        {
            var rows = SaveSchema.KeyBindingRows(Es2Record.Create("assignedInputStrings", new[] { "w", "up", "s", "down" }.Concat(Enumerable.Repeat("x", 27)).ToArray()));

            Assert.Equal(new[] { "Walk forward", "w", "up" }, rows[0]);
            Assert.Equal(new[] { "Walk backward", "s", "down" }, rows[1]);
            Assert.Equal(new[] { "Crouch", "x", "x" }, rows[14]);
            Assert.Equal(new[] { "Slot 16", "x", "" }, rows[15]);
            Assert.Null(SaveSchema.KeyBindingRows(Es2Record.Create("", 1)));
        }

        [Fact]
        public void A_value_stored_with_another_type_is_not_overwritten()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, ("daysPassed", Es2Record.Create("", 2.5f)));

            Assert.Throws<ArgumentException>(() => SaveEdit.Set(save, "daysPassed", 3));
            Assert.Equal(2.5f, save.Get("daysPassed").AsFloat());
        }

        [Fact]
        public void Money_takes_its_cents_along_and_cents_are_set_for_the_money()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, ("moneyAmount", Int(923)), (SaveSchema.CentsKey, Int(92345)));

            Assert.Equal(45, SaveEdit.Cents(save));
            SaveEdit.Set(save, "moneyAmount", 1000);
            Assert.Equal(100045, save.Get(SaveSchema.CentsKey).AsInt());
            SaveEdit.SetCents(save, 7);
            Assert.Equal(100007, save.Get(SaveSchema.CentsKey).AsInt());
            Assert.Equal(7, SaveEdit.Cents(save));
            Assert.Throws<ArgumentException>(() => SaveEdit.SetCents(save, 100));
        }

        [Fact]
        public void Cents_left_from_other_money_count_as_none()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, ("moneyAmount", Int(500)), (SaveSchema.CentsKey, Int(92345)));

            Assert.Equal(0, SaveEdit.Cents(save));
        }
    }
}
