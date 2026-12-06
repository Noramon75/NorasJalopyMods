using System;
using System.Linq;
using static NorasJalopyMods.Core.Tests.TestCatalogue;

namespace NorasJalopyMods.Core.Tests
{
    // Changes of the car with the game's catalogue: each writes the values the game itself saves
    // for that state.
    public class CarEditTests
    {
        static readonly GameCatalogue Cat = TestCatalogue.Create();

        static (string, Es2Record) Int(string key, int v) => (key, Es2Record.Create("", v));
        static (string, Es2Record) Float(string key, float v) => (key, Es2Record.Create("", v));
        static (string, Es2Record) Bool(string key, bool v) => (key, Es2Record.Create("", v));

        [Fact]
        public void A_new_part_comes_with_full_durability_and_is_no_original()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("carEngineID", 3), Float("carEngineCondition", 4), Bool("carEnginePurist", true));

            CarEdit.SetPart(save, Cat, "carEngine", 12);

            Assert.Equal(12, save.Get("carEngineID").AsInt());
            Assert.Equal(120f, save.Get("carEngineCondition").AsFloat());
            Assert.False(save.Get("carEnginePurist").AsBool());
        }

        [Fact]
        public void An_empty_slot_keeps_only_its_id()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("fuelTankID", 3), Float("fuelTankCondition", 4), Bool("fuelTankPurist", true),
                Float(CarEdit.FuelAmount, 10), Int(CarEdit.FuelMix, 1));

            CarEdit.SetPart(save, Cat, "fuelTank", 0);

            Assert.Equal(0, save.Get("fuelTankID").AsInt());
            foreach (string key in new[] { "fuelTankCondition", "fuelTankPurist", CarEdit.FuelAmount, CarEdit.FuelMix }) { Assert.Null(save.Get(key)); }
        }

        [Fact]
        public void Fluids_are_kept_up_to_the_new_capacity_and_a_battery_comes_charged()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("fuelTankID", 10), Float(CarEdit.FuelAmount, 30), Int(CarEdit.FuelMix, 2),
                Int("waterTankID", 4), Int(CarEdit.WaterCharges, 6), Int("batteryID", 1), Float(CarEdit.BatteryCharge, 3));

            CarEdit.SetPart(save, Cat, "fuelTank", 1);
            CarEdit.SetPart(save, Cat, "waterTank", 1);
            CarEdit.SetPart(save, Cat, "battery", 4);

            Assert.Equal(21f, save.Get(CarEdit.FuelAmount).AsFloat());
            Assert.Equal(2, save.Get(CarEdit.FuelMix).AsInt());
            Assert.Equal(3, save.Get(CarEdit.WaterCharges).AsInt());
            Assert.Equal(104f, save.Get(CarEdit.BatteryCharge).AsFloat());
        }

        [Fact]
        public void A_tank_fitted_to_an_empty_slot_gets_the_values_the_game_reads()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("fuelTankID", 0), Int("waterTankID", 0));

            CarEdit.SetPart(save, Cat, "fuelTank", 2);
            CarEdit.SetPart(save, Cat, "waterTank", 2);

            Assert.Equal(0f, save.Get(CarEdit.FuelAmount).AsFloat());
            Assert.Equal(0, save.Get(CarEdit.FuelMix).AsInt());
            Assert.Equal(0, save.Get(CarEdit.WaterCharges).AsInt());
        }

        [Theory]
        [InlineData("carEngine", 29)]
        [InlineData("battery", 5)]
        [InlineData("battery", -1)]
        [InlineData("wheel", 1)]
        public void Parts_outside_the_catalogue_are_refused(string slot, int id)
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir);

            Assert.Throws<ArgumentException>(() => CarEdit.SetPart(save, Cat, slot, id));
            Assert.False(save.HasChanges);
        }

        [Fact]
        public void Amounts_and_conditions_go_up_to_the_fitted_part()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("fuelTankID", 2), Float(CarEdit.FuelAmount, 1), Int("waterTankID", 2), Int(CarEdit.WaterCharges, 1),
                Int("carEngineID", 5), Float("carEngineCondition", 1));

            Assert.Equal(22, CarEdit.Capacity(save, Cat, CarEdit.FuelAmount));
            Assert.Equal(50, CarEdit.MaxCondition(save, Cat, "carEngineCondition"));
            CarEdit.SetAmount(save, Cat, CarEdit.FuelAmount, 22);
            CarEdit.SetAmount(save, Cat, CarEdit.WaterCharges, 4);
            CarEdit.SetCondition(save, Cat, "carEngineCondition", 50);

            Assert.Equal(22f, save.Get(CarEdit.FuelAmount).AsFloat());
            Assert.Equal(4, save.Get(CarEdit.WaterCharges).AsInt());
            Assert.Equal(50f, save.Get("carEngineCondition").AsFloat());
            Assert.Throws<ArgumentException>(() => CarEdit.SetAmount(save, Cat, CarEdit.FuelAmount, 22.5));
            Assert.Throws<ArgumentException>(() => CarEdit.SetAmount(save, Cat, CarEdit.WaterCharges, 2.5));
            Assert.Throws<ArgumentException>(() => CarEdit.SetAmount(save, Cat, CarEdit.BatteryCharge, 1));
            Assert.Throws<ArgumentException>(() => CarEdit.SetCondition(save, Cat, "carEngineCondition", 51));
        }

        [Fact]
        public void A_new_tyre_has_full_durability_and_the_compound_picks_the_catalogue_block()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("flWheelID", 0));

            CarEdit.SetTyre(save, Cat, "fl", 2);

            Assert.Equal(1, save.Get("flCompoundID").AsInt());
            Assert.Equal(120f, save.Get("flWheelCondition").AsFloat());
            Assert.False(save.Get("flTyrePurist").AsBool());

            CarEdit.SetCompound(save, Cat, "fl", 3);
            Assert.Equal(3, save.Get("flCompoundID").AsInt());
            Assert.Equal(120f, save.Get("flWheelCondition").AsFloat());
            Assert.Equal(180, CarEdit.MaxCondition(save, Cat, "flWheelCondition"));

            save.Set("flWheelCondition", Es2Record.Create("", 175f));
            CarEdit.SetCompound(save, Cat, "fl", 1);
            Assert.Equal(120f, save.Get("flWheelCondition").AsFloat());
        }

        [Fact]
        public void A_wheel_without_tyre_stands_on_bricks()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("rrWheelID", 1), Int("rrCompoundID", 2), Float("rrWheelCondition", 3), Bool("rrTyrePurist", true));

            CarEdit.SetTyre(save, Cat, "rr", 0);

            Assert.Equal(0, save.Get("rrWheelID").AsInt());
            Assert.Null(save.Get("rrCompoundID"));
            Assert.Null(save.Get("rrWheelCondition"));
            Assert.Null(save.Get("rrTyrePurist"));
            Assert.Throws<ArgumentException>(() => CarEdit.SetCompound(save, Cat, "rr", 1));
        }

        [Fact]
        public void Extras_carry_the_weight_of_their_item()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir);

            CarEdit.SetExtra(save, Cat, "bullBar", true);
            CarEdit.SetExtra(save, Cat, "toolRack", true);
            Assert.True(CarEdit.ExtraFitted(save, "bullBar"));
            Assert.Equal(30, save.Get("bullBarWeight").AsInt());
            Assert.Equal(1, save.Get(CarEdit.ToolRackLevel).AsInt());
            Assert.Equal(5, save.Get("toolRackWeight").AsInt());

            CarEdit.SetToolRackLevel(save, Cat, 3);
            Assert.Equal(3, save.Get(CarEdit.ToolRackLevel).AsInt());
            Assert.Equal(11, save.Get("toolRackWeight").AsInt());

            CarEdit.SetExtra(save, Cat, "toolRack", false);
            Assert.Null(save.Get("toolRackInstalled"));
            Assert.Null(save.Get("toolRackWeight"));
            Assert.Null(save.Get(CarEdit.ToolRackLevel));
            Assert.Throws<ArgumentException>(() => CarEdit.SetToolRackLevel(save, Cat, 2));
        }

        [Fact]
        public void Taking_the_roof_rack_off_deletes_what_lies_on_it()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Bool("roofRackInstalled", true), Int("roofRackWeight", 12),
                Ints("bootInventorySaveList", SinglePart), Ints("roofInventorySaveList", SinglePart, OilBottle),
                Floats("componentConditions", 1, 2), Ints("componentWaters", 3, 4), Floats("oilBottleLevels", 0.5f));

            CarEdit.SetExtra(save, Cat, "roofRack", false);

            Assert.False(CarEdit.ExtraFitted(save, "roofRack"));
            Assert.Null(save.Get("roofRackWeight"));
            Assert.False(InventoryValues.HasItems(save, "roof"));
            Assert.Equal(new float[] { 1 }, save.Get(Inv("componentConditions")).AsFloatList());
            Assert.Equal(new[] { 3 }, save.Get(Inv("componentWaters")).AsIntList());
            Assert.Null(save.Get(Inv("oilBottleLevels")));
        }

        [Fact]
        public void A_roof_whose_values_cannot_be_told_apart_keeps_the_rack()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Bool("roofRackInstalled", true), Int("roofRackWeight", 12),
                Ints("roofInventorySaveList", SinglePart), Floats("componentConditions"));

            Assert.Throws<ArgumentException>(() => CarEdit.SetExtra(save, Cat, "roofRack", false));

            Assert.True(CarEdit.ExtraFitted(save, "roofRack"));
            Assert.True(InventoryValues.HasItems(save, "roof"));
        }

        [Fact]
        public void A_sticker_gets_a_colour_when_it_has_none()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int(CarEdit.Decal, 0));

            CarEdit.SetDecal(save, Cat, 2);

            Assert.Equal(2, save.Get(CarEdit.Decal).AsInt());
            Assert.Equal(1f, save.Get(CarEdit.DecalColor).AsColor().R);
            Assert.Throws<ArgumentException>(() => CarEdit.SetDecal(save, Cat, 3));
        }

        [Fact]
        public void Choices_name_every_value_the_game_can_load()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("flCompoundID", 2));

            var engines = CarEdit.Choices(save, Cat, "carEngineID");
            Assert.Equal("None (0)", engines[0].Text);
            Assert.Equal(new[] { "Tier 1", "Tier 2", "Tier 3", "Tier 4" }, engines.Where(c => c.IsHeading).Select(c => c.Text));
            Assert.Equal(Enumerable.Range(0, 29), engines.Where(c => !c.IsHeading).Select(c => c.Value));
            Assert.Equal(new[] { "carEngineID 7 (7)", "Tier 2", "carEngineID 8 (8)" }, engines.Skip(8).Take(3).Select(c => c.Text));
            var batteries = CarEdit.Choices(save, Cat, "batteryID");
            Assert.Equal(new[] { "None (0)", "batteryID 1 (1)", "batteryID 2 (2)", "batteryID 3 (3)", "batteryID 4 (4)" }, batteries.Select(c => c.Text));
            Assert.Equal(new[] { "None (0)", "Tier 1", "waterTankID 1 (1)", "Tier 2", "waterTankID 2 (2)" }, CarEdit.Choices(save, Cat, "waterTankID").Take(5).Select(c => c.Text));
            Assert.Equal(new[] { "No tyre, on bricks (0)", "tyre 4 (1)", "tyre 5 (2)", "tyre 6 (3)" }, CarEdit.Choices(save, Cat, "flWheelID").Select(c => c.Text));
            Assert.Equal(new[] { "Soft", "Medium", "Hard" }, CarEdit.Choices(save, Cat, "frCompoundID").Select(c => c.Text));
            Assert.Equal(new[] { "none (0)", "flame (1)", "star (2)" }, CarEdit.Choices(save, Cat, CarEdit.Decal).Select(c => c.Text));
            Assert.All(CarEdit.Choices(save, Cat, CarEdit.Decal), c => Assert.False(c.IsHeading));
            Assert.Null(CarEdit.Choices(save, Cat, CarEdit.FuelAmount));
            Assert.Null(CarEdit.Choices(save, Cat, "roofRackInstalled"));
        }

        [Fact]
        public void A_choice_goes_to_its_change()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Int("flWheelID", 1), Int("flCompoundID", 1), Float("flWheelCondition", 1));

            CarEdit.Choose(save, Cat, "airFilterID", 22);
            CarEdit.Choose(save, Cat, "flCompoundID", 2);
            CarEdit.Choose(save, Cat, CarEdit.Decal, 1);

            Assert.Equal(220f, save.Get("airFilterCondition").AsFloat());
            Assert.Equal(2, save.Get("flCompoundID").AsInt());
            Assert.Equal(1, save.Get(CarEdit.Decal).AsInt());
            Assert.Throws<ArgumentException>(() => CarEdit.Choose(save, Cat, "moneyAmount", 1));
        }

        [Fact]
        public void A_value_of_another_type_is_left_as_it_is()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, Float("carEngineID", 2));

            Assert.Throws<ArgumentException>(() => CarEdit.SetPart(save, Cat, "carEngine", 1));
            Assert.Equal(2f, save.Get("carEngineID").AsFloat());
        }
    }
}
