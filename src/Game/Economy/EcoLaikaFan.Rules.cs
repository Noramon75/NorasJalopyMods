using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NorasJalopyMods
{
    // Pure rules of Laika fan (docs/game/economy.md#laika-fan), engine-free so the app-side tests
    // can check them: the value of the car and the fan's offer, the price factor after the sales,
    // the sales file, and the offer's text.
    internal static class EcoLaikaFanRules
    {
        // The file of the sales in the mods' settings folder; the debug console build keeps its own.
        internal const string FileName = "laikafan.txt";
        internal const string DebugFileName = "laikafan-debug.txt";
        const string SalesKey = "sales";

        // The starter parts are index 1 of the car's part catalogues (CarPerformance.engineCatalogue
        // and the others; EngineComponent.loadID), the parts a new game fits.
        internal const int StarterLoadId = 1;

        // A part's sell value as the game computes it for its notepad price (ObjectPickup, from the
        // prefab's sell value): 0 when broken, 34 % below 34 % of its durability, 67 % between 34 %
        // and 67 %, else the full value, rounded to a whole number like Mathf.Round (halves to even).
        // The game leaves the value unchanged at exactly 34 % and between 67 % and full durability;
        // after the part's start that is the full value.
        internal static float SellValue(float original, float condition, float durability)
        {
            if (original <= 0f || condition <= 0f) { return 0f; }
            float low = durability * 0.34f, mid = durability * 0.67f;
            if (condition < low) { return (float)Math.Round(original * 0.34f, MidpointRounding.ToEven); }
            if (condition > low && condition < mid) { return (float)Math.Round(original * 0.67f, MidpointRounding.ToEven); }
            return original;
        }

        // The factor on the catalogue's part and extra prices after a number of sales: 100 %, then
        // 50 % more per sale.
        internal static decimal Factor(int sales)
        {
            return 1m + 0.5m * Math.Max(0, sales);
        }

        internal static int Percent(int sales)
        {
            return 100 + 50 * Math.Max(0, sales);
        }

        // The fan's level: 1 before the first sale, one more per sale (as the factor rises).
        internal static int Level(int sales)
        {
            return 1 + Math.Max(0, sales);
        }

        // The number of sales that gives a level (at least 0).
        internal static int SalesForLevel(int level)
        {
            return Math.Max(0, level - 1);
        }

        // The name line of his speech bubble: "Laika-Fan (Lv. 1)".
        internal static string NameText(int sales)
        {
            return "Laika-Fan (Lv. " + Level(sales) + ")";
        }

        // The fan pays half of the car's value, rounded down.
        internal static int Price(decimal value)
        {
            return value <= 0m ? 0 : (int)Math.Floor(value / 2m);
        }

        // An installed part or extra and what it is worth to the fan.
        internal sealed class Item
        {
            public string Name;
            public bool Extra;
            public decimal Value;
            public string Note = "";
        }

        // An installed part: the starter part is worth nothing, any other its sell value.
        internal static Item Part(string name, int loadId, float originalSell, float condition, float durability)
        {
            var item = new Item { Name = name };
            if (loadId == StarterLoadId) { item.Note = "original"; return item; }
            item.Value = (decimal)SellValue(originalSell, condition, durability);
            item.Note = "sell " + Num(originalSell) + ", condition " + Num(condition) + " of " + Num(durability);
            return item;
        }

        // A fitted extra at its catalogue price (no economy step, no fan factor).
        internal static Item ExtraItem(string name, float catalogue)
        {
            return new Item { Name = name, Extra = true, Value = catalogue > 0f ? (decimal)catalogue : 0m, Note = catalogue > 0f ? "" : "price not found" };
        }

        // The tool rack is bought level by level (the catalogue offers the next level for a fitted
        // rack), so a rack of level n has cost the prices of the levels 1 to n.
        internal static float ToolRackPrice(int level, float[] levelPrices)
        {
            float sum = 0f;
            for (int i = 0; i < level && levelPrices != null && i < levelPrices.Length; i++) { sum += Math.Max(0f, levelPrices[i]); }
            return sum;
        }

        internal sealed class Offer
        {
            public readonly List<Item> Items = new List<Item>();
            public bool Cargo;
            public int CargoCount;
            public decimal Value;
            public int Price;
        }

        internal static Offer Build(IEnumerable<Item> items, int cargo)
        {
            var offer = new Offer { Cargo = cargo > 0, CargoCount = cargo };
            foreach (Item item in items) { offer.Items.Add(item); offer.Value += item.Value; }
            offer.Price = Price(offer.Value);
            return offer;
        }

        // The fan's line in the speech bubble.
        internal static string OfferText(int price)
        {
            return "Nice Laika 601! Do you want to sell it? I'll pay " + price.ToString(CultureInfo.InvariantCulture) + ".";
        }

        // The question on the yes/no panel after his line (alone when No dialogs leaves the line out).
        internal static string QuestionText(int price)
        {
            return "Sell Laika for " + price.ToString(CultureInfo.InvariantCulture) + "? Cargo is lost and you get a new one.";
        }

        // The offer for the debug console: every item with its value, the sum, the price.
        internal static string Describe(Offer offer)
        {
            var sb = new StringBuilder();
            foreach (Item item in offer.Items)
            {
                sb.Append("\n  ").Append(item.Extra ? "extra " : "part ").Append(item.Name).Append(": ").Append(Num(item.Value));
                if (item.Note.Length > 0) { sb.Append(" (").Append(item.Note).Append(')'); }
            }
            sb.Append("\n  value ").Append(Num(offer.Value)).Append(", offer ").Append(offer.Price);
            sb.Append(offer.Price > 0 ? "" : " (no offer: nothing but original parts)");
            sb.Append("\n  cargo ").Append(offer.CargoCount);
            return sb.ToString();
        }

        // The sales file: "sales=<n>" with a comment line; unknown lines are ignored, a missing or
        // broken value counts as no sale.
        internal static int ParseSales(string text)
        {
            if (string.IsNullOrEmpty(text)) { return 0; }
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (line.StartsWith("#", StringComparison.Ordinal) || eq <= 0) { continue; }
                if (line.Substring(0, eq).Trim() != SalesKey) { continue; }
                int n;
                return int.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n > 0 ? n : 0;
            }
            return 0;
        }

        internal static string FormatSales(int sales)
        {
            return "# Laika fan: Laikas sold to the fan (the catalogue's parts and extras cost 50 % more per sale)\n"
                + SalesKey + "=" + Math.Max(0, sales).ToString(CultureInfo.InvariantCulture) + "\n";
        }

        // ---- The reset after a sale ----

        internal enum KeyOp { Int, Bool, Delete }

        // One change of a save key; Value is the int, or 0/1 for a bool.
        internal struct KeyChange
        {
            public string Key;
            public KeyOp Op;
            public int Value;

            public KeyChange(string key, KeyOp op, int value) { Key = key; Op = op; Value = value; }

            public override string ToString()
            {
                return Op == KeyOp.Delete ? Key + " deleted" : Key + " = " + (Op == KeyOp.Bool ? (Value != 0 ? "true" : "false") : Value.ToString(CultureInfo.InvariantCulture));
            }
        }

        // The save-key prefixes of the seven part slots (<prefix>ID, Condition, Purist).
        internal static readonly string[] PartSlots = { "carEngine", "ignitionCoil", "fuelTank", "carburettor", "airFilter", "waterTank", "battery" };
        internal static readonly string[] Wheels = { "fl", "fr", "rl", "rr" };
        internal static readonly string[] Extras = { "roofRack", "bullBar", "mudGuards", "dashUI", "lightRack", "toolRack" };

        // The keys that make the saved car a fresh Laika, written after the game's own save: every
        // part slot and wheel empty (ID 0, as the game saves an empty slot; its values deleted), the
        // extras unfitted (the game saves nothing for an extra that is not fitted), the right door
        // fitted but not repaired (dented), and the paint and sticker gone (a new game deletes
        // trabbiPaint.txt; without customDecal there is no sticker). The starter parts and tyres
        // the player rebuilds the car with are the ones in the home cabinets. Money, odometer,
        // statistics, story, and achievement keys are not among them.
        internal static List<KeyChange> ResetKeys()
        {
            var list = new List<KeyChange>();
            foreach (string slot in PartSlots)
            {
                list.Add(new KeyChange(slot + "ID", KeyOp.Int, 0));
                list.Add(new KeyChange(slot + "Condition", KeyOp.Delete, 0));
                list.Add(new KeyChange(slot + "Purist", KeyOp.Delete, 0));
            }
            list.Add(new KeyChange("fuelTankFuelAmount", KeyOp.Delete, 0));
            list.Add(new KeyChange("fuelTankFuelMix", KeyOp.Delete, 0));
            list.Add(new KeyChange("waterTankWaterCharges", KeyOp.Delete, 0));
            list.Add(new KeyChange("batteryCharges", KeyOp.Delete, 0));
            foreach (string wheel in Wheels)
            {
                list.Add(new KeyChange(wheel + "WheelID", KeyOp.Int, 0));
                list.Add(new KeyChange(wheel + "CompoundID", KeyOp.Delete, 0));
                list.Add(new KeyChange(wheel + "WheelCondition", KeyOp.Delete, 0));
                list.Add(new KeyChange(wheel + "TyrePurist", KeyOp.Delete, 0));
            }
            foreach (string extra in Extras)
            {
                list.Add(new KeyChange(extra + "Installed", KeyOp.Delete, 0));
                list.Add(new KeyChange(extra + "Weight", KeyOp.Delete, 0));
            }
            list.Add(new KeyChange("toolRackLevel", KeyOp.Delete, 0));
            list.Add(new KeyChange("doorFitted", KeyOp.Bool, 1));
            list.Add(new KeyChange("carDoorRepaired", KeyOp.Bool, 0));
            list.Add(new KeyChange("trabbiPaint.txt", KeyOp.Delete, 0));
            list.Add(new KeyChange("customDecal", KeyOp.Delete, 0));
            return list;
        }

        static string Num(decimal v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        static string Num(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
    }
}
