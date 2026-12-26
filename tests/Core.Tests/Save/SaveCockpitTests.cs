using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // The cockpit states of Cockpit settings are saved through the schema and the editor model.
    public class SaveCockpitTests
    {
        static SaveGame Save(TempDir dir, string cockpit)
        {
            string saves = dir.Sub("saves");
            Directory.CreateDirectory(saves);
            SaveGame save = SaveGame.Load(saves);
            if (cockpit != null) { save.Set(SaveCockpit.Key, Es2Record.Create("", cockpit)); }
            return save;
        }

        [Fact]
        public void The_string_is_a_mod_value_in_its_own_group()
        {
            SaveField field = SaveSchema.Find(SaveCockpit.Key);
            Assert.True(field.IsMod);
            Assert.Equal(SaveSchema.ModCockpit, field.Group);
            Assert.Equal(SaveKind.String, field.Kind);
            using var dir = new TempDir();
            SaveGame save = Save(dir, "window.driver=1");
            Assert.Contains(SaveSchema.Entries(save), e => e.Key == field);
            Assert.Empty(SaveSchema.Check(save));
        }

        [Fact]
        public void The_known_entries_are_listed_with_their_labels_in_display_order()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, "mirror.R_Sunguard=1;mirror.WingMirror=0;window.passenger=1;window.driver=0;mirror.RV_Mirror_001=1;mirror.L_Sunguard=0");
            var entries = SaveCockpit.Entries(save);
            Assert.Equal(new[]
            {
                "Driver's window open", "Passenger's window open", "Wing mirror: second position",
                "Rear-view mirror: second position", "Left sun visor: second position", "Right sun visor: second position",
            }, entries.Select(e => e.Label));
            Assert.Equal(new[] { false, true, false, true, false, true }, entries.Select(e => e.On));
            Assert.All(entries, e => Assert.False(string.IsNullOrEmpty(e.Note)));
        }

        [Fact]
        public void Nothing_is_listed_without_the_key_or_for_unknown_entries()
        {
            using var dir = new TempDir();
            Assert.Empty(SaveCockpit.Entries(Save(dir, null)));
            using var other = new TempDir();
            Assert.Empty(SaveCockpit.Entries(Save(other, "future.thing=1;mirror.Other=0")));
        }

        [Fact]
        public void Setting_a_state_keeps_the_other_entries_and_marks_the_key_changed()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, "window.driver=0;future.thing=1;mirror.WingMirror=1");
            File.WriteAllBytes(Path.Combine(save.Dir, SaveCockpit.Key), save.Get(SaveCockpit.Key).ToBytes());
            save = SaveGame.Load(save.Dir);
            SaveCockpit.Set(save, "window.driver", true);
            SaveCockpit.Set(save, "mirror.RV_Mirror_001", true);
            Assert.Equal("window.driver=1;future.thing=1;mirror.WingMirror=1;mirror.RV_Mirror_001=1", save.Get(SaveCockpit.Key).AsString());
            Assert.Equal(new[] { SaveCockpit.Key }, save.ChangedKeys());
            Assert.Throws<System.ArgumentException>(() => SaveCockpit.Set(save, "future.thing", false));
            Assert.Equal("window.driver=1;future.thing=1;mirror.WingMirror=1;mirror.RV_Mirror_001=1", save.Get(SaveCockpit.Key).AsString());
        }
    }
}
