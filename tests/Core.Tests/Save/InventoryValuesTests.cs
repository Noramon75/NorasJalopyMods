using System;
using System.IO;
using System.Linq;
using static NorasJalopyMods.Core.Tests.TestCatalogue;

namespace NorasJalopyMods.Core.Tests
{
    // Taking a container's items out of the inventory save: its item lists go, and so do its
    // values in the lists all containers share (boot, roof, homes in that order).
    public class InventoryValuesTests
    {
        static readonly GameCatalogue Cat = TestCatalogue.Create();

        // Boot: a radiator. Roof: a radiator and an oil bottle, a battery and a fuel can, a basket
        // with a radiator and an oil bottle, a crate, a tyre. Home 1: a radiator and a tank.
        static SaveGame Loaded(TempDir dir, params (string, Es2Record)[] extra) => Save(dir, new[]
        {
            Ints("bootInventorySaveList", SinglePart),
            Ints("bootInventorySaveLocsSingle", 0),
            Ints("roofInventorySaveList", SinglePart, OilBottle),
            Ints("roofInventorySaveLocsSingle", 0, 1),
            Ints("roofInventoryTradeGoodsSmallIDSaveList", 0, 0),
            Ints("roofInventorySaveLists2x2x3", Battery, FuelCan),
            Ints("roofInventorySaveLists3x2x3", Basket),
            Ints("roofInventorySaveLists3x2x1", Plain),
            Ints("roofInventorySaveListsTyres", Tyre),
            Ints("home1InventorySaveList", SinglePart),
            Ints("home1InventorySaveLists4x2x3", Tank),
            (Inv("home1InventoryInstalled"), Es2Record.Create("home1InventoryInstalled", true)),
            // Boot radiator; roof radiator, battery, basket radiator, tyre; home radiator, tank.
            Floats("componentConditions", 10, 21, 22, 23, 24, 31, 32),
            Ints("componentWaters", 1, 2, 3, 4),
            Floats("oilBottleLevels", 0.5f, 0.6f),
            Floats("fuelCanLevels", 7),
            Ints("fuelCanMixs", 1),
            Floats("componentCharges", 80),
            Floats("componentFuels", 5),
            Ints("componentFuelMixs", 2),
            Ints("currentBasketsInInventory", 2),
            Ints("basketInventorySaveList", SinglePart, OilBottle),
        }.Concat(extra).ToArray());

        [Fact]
        public void Removing_the_roof_keeps_the_values_of_the_other_containers()
        {
            using var dir = new TempDir();
            SaveGame save = Loaded(dir);
            Assert.True(InventoryValues.HasItems(save, "roof"));

            InventoryValues.RemoveContainer(save, Cat, "roof");

            Assert.False(InventoryValues.HasItems(save, "roof"));
            Assert.DoesNotContain(save.GetFile(InventoryValues.File).Records, r => r.Tag.StartsWith("roofInventory", StringComparison.Ordinal));
            Assert.Equal(new float[] { 10, 31, 32 }, save.Get(Inv("componentConditions")).AsFloatList());
            Assert.Equal(new[] { 1, 4 }, save.Get(Inv("componentWaters")).AsIntList());
            Assert.Equal(new float[] { 5 }, save.Get(Inv("componentFuels")).AsFloatList());
            Assert.Equal(new[] { 2 }, save.Get(Inv("componentFuelMixs")).AsIntList());
            foreach (string gone in new[] { "oilBottleLevels", "fuelCanLevels", "fuelCanMixs", "componentCharges", "currentBasketsInInventory", "basketInventorySaveList" })
            {
                Assert.Null(save.Get(Inv(gone)));
            }
            Assert.Equal(new[] { SinglePart }, save.Get(Inv("bootInventorySaveList")).AsIntList());
            Assert.Equal(new[] { Tank }, save.Get(Inv("home1InventorySaveLists4x2x3")).AsIntList());
            Assert.True(save.Get(Inv("home1InventoryInstalled")).AsBool());
        }

