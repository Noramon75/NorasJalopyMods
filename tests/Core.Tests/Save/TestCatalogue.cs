using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // A small game catalogue for the car and inventory edits, built in memory instead of read from
    // the game's data files.
    internal static class TestCatalogue
    {
        public const int SinglePart = 1, Battery = 2, Tank = 3, Tyre = 4, WaterTank = 5, Plain = 6;
        public const int OilBottle = 157, FuelCan = 158, WaterBottle = 159, Basket = 210;
        public const int RoofRack = 170, BullBar = 171, ToolRack1 = 175, ToolRack2 = 176, ToolRack3 = 177;

        static GameCatalogue.Item Item(string name, string slotClass, bool part = false) =>
            new GameCatalogue.Item(name, false) { SlotClass = slotClass, IsPart = part };

        // Part catalogues: 29 entries (index 0 empty) for most slots, 5 for the water tank and the battery.
        static IList<GameCatalogue.Item> Parts(string slot)
        {
            int count = slot == "waterTankID" || slot == "batteryID" ? 5 : 29;
            return Enumerable.Range(0, count).Select(id => id == 0 ? null : new GameCatalogue.Item(slot + " " + id, false)
            {
                IsPart = true,
                Durability = 10 * id,
                FuelCapacity = slot == "fuelTankID" ? 20 + id : 0,
                WaterCharges = slot == "waterTankID" ? 2 + id : 0,
                Charge = slot == "batteryID" ? 100 + id : 0,
                IsBattery = slot == "batteryID",
                Tier = count == 29 ? (id - 1) / 7 + 1 : slot == "waterTankID" ? id : 0,
            }).ToList();
        }

        public static GameCatalogue Create()
        {
            var objects = new GameCatalogue.Item[224];
            objects[SinglePart] = new GameCatalogue.Item("radiator", false) { SlotClass = "", IsPart = true, WaterCharges = 3 };
            objects[Battery] = new GameCatalogue.Item("battery", false) { SlotClass = "2x2x3", IsPart = true, IsBattery = true };
            objects[Tank] = new GameCatalogue.Item("tank", false) { SlotClass = "4x2x3", IsPart = true, FuelCapacity = 20 };
            objects[Tyre] = Item("tyre", null, true);
            objects[WaterTank] = new GameCatalogue.Item("water tank", false) { SlotClass = "2x2x2", IsPart = true, WaterCharges = 4 };
            objects[Plain] = Item("crate", "3x2x1");
            objects[OilBottle] = Item("oil", "");
            objects[FuelCan] = Item("fuel can", "2x2x3");
            objects[WaterBottle] = Item("water", "");
            objects[Basket] = Item(null, "3x2x3");
            objects[RoofRack] = new GameCatalogue.Item("roof rack", false) { IsPart = true, ExtraId = 0, Weight = 12 };
            objects[BullBar] = new GameCatalogue.Item("bull bar", false) { IsPart = true, ExtraId = 1, Weight = 30 };
            objects[ToolRack1] = new GameCatalogue.Item("tool rack 1", false) { IsPart = true, ExtraId = 5, Weight = 5 };
            objects[ToolRack2] = new GameCatalogue.Item("tool rack 2", false) { IsPart = true, ExtraId = 6, Weight = 8 };
            objects[ToolRack3] = new GameCatalogue.Item("tool rack 3", false) { IsPart = true, ExtraId = 7, Weight = 11 };
            var tyres = new GameCatalogue.Item[10];
            for (int i = 1; i < 10; i++) { tyres[i] = new GameCatalogue.Item("tyre " + i, false) { IsPart = true, Durability = 100 + 10 * i }; }
            return new GameCatalogue(
                GameCatalogue.PartCatalogues.ToDictionary(p => p.Key, p => Parts(p.Key)),
                tyres,
                new[] { "Soft", "Medium", "Hard" },
                objects,
                new[] { "none", "flame", "star" },
                new string[0],
                new string[0]);
        }

        public static SaveGame Save(TempDir dir, params (string Key, Es2Record Record)[] entries)
        {
            string saves = dir.Sub("saves");
            Directory.CreateDirectory(saves);
            SaveGame save = SaveGame.Load(saves);
            foreach (var e in entries) { save.Set(e.Key, e.Record); }
            return save;
        }

        public static string Inv(string tag) => InventoryValues.File + "?tag=" + tag;

        public static (string, Es2Record) Ints(string tag, params int[] values) => (Inv(tag), Es2Record.Create(tag, values));

        public static (string, Es2Record) Floats(string tag, params float[] values) => (Inv(tag), Es2Record.Create(tag, values));
    }
}
