using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core
{
    // The values the inventories share in inventorySave.txt. Each container (boot, roof, the five
    // home storages) saves its item IDs in lists of its own, one per slot class, but the per-item
    // values go into lists all containers share: conditions, water charges, bottle and can levels,
    // battery charges, tank fuel, and the baskets with their contents. mainMenu.SaveInventory and
    // SaveHome<n>Inventory append to them container by container (boot, roof, home 1 to 5), and
    // the loaders take them from the front in the same order. So a container's values are one
    // block in each shared list, after those of the containers before it.
    //
    // Which values an item adds depends on the slot class it lies in and on its prefab (the
    // writers test the EngineComponent, the water charges, the battery flag, the fuel capacity,
    // and the IDs 157 oil bottle, 158 fuel can, 159 water bottle, 210 basket). RemoveContainer
    // counts every container by these rules and changes nothing when a shared list is shorter than
    // the items need. A list may be longer: without the fix ItemStateSaveFix each save of a session
    // repeats the values of the saves before it, and the loader leaves what is left unread; these
    // values stay as they are.
    public static class InventoryValues
    {
        public const string File = "inventorySave.txt";

        public static readonly IList<string> Containers = new[] { "boot", "roof", "home1", "home2", "home3", "home4", "home5" };

        // The slot classes in the order the writers walk them; "" is the single slots, "Tyres" the
        // wheel holders.
        static readonly string[] Classes = { "", "3x2x1", "2x2x1", "2x1x2", "2x2x2", "2x2x3", "3x2x3", "4x2x2", "4x2x3", "4x1x1", "4x2x1", "2x1x3", "Tyres" };

        // The shared lists, with the pairs that grow together (fuel cans: level and mix; tanks: fuel and mix).
        const string Conditions = "componentConditions", Waters = "componentWaters", WaterBottles = "waterBottleLevels", OilBottles = "oilBottleLevels",
            FuelCans = "fuelCanLevels", FuelCanMixes = "fuelCanMixs", Charges = "componentCharges", Fuels = "componentFuels", FuelMixes = "componentFuelMixs",
            Baskets = "currentBasketsInInventory", BasketItems = "basketInventorySaveList";

        static readonly string[] Shared = { Conditions, Waters, WaterBottles, OilBottles, FuelCans, FuelCanMixes, Charges, Fuels, FuelMixes, Baskets, BasketItems };

        const int OilBottle = 157, FuelCan = 158, WaterBottle = 159, Basket = 210;

        static string Key(string tag) => File + "?tag=" + tag;

        static string ItemList(string container, string cls) =>
            container + (cls.Length == 0 ? "InventorySaveList" : "InventorySaveLists" + cls);

        static IList<int> Ints(SaveGame save, string tag)
        {
            Es2Record r = save.Get(Key(tag));
            if (r == null) { return new int[0]; }
            if (!r.IsList || r.Type != Es2ValueType.Int32) { throw Refuse(tag + " is not a list of whole numbers"); }
            return r.AsIntList();
        }

        static int Length(SaveGame save, string tag)
        {
            Es2Record r = save.Get(Key(tag));
            if (r == null) { return 0; }
            if (!r.IsList) { throw Refuse(tag + " is not a list"); }
            return r.Type == Es2ValueType.Single ? r.AsFloatList().Count : r.AsIntList().Count;
        }

        public static bool HasItems(SaveGame save, string container) =>
            Classes.Any(c => save.Get(Key(ItemList(container, c))) is Es2Record r && r.IsList && r.Type == Es2ValueType.Int32 && r.AsIntList().Count > 0);

        // The number of entries a container adds to each shared list. basketsBefore and
        // contentsBefore: the baskets and basket items of the containers before it.
        static Dictionary<string, int> Count(SaveGame save, GameCatalogue cat, string container, int basketsBefore, int contentsBefore)
        {
            var n = Shared.ToDictionary(s => s, s => 0, StringComparer.Ordinal);
            IList<int> basketSizes = Ints(save, Baskets);
            IList<int> contents = Ints(save, BasketItems);
            foreach (string cls in Classes)
            {
                foreach (int id in Ints(save, ItemList(container, cls)))
                {
                    GameCatalogue.Item item = ItemOf(cat, id);
                    if (cls == "Tyres") { n[Conditions]++; continue; }
                    if (cls == "3x2x3")
                    {
                        if (id != Basket) { continue; }
                        int basket = basketsBefore + n[Baskets];
                        if (basket >= basketSizes.Count) { throw Refuse("a basket has no entry in " + Baskets); }
                        n[Baskets]++;
                        for (int k = 0; k < basketSizes[basket]; k++)
                        {
                            int at = contentsBefore + n[BasketItems];
                            if (at >= contents.Count) { throw Refuse("a basket's items are missing in " + BasketItems); }
                            n[BasketItems]++;
                            GameCatalogue.Item inner = ItemOf(cat, contents[at]);
                            Add(n, inner.SlotClass, inner, contents[at]);
                        }
                        continue;
                    }
                    Add(n, cls, item, id);
                }
            }
            return n;
        }

        // The values one item adds in a slot class (SaveInventory per class; the baskets hold the
        // classes "", 2x2x1, 2x2x2, 2x2x3, and 2x1x2 with the same rules).
        static void Add(Dictionary<string, int> n, string cls, GameCatalogue.Item item, int id)
        {
            switch (cls)
            {
                case "":
                    if (item.IsPart) { n[Conditions]++; }
                    if (item.IsPart && item.WaterCharges > 0) { n[Waters]++; }
                    if (id == WaterBottle) { n[WaterBottles]++; }
                    if (id == OilBottle) { n[OilBottles]++; }
                    break;
                case "3x2x1":
                    if (item.IsPart) { n[Conditions]++; }
                    break;
                case "2x2x1":
                case "2x2x2":
                    if (item.IsPart) { n[Conditions]++; }
                    if (item.IsPart && item.WaterCharges > 0) { n[Waters]++; }
                    break;
                case "2x2x3":
                    if (item.IsPart) { n[Conditions]++; }
                    if (id == FuelCan) { n[FuelCans]++; n[FuelCanMixes]++; }
                    if (item.IsPart && item.IsBattery) { n[Charges]++; }
                    break;
                case "4x2x3":
                    if (item.IsPart) { n[Conditions]++; }
                    if (item.IsPart && item.FuelCapacity > 0) { n[Fuels]++; n[FuelMixes]++; }
                    break;
            }
        }

        static GameCatalogue.Item ItemOf(GameCatalogue cat, int id)
        {
            if (id < 0 || id >= cat.Objects.Count || cat.Objects[id] == null) { throw Refuse("item " + id + " is not in the game's catalogue"); }
            return cat.Objects[id];
        }

        static ArgumentException Refuse(string why) =>
            new ArgumentException("The items cannot be told apart in the shared value lists of the inventories (" + why + "); nothing was changed.");

        // Deletes a container's items with their values in the shared lists, so the game loads the
        // other containers as before. Throws ArgumentException, with nothing changed, when the
        // save's lists are too short for its items by the writers' rules.
        public static void RemoveContainer(SaveGame save, GameCatalogue cat, string container)
        {
            int index = Containers.IndexOf(container);
            if (index < 0) { throw new ArgumentException("\"" + container + "\" is no inventory."); }
            var before = Shared.ToDictionary(s => s, s => 0, StringComparer.Ordinal);
            var total = Shared.ToDictionary(s => s, s => 0, StringComparer.Ordinal);
            Dictionary<string, int> own = null;
            foreach (string c in Containers)
            {
                Dictionary<string, int> n = Count(save, cat, c, total[Baskets], total[BasketItems]);
                if (c == container) { own = n; foreach (string s in Shared) { before[s] = total[s]; } }
                foreach (string s in Shared) { total[s] += n[s]; }
            }
            foreach (string s in Shared)
            {
                int length = Length(save, s);
                if (length < total[s]) { throw Refuse(s + " holds " + length + " values, the items need " + total[s]); }
            }

            foreach (string s in Shared)
            {
                if (own[s] == 0) { continue; }
                Es2Record r = save.Get(Key(s));
                Es2Record rest = r.Type == Es2ValueType.Single
                    ? r.With(Cut(r.AsFloatList(), before[s], own[s]))
                    : r.With(Cut(r.AsIntList(), before[s], own[s]));
                if (Length(rest) == 0) { save.Delete(Key(s)); }
                else { save.Set(Key(s), rest); }
            }
            Es2File file = save.GetFile(File);
            foreach (Es2Record r in file.Records.ToList())
            {
                // The item and position lists and the trade-good origins; homes also keep an
                // InventoryInstalled flag, which stays.
                if (r.Tag.StartsWith(container + "InventorySave", StringComparison.Ordinal)
                    || r.Tag.StartsWith(container + "InventoryTradeGoods", StringComparison.Ordinal)) { save.Delete(Key(r.Tag)); }
            }
        }

        static IList<T> Cut<T>(IList<T> list, int from, int count) => list.Take(from).Concat(list.Skip(from + count)).ToList();

        static int Length(Es2Record r) => r.Type == Es2ValueType.Single ? r.AsFloatList().Count : r.AsIntList().Count;
    }
}
