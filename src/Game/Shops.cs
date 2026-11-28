using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // Shop mods (docs/shops.md): Four tyres per kind and Shops buy every good.
    public static class Shops
    {
        const int OnRoad = 0, Wet = 1, OffRoad = 2;
        static readonly string[] KindNames = { "road", "wet", "off-road" };

        static bool? fourTyres;
        static bool? buyAll;
        // Per kind: hardness (1..3) -> the prefab, from every Store seen. The tyre prefabs are the
        // same assets in every shop, so a prefab found in one shop can be spawned in another.
        static readonly Dictionary<int, GameObject>[] known =
            { new Dictionary<int, GameObject>(), new Dictionary<int, GameObject>(), new Dictionary<int, GameObject>() };
        static bool scanned;
        // Store instance id -> the hardness of that shop's tyres, the same for all three kinds.
        static readonly Dictionary<int, int> hardness = new Dictionary<int, int>();

        static bool FourTyres
        {
            get
            {
                if (fourTyres == null) { fourTyres = Settings.On(ModKeys.FourTyresPerKind); }
                return fourTyres.Value;
            }
        }

        // Prefix of Store.SpawnOnRoadTyres / SpawnWetTyres / SpawnOffRoadTyres. The three methods copy
        // the prefab array into a list and pick Random.Range(0, list.Count) for every tyre; with the
        // array reduced to the prefab of the shop's hardness, that pick can only give this prefab, even
        // where the shop's own array lacks it (the CSFR petrol station has one road tyre model).
        // Replacing the array is simpler and sturdier than answering the index roll, which cannot name
        // a prefab that is not in the list. Nothing else reads these arrays (user request, 2026-11-28).
        public static void Tyres(Store store, int kind)
        {
            if (!FourTyres || (object)store == null) { return; }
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
                Settings.Log("four tyres: no " + KindNames[kind] + " tyre of hardness " + h + " known; " + store.name + " keeps its own");
                return;
            }
            SetArray(store, kind, new[] { prefab });
            Messages.Show(ModKeys.FourTyresPerKind, "Shop " + store.name + ": " + KindNames[kind] + " tyres of hardness " + h);
        }

        // Replaces the roll Random.Range(min, places + 1) of the tyre count in the three methods.
        public static int TyreCount(int min, int max)
        {
            if (!FourTyres) { return Random.Range(min, max); }
            return ShopRules.TyreCount(max);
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
            Settings.Log("four tyres: " + stores.Length + " shops scanned, known hardness road " + known[OnRoad].Count + ", wet " + known[Wet].Count + ", off-road " + known[OffRoad].Count);
        }

        static void Learn(int kind, GameObject[] prefabs)
        {
            if (prefabs == null) { return; }
            foreach (GameObject p in prefabs)
            {
                if ((object)p == null) { continue; }
                int h = ShopRules.Hardness(p.name);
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

        static bool BuyAll
        {
            get
            {
                if (buyAll == null) { buyAll = Settings.On(ModKeys.ShopsBuyEverything); }
                return buyAll.Value;
            }
        }

        // Replaces every read of ObjectPickup.sellValue in Shop (the "we don't buy that" check, the
        // liquidity check, the sum the player is paid), in DragRigidbody (the notepad's sell line and its
        // colour) and in the Director's sold-goods log, so all of them see the same value. The game sets
        // sellValue to 0 for goods it does not buy (engine parts at condition 0, empty water bottles and
        // fuel cans); the shop refuses those at "sellValue == 0". With the mod such a good has the lowest
        // value of the rule in ShopRules.SellValue instead (user, 2026-11-28). The field itself is not
        // changed, so the game's own tiers and the other mods that read it stay as they are.
        // End of Store.SpawnSupplies: the shelf card "(X)" (saleSigns[0], named BannedCard in the scene
        // data) marks the good the shop has no stock of. With Shops buy every good or No illegal goods
        // it is hidden (user, 2026-11-28: "das (X) soll nicht mehr angezeigt werden").
        public static void AfterSupplies(Store store)
        {
            if ((object)store == null || (!BuyAll && !Settings.On(ModKeys.NoIllegalGoods))) { return; }
            try
            {
                GameObject[] signs = store.saleSigns;
                if (signs == null || signs.Length == 0 || signs[0] == null || !signs[0].activeSelf) { return; }
                signs[0].SetActive(false);
                Messages.Show(ModKeys.ShopsBuyEverything + ".Card", "Shops: banned card on the shelf hidden");
            }
            catch (System.Exception e) { Settings.Log("banned card: " + e.Message); }
        }

        public static float SellValue(ObjectPickup pickup)
        {
            if ((object)pickup == null) { return 0f; }
            float sell = pickup.sellValue;
            if (!BuyAll || sell > 0f) { return sell; }
            float value = ShopRules.SellValue(sell, pickup.originalSellValue, pickup.buyValue);
            Messages.Show(ModKeys.ShopsBuyEverything, "Shops buy every good: " + pickup.name + " is worth " + value);
            return value;
        }
    }
}
