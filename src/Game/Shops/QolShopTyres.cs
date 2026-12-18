using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Tyres in shops (docs/game/shops.md#tyres-in-shops).
    public static class QolShopTyres
    {
        const int OnRoad = 0, Wet = 1, OffRoad = 2;
        static readonly string[] KindNames = { "road", "wet", "off-road" };

        static readonly ModSwitch stock = new ModSwitch(ModKeys.ShopTyres);
        // Per kind: hardness (1..3) -> the prefab, from every Store seen. The tyre prefabs are the
        // same assets in every shop, so a prefab found in one shop can be spawned in another.
        static readonly Dictionary<int, GameObject>[] known =
            { new Dictionary<int, GameObject>(), new Dictionary<int, GameObject>(), new Dictionary<int, GameObject>() };
        static bool scanned;
        // Store instance id -> the hardness of that shop's tyres, the same for all three kinds.
        static readonly Dictionary<int, int> hardness = new Dictionary<int, int>();

        // "full": every place, all of one hardness per shop; "at least 1" keeps the game's pick per tyre.
        // Hard mode's rule replaces the setting while it is on (Hard mode locks this mod off anyway).
        static bool OneHardness
        {
            get
            {
                if (BigHardMode.On) { return BigHardModeRules.TyresOneHardness(BigHardMode.HardLevel); }
                return stock.Value == HelperShopRules.Full;
            }
        }

        // Prefix of Store.SpawnOnRoadTyres / SpawnWetTyres / SpawnOffRoadTyres. The three methods copy
        // the prefab array into a list and pick Random.Range(0, list.Count) for every tyre; with the
        // array reduced to the prefab of the shop's hardness, that pick can only give this prefab, even
        // where the shop's own array lacks it (the CSFR petrol station has one road tyre model).
        // Replacing the array is simpler and sturdier than answering the index roll, which cannot name
        // a prefab that is not in the list. Nothing else reads these arrays.
        public static void Tyres(Store store, int kind)
        {
            if (!OneHardness || (object)store == null) { return; }
            if (!scanned) { Scan(); }
            GameObject[] own = Prefabs(store, kind);
            Learn(kind, own);
            Transform[] places = Places(store, kind);
            if (places == null || places.Length == 0) { return; }   // this shop has no room for this kind
            int id = store.GetInstanceID();
            int h;
            if (!hardness.TryGetValue(id, out h)) { h = Random.Range(1, 4); hardness[id] = h; }
            GameObject prefab;
            if (!known[kind].TryGetValue(h, out prefab) || (object)prefab == null)
            {
                Log(Level.Warn, "Tyres in shops: no " + KindNames[kind] + " tyre of hardness " + h + " known; " + store.name + " keeps its own");
                return;
            }
            SetArray(store, kind, new[] { prefab });
            Log(Level.Info, "Shop " + store.name + ": " + KindNames[kind] + " tyres of hardness " + h);
        }

        // Replaces the roll Random.Range(0, places + 1) of the tyre count in the three methods
        // (max - 1 is the number of places); the game's roll is made in every position. The store
        // tells Hard mode a petrol station from a town shop.
        public static int TyreCount(int min, int max, Store store)
        {
            int roll = Random.Range(min, max);
            int hard;
            bool petrol = (object)store != null && HelperShopRules.IsPetrolStation(store.name);
            if (BigHardMode.ShopStock(BigHardModeRules.StockKind.Tyres, max - 1, petrol, out hard)) { return hard; }
            return HelperShopRules.Stock(stock.Value, roll, max - 1);
        }

        static void Scan()
        {
            scanned = true;
            Object[] stores = Resources.FindObjectsOfTypeAll(typeof(Store));
            foreach (Object o in stores)
            {
                Store s = o as Store;
                if ((object)s == null) { continue; }
                for (int kind = 0; kind < 3; kind++) { Learn(kind, Prefabs(s, kind)); }
            }
            Log(Level.Info, "Tyres in shops: " + stores.Length + " shops scanned, known hardness road " + known[OnRoad].Count + ", wet " + known[Wet].Count + ", off-road " + known[OffRoad].Count);
        }

        static void Learn(int kind, GameObject[] prefabs)
        {
            if (prefabs == null) { return; }
            foreach (GameObject p in prefabs)
            {
                if ((object)p == null) { continue; }
                int h = HelperShopRules.Hardness(p.name);
                if (h > 0 && !known[kind].ContainsKey(h)) { known[kind][h] = p; }
            }
        }

        static GameObject[] Prefabs(Store s, int kind) { return kind == OnRoad ? s.onRoadTyre : kind == Wet ? s.wetTyre : s.offRoadTyre; }
        static Transform[] Places(Store s, int kind) { return kind == OnRoad ? s.onRoadTyreSpawnLocs : kind == Wet ? s.wetTyreSpawnLocs : s.offRoadTyreSpawnLocs; }

        static void SetArray(Store s, int kind, GameObject[] value)
        {
            if (kind == OnRoad) { s.onRoadTyre = value; }
            else if (kind == Wet) { s.wetTyre = value; }
            else { s.offRoadTyre = value; }
        }
    }
}