        [Fact]
        public void Removing_the_boot_takes_the_front_of_the_shared_lists()
        {
            using var dir = new TempDir();
            SaveGame save = Loaded(dir);

            InventoryValues.RemoveContainer(save, Cat, "boot");

            Assert.Equal(new float[] { 21, 22, 23, 24, 31, 32 }, save.Get(Inv("componentConditions")).AsFloatList());
            Assert.Equal(new[] { 2, 3, 4 }, save.Get(Inv("componentWaters")).AsIntList());
            Assert.Equal(new[] { SinglePart, OilBottle }, save.Get(Inv("roofInventorySaveList")).AsIntList());
        }

        // The game leaves values it never reads at the end of the shared lists; they stay.
        [Fact]
        public void Values_after_the_last_item_stay()
        {
            using var dir = new TempDir();
            SaveGame save = Loaded(dir, Floats("componentConditions", 10, 21, 22, 23, 24, 31, 32, 99, 98));

            InventoryValues.RemoveContainer(save, Cat, "roof");

            Assert.Equal(new float[] { 10, 31, 32, 99, 98 }, save.Get(Inv("componentConditions")).AsFloatList());
        }

        [Theory]
        [InlineData("componentConditions")]
        [InlineData("componentWaters")]
        [InlineData("basketInventorySaveList")]
        public void Lists_too_short_for_the_items_are_refused_with_nothing_changed(string list)
        {
            using var dir = new TempDir();
            SaveGame save = Loaded(dir);
            Es2Record r = save.Get(Inv(list));
            save.Set(Inv(list), r.Type == Es2ValueType.Single ? r.With(r.AsFloatList().Skip(1).ToList()) : r.With(r.AsIntList().Skip(1).ToList()));
            byte[] before = save.GetFile(InventoryValues.File).ToBytes();

            Assert.Throws<ArgumentException>(() => InventoryValues.RemoveContainer(save, Cat, "roof"));

            Assert.Equal(before, save.GetFile(InventoryValues.File).ToBytes());
        }

        [Fact]
        public void An_item_outside_the_catalogue_is_refused()
        {
            using var dir = new TempDir();
            SaveGame save = Loaded(dir, Ints("home2InventorySaveList", 223));

            Assert.Throws<ArgumentException>(() => InventoryValues.RemoveContainer(save, Cat, "roof"));
        }

        [Fact]
        public void An_empty_container_has_no_items()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Ints("roofInventorySaveList"));

            Assert.False(InventoryValues.HasItems(save, "roof"));
            Assert.False(InventoryValues.HasItems(save, "home3"));
        }

        // Local copies of real save folders (SaveSamples) with the local game folder (GameFolder),
        // when both are present: the game's own inventory lists add up by these rules, so every
        // container can be taken out. In memory only; nothing is written.
        [Fact]
        public void Local_save_copies_add_up()
        {
            string data = Path.Combine(TestData.GameFolder, "Jalopy_Data");
            Assert.SkipUnless(File.Exists(Path.Combine(data, "level2")), "no local game folder (GameFolder: " + TestData.GameFolder + ")");
            Assert.SkipUnless(Directory.Exists(TestData.SaveSamples), "no local save copies (SaveSamples: " + TestData.SaveSamples + ")");
            TestData.RequireOriginal();
            GameCatalogue cat = GameCatalogue.Load(data, TestData.OriginalDll);
            string[] folders = Directory.GetDirectories(TestData.SaveSamples).Where(f => File.Exists(Path.Combine(f, InventoryValues.File))).ToArray();
            Assert.SkipWhen(folders.Length == 0, "SaveSamples holds no save with an inventory");
            foreach (string folder in folders)
            {
                foreach (string container in InventoryValues.Containers)
                {
                    SaveGame save = SaveGame.Load(folder);
                    InventoryValues.RemoveContainer(save, cat, container);
                    Assert.False(InventoryValues.HasItems(save, container));
                }
            }
        }
    }
}
