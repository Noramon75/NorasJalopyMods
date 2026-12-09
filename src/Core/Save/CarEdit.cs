using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core
{
    // Changes of the car that need the game's catalogue (GameCatalogue): the parts in the seven
    // slots, the tyres, the fluids and the battery charge up to the fitted part's capacity, the
    // extras with their weight, and the sticker. Each change writes what the game itself saves for
    // that state (mainMenu.SaveData), so the game loads it as if it had been built in the game.
    // Throws ArgumentException with a reason the app can show.
    public static class CarEdit
    {
        // The part slots: the prefix of their save keys (<prefix>ID, Condition, Purist).
        public static readonly IList<string> PartSlots = new[] { "carEngine", "ignitionCoil", "fuelTank", "carburettor", "airFilter", "waterTank", "battery" };

        public static readonly IList<string> Wheels = new[] { "fl", "fr", "rl", "rr" };

        // The extras by their ExtraComponent.componentID (the tool rack's levels are 5 to 7).
        public static readonly IList<string> Extras = new[] { "roofRack", "bullBar", "mudGuards", "dashUI", "lightRack", "toolRack" };

        public const string FuelAmount = "fuelTankFuelAmount";
        public const string FuelMix = "fuelTankFuelMix";
        public const string WaterCharges = "waterTankWaterCharges";
        public const string BatteryCharge = "batteryCharges";
        public const string ToolRackLevel = "toolRackLevel";
        public const string Decal = "customDecal";
        public const string DecalColor = "trabbiPaint.txt?tag=customDecalColor";

        // Whether the key is changed through this class (with a catalogue) instead of SaveEdit.
        public static bool Handles(string key)
        {
            if (key == FuelAmount || key == WaterCharges || key == BatteryCharge || key == ToolRackLevel || key == Decal) { return true; }
            if (PartSlots.Any(p => key == p + "ID")) { return true; }
            if (Wheels.Any(w => key == w + "WheelID" || key == w + "CompoundID")) { return true; }
            return Extras.Any(e => key == e + "Installed");
        }

        // ---- Parts ----

        // The part in a slot (0 = none). A new part comes as the game makes one: its full
        // durability as condition, not an original part; the fuel and water it holds are kept up
        // to the new capacity, the battery gets the charge of a new one. An empty slot keeps only
        // its ID, as the game saves it.
        public static void SetPart(SaveGame save, GameCatalogue cat, string slot, int id)
        {
            if (!PartSlots.Contains(slot)) { throw new ArgumentException("\"" + slot + "\" is no part slot."); }
            IList<GameCatalogue.Item> catalogue = cat.Parts[slot + "ID"];
            if (id < 0 || id >= catalogue.Count || (id > 0 && catalogue[id] == null)) { throw new ArgumentException("There is no part " + id + " for this slot."); }
            Es2Record oldWater = save.Get(WaterCharges), oldFuel = save.Get(FuelAmount);
            PutInt(save, slot + "ID", id);
            if (id == 0)
            {
                foreach (string key in Companions(slot)) { save.Delete(key); }
                return;
            }
            GameCatalogue.Item part = catalogue[id];
            PutFloat(save, slot + "Condition", part.Durability);
            PutBool(save, slot + "Purist", false);
            switch (slot)
            {
                case "fuelTank":
                    PutFloat(save, FuelAmount, Math.Min(FloatOf(oldFuel), part.FuelCapacity));
                    if (save.Get(FuelMix) == null) { PutInt(save, FuelMix, 0); }
                    break;
                case "waterTank":
                    // The game reads the charges of a fitted water tank without checking (a missing
                    // value stops the load), so they are always written.
                    PutInt(save, WaterCharges, Math.Min(IntOf(oldWater), part.WaterCharges));
                    break;
                case "battery":
                    PutFloat(save, BatteryCharge, part.Charge);
                    break;
            }
        }

        static IEnumerable<string> Companions(string slot)
        {
            yield return slot + "Condition";
            yield return slot + "Purist";
            if (slot == "fuelTank") { yield return FuelAmount; yield return FuelMix; }
            if (slot == "waterTank") { yield return WaterCharges; }
            if (slot == "battery") { yield return BatteryCharge; }
        }

        // The fitted part of a slot, or null (none, or an ID outside the catalogue).
        public static GameCatalogue.Item Fitted(SaveGame save, GameCatalogue cat, string slot)
        {
            int id = IntOf(save.Get(slot + "ID"));
            IList<GameCatalogue.Item> catalogue = cat.Parts[slot + "ID"];
            return id > 0 && id < catalogue.Count ? catalogue[id] : null;
        }

        // The most a condition can be: the durability of the fitted part or tyre; NaN when unknown.
        public static double MaxCondition(SaveGame save, GameCatalogue cat, string conditionKey)
        {
            foreach (string slot in PartSlots)
            {
                if (conditionKey == slot + "Condition") { return Fitted(save, cat, slot)?.Durability ?? double.NaN; }
            }
            foreach (string w in Wheels)
            {
                if (conditionKey == w + "WheelCondition") { return FittedTyre(save, cat, w)?.Durability ?? double.NaN; }
            }
            return double.NaN;
        }

        // The capacity of the fitted part for an amount key (fuel, water, battery charge); NaN without one.
        public static double Capacity(SaveGame save, GameCatalogue cat, string key)
        {
            switch (key)
            {
                case FuelAmount: return Fitted(save, cat, "fuelTank")?.FuelCapacity ?? double.NaN;
                case WaterCharges: return Fitted(save, cat, "waterTank")?.WaterCharges ?? double.NaN;
                case BatteryCharge: return Fitted(save, cat, "battery")?.Charge ?? double.NaN;
                default: return double.NaN;
            }
        }

        public static void SetAmount(SaveGame save, GameCatalogue cat, string key, double value)
        {
            double capacity = Capacity(save, cat, key);
            if (double.IsNaN(capacity)) { throw new ArgumentException("There is no part fitted that holds this."); }
            if (double.IsNaN(value) || value < 0 || value > capacity) { throw new ArgumentException("The amount goes from 0 to " + capacity + "."); }
            if (key == WaterCharges)
            {
                if (Math.Floor(value) != value) { throw new ArgumentException("Water charges are whole numbers."); }
                PutInt(save, key, (int)value);
            }
            else { PutFloat(save, key, (float)value); }
        }

        // A condition up to the durability of the fitted part or tyre.
        public static void SetCondition(SaveGame save, GameCatalogue cat, string key, float value)
        {
            double max = MaxCondition(save, cat, key);
            if (double.IsNaN(max)) { throw new ArgumentException("There is no part fitted for this condition."); }
            if (float.IsNaN(value) || value < 0 || value > max) { throw new ArgumentException("The condition goes from 0 to " + max + "."); }
            PutFloat(save, key, value);
        }

        // ---- Tyres ----

        // The tyre models of the catalogue's first block (1 road, 2 off-road, 3 wet); the compound
        // picks the block (CarPerformance.LoadTyreComponents). 0 is no tyre (bricks).
        public const int TyreModels = 3;

        public static GameCatalogue.Item FittedTyre(SaveGame save, GameCatalogue cat, string wheel)
        {
            int id = IntOf(save.Get(wheel + "WheelID"));
            if (id <= 0) { return null; }
            int c = IntOf(save.Get(wheel + "CompoundID"));
            int index = id + (c == 2 ? 3 : c == 3 ? 6 : 0);
            return index < cat.Tyres.Count ? cat.Tyres[index] : null;
        }

        // A tyre model on a wheel (0 = none, the car stands on bricks). A new tyre has its full
        // durability and is not an original tyre; the compound stays (soft when there is none).
        public static void SetTyre(SaveGame save, GameCatalogue cat, string wheel, int model)
        {
            if (!Wheels.Contains(wheel)) { throw new ArgumentException("\"" + wheel + "\" is no wheel."); }
            if (model < 0 || model > TyreModels) { throw new ArgumentException("There is no tyre " + model + "."); }
            PutInt(save, wheel + "WheelID", model);
            if (model == 0)
            {
                save.Delete(wheel + "CompoundID");
                save.Delete(wheel + "WheelCondition");
                save.Delete(wheel + "TyrePurist");
                return;
            }
            int c = IntOf(save.Get(wheel + "CompoundID"));
            if (c < 1 || c > 3) { PutInt(save, wheel + "CompoundID", 1); }
            PutFloat(save, wheel + "WheelCondition", FittedTyre(save, cat, wheel).Durability);
            PutBool(save, wheel + "TyrePurist", false);
        }

        // The compound (1 soft, 2 medium, 3 hard) of a fitted tyre; the condition stays up to the
        // durability of the tyre it makes.
        public static void SetCompound(SaveGame save, GameCatalogue cat, string wheel, int compound)
        {
            if (!Wheels.Contains(wheel)) { throw new ArgumentException("\"" + wheel + "\" is no wheel."); }
            if (compound < 1 || compound > 3) { throw new ArgumentException("The compound goes from 1 to 3."); }
            if (IntOf(save.Get(wheel + "WheelID")) <= 0) { throw new ArgumentException("There is no tyre on this wheel."); }
            PutInt(save, wheel + "CompoundID", compound);
            GameCatalogue.Item tyre = FittedTyre(save, cat, wheel);
            Es2Record condition = save.Get(wheel + "WheelCondition");
            if (tyre != null && condition != null && FloatOf(condition) > tyre.Durability) { PutFloat(save, wheel + "WheelCondition", tyre.Durability); }
        }

        // ---- Extras ----

        public static bool ExtraFitted(SaveGame save, string extra)
        {
            Es2Record r = save.Get(extra + "Installed");
            return r != null && r.IsSingle && r.Type == Es2ValueType.Boolean && r.AsBool();
        }

        // Fits an extra with the weight of its item (the tool rack at level 1), or takes it off:
        // the game saves nothing for an extra that is not fitted. Taking the roof rack off deletes
        // the items on it, as no roof is left to hold them.
        public static void SetExtra(SaveGame save, GameCatalogue cat, string extra, bool on)
        {
            int id = Extras.IndexOf(extra);
            if (id < 0) { throw new ArgumentException("\"" + extra + "\" is no extra."); }
            if (!on)
            {
                // What lies on the roof rack goes with it (the app asks first: HasItems).
                if (extra == "roofRack" && InventoryValues.HasItems(save, "roof")) { InventoryValues.RemoveContainer(save, cat, "roof"); }
                save.Delete(extra + "Installed");
                save.Delete(extra + "Weight");
                if (extra == "toolRack") { save.Delete(ToolRackLevel); }
                return;
            }
            PutBool(save, extra + "Installed", true);
            PutInt(save, extra + "Weight", ExtraWeight(cat, id));
            if (extra == "toolRack") { PutInt(save, ToolRackLevel, 1); }
        }

        // The tool rack's level (1-3) with the weight of that level's item, as the game saves it.
        public static void SetToolRackLevel(SaveGame save, GameCatalogue cat, int level)
        {
            if (level < 1 || level > 3) { throw new ArgumentException("The tool rack has levels 1 to 3."); }
            if (!ExtraFitted(save, "toolRack")) { throw new ArgumentException("The tool rack is not fitted."); }
            PutInt(save, ToolRackLevel, level);
            PutInt(save, "toolRackWeight", ExtraWeight(cat, 4 + level));
        }

        static int ExtraWeight(GameCatalogue cat, int componentId)
        {
            GameCatalogue.Item item = cat.Objects.FirstOrDefault(o => o != null && o.ExtraId == componentId);
            if (item == null) { throw new ArgumentException("The game's catalogue has no item for this extra."); }
            return (int)item.Weight;
        }

        // ---- Sticker ----

        // The sticker (0 = none). A sticker needs its colour beside it (the game reads it without
        // checking); a missing colour is written white.
        public static void SetDecal(SaveGame save, GameCatalogue cat, int id)
        {
            if (id < 0 || id >= cat.Decals.Count) { throw new ArgumentException("There is no sticker " + id + "."); }
            PutInt(save, Decal, id);
            if (id != 0 && save.Get(DecalColor) == null) { save.Set(DecalColor, Es2Record.Create("customDecalColor", new Es2Color(1, 1, 1, 1))); }
        }

        // ---- Choices ----

        // An entry of a list: a value with its name, or a heading that groups the values after it
        // (the tiers of a part list), which is not a value to choose.
        public sealed class Choice
        {
            public Choice(int value, string text, bool isHeading = false)
            {
                Value = value;
                Text = text;
                IsHeading = isHeading;
            }

            public int Value { get; }
            public string Text { get; }
            public bool IsHeading { get; }
        }

        // The values a key can take with their names, as the editor lists them: parts in ID order,
        // which is tier by tier in catalogue order, each tier under a heading; null for a key edited
        // as a number or a switch.
        public static IList<Choice> Choices(SaveGame save, GameCatalogue cat, string key)
        {
            Func<int, Choice> named = v => new Choice(v, cat.Describe(save, key, Es2Record.Create("", v)));
            if (PartSlots.Any(p => key == p + "ID"))
            {
                IList<GameCatalogue.Item> parts = cat.Parts[key];
                var list = new List<Choice> { named(0) };
                int tier = 0;
                for (int id = 1; id < parts.Count; id++)
                {
                    if (parts[id] == null) { continue; }
                    if (parts[id].Tier != tier)
                    {
                        tier = parts[id].Tier;
                        list.Add(new Choice(-1, "Tier " + tier, true));
                    }
                    list.Add(named(id));
                }
                return list;
            }
            if (Wheels.Any(w => key == w + "WheelID")) { return Enumerable.Range(0, TyreModels + 1).Select(named).ToList(); }
            if (Wheels.Any(w => key == w + "CompoundID")) { return Enumerable.Range(1, 3).Select(named).ToList(); }
            if (key == Decal) { return Enumerable.Range(0, cat.Decals.Count).Select(named).ToList(); }
            if (key == ToolRackLevel) { return Enumerable.Range(1, 3).Select(l => new Choice(l, "Level " + l)).ToList(); }
            return null;
        }

        // Applies a choice of Choices.
        public static void Choose(SaveGame save, GameCatalogue cat, string key, int value)
        {
            string slot = PartSlots.FirstOrDefault(p => key == p + "ID");
            if (slot != null) { SetPart(save, cat, slot, value); return; }
            string wheel = Wheels.FirstOrDefault(w => key == w + "WheelID");
            if (wheel != null) { SetTyre(save, cat, wheel, value); return; }
            wheel = Wheels.FirstOrDefault(w => key == w + "CompoundID");
            if (wheel != null) { SetCompound(save, cat, wheel, value); return; }
            if (key == Decal) { SetDecal(save, cat, value); return; }
            if (key == ToolRackLevel) { SetToolRackLevel(save, cat, value); return; }
            throw new ArgumentException(key + " is no choice of the car.");
        }

        // ---- Helpers ----

        static int IntOf(Es2Record r) => r != null && r.IsSingle && r.Type == Es2ValueType.Int32 ? r.AsInt() : 0;

        static float FloatOf(Es2Record r) => r != null && r.IsSingle && r.Type == Es2ValueType.Single ? r.AsFloat() : 0f;

        static void PutInt(SaveGame save, string key, int value) => Put(save, key, Es2ValueType.Int32, r => r.With(value), () => Es2Record.Create("", value));

        static void PutFloat(SaveGame save, string key, float value) => Put(save, key, Es2ValueType.Single, r => r.With(value), () => Es2Record.Create("", value));

        static void PutBool(SaveGame save, string key, bool value) => Put(save, key, Es2ValueType.Boolean, r => r.With(value), () => Es2Record.Create("", value));

        // Keys of these changes are single values in files of their own (no "?tag=").
        static void Put(SaveGame save, string key, Es2ValueType type, Func<Es2Record, Es2Record> change, Func<Es2Record> create)
        {
            Es2Record old = save.Get(key);
            if (old != null && (!old.IsSingle || old.Type != type)) { throw new ArgumentException(key + " is stored as another type than the game reads; it is left as it is."); }
            save.Set(key, old != null ? change(old) : create());
        }
    }
}
