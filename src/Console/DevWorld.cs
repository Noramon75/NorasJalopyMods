using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: lists of the world and its shops ("route", "route reroll", "shop", "shop
    // store", "shop store prices", "shop laika", "shop pump", "route stop", "route wrecks", "route crates", "world doors", "item
    // notepad"). One line per object, at most MaxLines
    // lines. Positions are world coordinates as "state" prints them; distances are game units (about
    // 2.5 per metre).
    //
    // Where the values live (game 1.0): the travel book's three routes are the MapRelay objects
    // RouteGenerator.mapText1..3 (distance in segments, mapIsLocked) with routeNDistance,
    // routeNStopOff (the index into the stop-off prefabs, the kind comes from StopOffs) and
    // routeNStopOffPoint on the generator; the weather and road of a route are the private fields
    // routeNWeatherCode and routeNRoadCode (read by reflection; currentWeatherCondition and
    // currentRoadCondition only hold the chosen route's). A shop is a Store (its goods are
    // ObjectPickup objects below it that are not yet purchased) with a Shop beside it. The Laika
    // shop's offers are the *Selected lists of its EngineComponentsCataloguePage (see Laika). Wrecks
    // are abandonCar objects (parts and tyres are children; boot items lie loose), crates BoxLogic
    // objects (opened once debugOpen is set) or locked crates (padLock; the crate keeps its
    // rigidbody until the crowbar breaks the lock), doors EnvironmentDoors.
    internal static class DevWorld
    {
        const int MaxLines = 15;
        // How far "shop store" looks for a shop and "world doors" for doors, in game units.
        const float ShopRange = 40f;
        const float DoorRange = 30f;
        static readonly string[] CrateGoods = { "alcohol", "pharmaceuticals", "machine parts", "textiles", "tobacco", "munitions" };
        static readonly string[] TyreKinds = { "road", "wet", "off-road" };
        static RigidbodyController playerCache;

        // The travel book's routes: number, length, stop-off, weather, road, locked.
        internal static string Map()
        {
            RouteGenerator g = Scene.Route();
            if (g == null) { return "no route generator"; }
            var sb = new StringBuilder();
            sb.Append("level ").Append(g.routeLevel).Append(g.drivingTowardsHome ? " (home)" : " (out)")
                .Append(", ").Append(g.routeGenerated ? "route " + g.routeChosen + " chosen" : "no route chosen");
            for (int n = 1; n <= 3; n++)
            {
                GameObject text = n == 1 ? g.mapText1 : n == 2 ? g.mapText2 : g.mapText3;
                MapRelay relay = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                sb.Append("\nroute ").Append(n).Append(": ");
                if (relay == null) { sb.Append("no map page"); continue; }
                if (relay.distance <= 0) { sb.Append("none"); continue; }
                int stopIndex = n == 1 ? g.route1StopOff : n == 2 ? g.route2StopOff : g.route3StopOff;
                int stopPoint = n == 1 ? g.route1StopOffPoint : n == 2 ? g.route2StopOffPoint : g.route3StopOffPoint;
                int kind = StopOffs.Kind(g, stopIndex);
                // Stop point 0 on a longer route: Hard mode removed the stop-off (BigHardMode.StopOffs).
                bool stop = relay.distance > 3 && stopPoint > 0;
                sb.Append(relay.distance).Append(" segments ").Append(relay.distance * InfoStrings.KmPerSegment).Append(" km, ")
                    .Append(stop ? InfoStrings.StopOff(relay.distance, kind) : "no stop");
                if (stop) { sb.Append(" in segment ").Append(stopPoint + 1).Append(" (index ").Append(stopIndex).Append(")"); }
                sb.Append(", ").Append(InfoStrings.Weather(Private(g, "route" + n + "WeatherCode")))
                    .Append(", ").Append(InfoStrings.Road(Private(g, "route" + n + "RoadCode")))
                    .Append(relay.mapIsLocked ? ", locked" : "");
            }
            return sb.ToString();
        }

        // The game's own roll of the map (RouteGenerator.RouteDistances and the chain behind it:
        // lengths, road, weather, stop-offs, and the map texts), only while no route is chosen.
        internal static string Reroll()
        {
            RouteGenerator g = Scene.Route();
            if (g == null) { return "no route generator"; }
            if (g.routeGenerated) { return "a route is chosen already (" + g.routeChosen + ")"; }
            if (g.routeLevel >= 6 && !g.drivingTowardsHome) { return "Istanbul has no way onwards"; }
            if (g.routeLevel <= 0 && g.drivingTowardsHome) { return "Berlin has no way back"; }
            g.RouteDistances();
            return "rerolled\n" + Map();
        }

        // The nearest shop's goods within ShopRange: tyres by kind and hardness, the rest by name.
        static int Len(Array a) { return a == null ? 0 : a.Length; }
        static int Len<T>(List<T> l) { return l == null ? 0 : l.Count; }
        static int[] ToArray(IEnumerable<int> values) { return new List<int>(values).ToArray(); }

        internal static string Goods(string[] a)
        {
            Vector3 from = PlayerPosition();
            float distance;
            // The Store (goods and spawning) need not sit near its counter: found through the nearest
            // Shop (Store.shop), else as the nearest Store.
            Store store = null;
            Component counter = Nearest(typeof(Shop), from, ShopRange, out distance);
            if (counter != null)
            {
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Store)))
                {
                    GameObject owner = ((Store)o).shop;
                    if (owner != null && (owner == counter.gameObject || counter.transform.IsChildOf(owner.transform) || owner.transform.IsChildOf(counter.transform))) { store = (Store)o; break; }
                }
            }
            if (store == null) { store = Nearest(typeof(Store), from, ShopRange, out distance) as Store; }
            if (store == null) { return "no shop within " + ShopRange + " units"; }
            Shop shop = store.shop == null ? null : store.shop.GetComponent(typeof(Shop)) as Shop;
            // "shop store cash [n]": the till the shop pays the player's sales from (Shop.shopCash, 200
            // to 600 in the game); read alone, or set before the list.
            if (a.Length == 2 && a[1].ToLowerInvariant() == "prices") { return TradePrices(store, distance); }
            if (a.Length > 1)
            {
                if (a[1].ToLowerInvariant() != "cash" || a.Length > 3) { return DevHelp.Usage("shop store"); }
                if (shop == null) { return "the shop has no Shop script"; }
                if (a.Length == 2) { return store.name + " cash " + Num(shop.shopCash) + ", in the counter " + Num(shop.totalPrice); }
                float cash;
                if (!float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out cash)) { return "not a number: " + a[2]; }
                shop.shopCash = cash;
            }
            var groups = new Dictionary<string, Good>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                ObjectPickup p = (ObjectPickup)o;
                if (p.isPurchased || !(p.transform.IsChildOf(store.transform) || p.store == store.transform)) { continue; }
                EngineComponent engine = p.GetComponent(typeof(EngineComponent)) as EngineComponent;
                bool tyre = IsTyre(engine);
                int hardness = tyre ? Hardness(p.name, engine) : 0;
                string key = tyre ? "tyre " + (engine != null ? engine.tyreType : -1) + " " + hardness : p.name;
                Good good;
                if (!groups.TryGetValue(key, out good))
                {
                    good = new Good();
                    good.Name = tyre ? "tyres " + (engine != null && engine.tyreType >= 0 && engine.tyreType < TyreKinds.Length ? TyreKinds[engine.tyreType] : "?") + " hardness " + hardness : p.name;
                    good.Tyre = tyre;
                    good.Buy = p.buyValue > 0f ? p.buyValue : p.shopValue;
                    good.Sell = p.sellValue;
                    good.TradeGood = p.isTradeGood ? p.supplyNumber : -1;
                    groups[key] = good;
                }
                good.Count++;
            }
            var list = new List<Good>(groups.Values);
            list.Sort((x, y) => x.Tyre != y.Tyre ? (x.Tyre ? -1 : 1) : string.Compare(x.Name, y.Name, StringComparison.Ordinal));
            var sb = new StringBuilder();
            sb.Append(shop != null && IsPetrol(shop) ? "petrol station " : "shop ").Append(store.transform.root == store.transform ? store.name : store.transform.root.name + "/" + store.name)
                .Append(" at ").Append(DevCommands.At(store.transform.position)).Append(", ").Append(distance.ToString("0", CultureInfo.InvariantCulture))
                .Append(" units, country ").Append(store.countryCode).Append(", ").Append(list.Count).Append(" kinds");
            // The till and the sum in the shop's counter (negative: the shop owes the player that much for goods it bought).
            if (shop != null) { sb.Append("\ntill: shop cash ").Append(Num(shop.shopCash)).Append(", total price ").Append(Num(shop.totalPrice)); }
            // The places per kind (what the shop stock switches fill at "full") and the trade goods' tiers.
            sb.Append("\nplaces: petrol cans ").Append(Len(store.gasCanSpawnLocs)).Append(", repair kits ").Append(Len(store.repairKitSpawnLocs))
                .Append(", tyre repair kits ").Append(Len(store.tyreRepairKitSpawnLocs)).Append(", water ").Append(Len(store.waterSpawnLocs)).Append(" (game ").Append(store.waterMin).Append("..").Append(store.waterMax - 1)
                .Append("), oil ").Append(Len(store.oilSpawnLocs)).Append(" (game ").Append(store.oilMin).Append("..").Append(store.oilMax - 1)
                .Append("), tyres road ").Append(Len(store.onRoadTyreSpawnLocs)).Append(" wet ").Append(Len(store.wetTyreSpawnLocs)).Append(" off-road ").Append(Len(store.offRoadTyreSpawnLocs))
                .Append(", goods ").Append(Len(store.supplySpawnLocs1)).Append('/').Append(Len(store.supplySpawnLocs2)).Append('/').Append(Len(store.supplySpawnLocs3))
                .Append('/').Append(Len(store.supplySpawnLocs4)).Append('/').Append(Len(store.supplySpawnLocs5)).Append('/').Append(Len(store.supplySpawnLocs6))
                .Append(" tiers ").Append(store.supplyCatalogueState == null ? "-" : string.Join("/", Array.ConvertAll(ToArray(store.supplyCatalogueState), x => x.ToString(CultureInfo.InvariantCulture))));
            // The goods taken from the shelves and not yet paid (Store.unPaidCatalogue) and the gate,
            // as Store.GateCheck reads them: per entry the name, whether it is paid, and where it is.
            sb.Append("\nunpaid list: ").Append(Len(store.unPaidCatalogue)).Append(", gate ").Append(store.gateClosed ? "closed" : "open");
            for (int i = 0; store.unPaidCatalogue != null && i < store.unPaidCatalogue.Count; i++)
            {
                GameObject entry = store.unPaidCatalogue[i];
                ObjectPickup item = entry == null ? null : entry.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                sb.Append(i == 0 ? " [" : ", ").Append(entry == null ? "destroyed" : entry.name)
                    .Append(item != null && item.isPurchased ? " paid" : " unpaid")
                    .Append(entry != null && entry.transform.parent != null ? " in " + entry.transform.parent.name : "");
                if (i == store.unPaidCatalogue.Count - 1) { sb.Append(']'); }
            }
            for (int i = 0; i < list.Count && i < MaxLines - 1; i++)
            {
                Good g = list[i];
                sb.Append('\n').Append(g.Name).Append(" x").Append(g.Count).Append(", buy ").Append(Num(g.Buy))
                    .Append(g.Sell > 0f ? ", sell " + Num(g.Sell) : "")
                    .Append(g.TradeGood >= 0 ? ", trade good " + g.TradeGood : "");
            }
            if (list.Count > MaxLines - 1) { sb.Append("\n... ").Append(list.Count - (MaxLines - 1)).Append(" more"); }
            return sb.ToString();
        }

        // "shop store prices": per trade good the store's base price, tier, buy and sell price, each
        // with the range it was drawn from (base range) or derived in (the tier's buy and sell range,
        // before the game's rounding to 0.1), narrowed while Trade prices narrower is on; and the
        // averages Price ratings shows. The store writes a good's prices at the index
        // supplyNumbers[good] held when it drew them, and SpawnSupplies shuffles that list right
        // afterwards; the base ranges do not overlap, so each index's good is found by its base
        // price instead. The tier stays at supplyCatalogueState[good].
        static readonly string[] TradeGoods = { "alcohol", "pharmaceuticals", "coffee", "textiles", "tobacco", "meat" };

        static string TradePrices(Store store, float distance)
        {
            float share = EcoNarrowTrade.Share;
            RouteGenerator g = Scene.Route();
            var sb = new StringBuilder("trade prices of " + (store.transform.root == store.transform ? store.name : store.transform.root.name + "/" + store.name)
                + ", " + distance.ToString("0", CultureInfo.InvariantCulture) + " units, country " + store.countryCode
                + ", economy " + (g == null ? "?" : g.economyState.ToString(CultureInfo.InvariantCulture))
                + ", narrower trade prices " + (share > 0f ? "share " + share.ToString(CultureInfo.InvariantCulture) : "off"));
            int count = store.supplyCatalogueBasePrices == null ? 0 : store.supplyCatalogueBasePrices.Length;
            for (int index = 0; index < count; index++)
            {
                float basePrice = At(store.supplyCatalogueBasePrices, index), buy = At(store.supplyCatalogueBuyPrices, index), sell = At(store.supplyCatalogueSellPrices, index);
                int good = QolPriceInfoRules.GoodOfBase(basePrice);
                if (good < 0) { sb.Append("\nindex ").Append(index).Append(": base ").Append(Num(basePrice)).Append(" in no good's range"); continue; }
                int tier = store.supplyCatalogueState != null && good < store.supplyCatalogueState.Length ? store.supplyCatalogueState[good] : -1;
                float lo, hi, bLo, bHi, sLo, sHi;
                QolPriceInfoRules.BaseRange(good, share, out lo, out hi);
                EcoNarrowTradeRules.TierRange(lo, hi, tier, true, out bLo, out bHi);
                // Coffee sells at its buy price (Store.PriceRounding), so its sell range is the buy range.
                EcoNarrowTradeRules.TierRange(lo, hi, tier, good == 2, out sLo, out sHi);
                sb.Append('\n').Append(TradeGoods[good]).Append(" tier ").Append(tier).Append(": base ").Append(Num(basePrice)).Append(' ').Append(Span(lo, hi, basePrice, 0f))
                    .Append(", buy ").Append(Num(buy)).Append(tier == 0 ? " (none)" : " " + Span(bLo, bHi, buy, 0.051f))
                    .Append(", sell ").Append(Num(sell)).Append(good == 2 && tier == 0 ? " (pays 0)" : " " + Span(sLo, sHi, sell, 0.051f))
                    .Append(", rating ").Append(QolPriceInfoRules.Mean(good, true, share)).Append('/').Append(QolPriceInfoRules.Mean(good, false, share));
            }
            return sb.ToString();
        }

        static float At(float[] values, int index) { return values != null && index >= 0 && index < values.Length ? values[index] : 0f; }

        // "[lo..hi]", with "outside" when the value is not in it; spare: the rounding a price had
        // (just over 0.05 for the game's rounding to 0.1, 0 for a base price).
        static string Span(float lo, float hi, float value, float spare)
        {
            return "[" + Num(lo) + ".." + Num(hi) + "]" + (value < lo - spare || value > hi + spare ? " outside" : "");
        }

        sealed class Good
        {
            internal string Name;
            internal int Count;
            internal float Buy, Sell;
            internal bool Tyre;
            internal int TradeGood;
        }

        // The nearest Laika shop's catalogue: extras, paints and decals offered, with their prices.
        // "shop": which shops are near, nearest first: the goods shops and petrol stations (Shop) and
        // the Laika shop (LaikaPlayerTrigger), each with its distance.
        internal static string Shops()
        {
            Vector3 from = PlayerPosition();
            var rows = new List<KeyValuePair<float, string>>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Shop)))
            {
                Shop s = (Shop)o;
                float d = (s.transform.position - from).magnitude;
                rows.Add(new KeyValuePair<float, string>(d, (IsPetrol(s) ? "petrol station " : "store ") + s.transform.root.name + ", " + d.ToString("0", CultureInfo.InvariantCulture) + " units" + (d <= ShopRange ? " (shop store)" : "")));
            }
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(LaikaPlayerTrigger)))
            {
                Component t = (Component)o;
                float d = (t.transform.position - from).magnitude;
                rows.Add(new KeyValuePair<float, string>(d, "laika " + (t.transform.parent != null ? t.transform.parent.name : t.name) + ", " + d.ToString("0", CultureInfo.InvariantCulture) + " units (shop laika)"));
            }
            if (rows.Count == 0) { return "no shop in the scene"; }
            rows.Sort((x, y) => x.Key.CompareTo(y.Key));
            var sb = new StringBuilder(rows.Count + " shops:");
            foreach (KeyValuePair<float, string> r in rows) { sb.Append('\n').Append(r.Value); }
            return sb.ToString();
        }

        internal static string Catalogue()
        {
            Vector3 from = PlayerPosition();
            float distance;
            Component trigger = Nearest(typeof(LaikaPlayerTrigger), from, float.MaxValue, out distance);
            Transform root = trigger != null && trigger.transform.parent != null ? trigger.transform.parent : null;
            if (root == null) { return "no Laika shop in the scene (the closed one in Berlin has none)"; }
            // The pages of this shop's catalogue (below the building; one per language, inactive
            // while the catalogue is closed). A page picks its offers in Start, the first time it
            // is shown; until then its lists are empty, so the pages are shown for one frame first.
            var pages = new List<EngineComponentsCataloguePage>();
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(EngineComponentsCataloguePage)))
            {
                EngineComponentsCataloguePage page = (EngineComponentsCataloguePage)o;
                // A full page has more than one extra: in its library before Start, among its picks after
                // it (Laika shops stock all extras moves all of them out of the library).
                bool full = (page.prefabExtras != null && page.prefabExtras.Count > 1) || (page.prefabExtrasSelected != null && page.prefabExtrasSelected.Count > 1);
                if (page.transform.IsChildOf(root) && full) { pages.Add(page); }
            }
            if (pages.Count == 0) { return "no full catalogue page below " + root.name; }
            EngineComponentsCataloguePage shown = null;
            foreach (EngineComponentsCataloguePage page in pages) { if (page.prefabExtrasSelected != null && page.prefabExtrasSelected.Count > 0) { shown = page; break; } }
            if (shown == null)
            {
                if (DevConsole.Instance == null) { return "no console object"; }
                DevConsole.Instance.StartCoroutine(OpenPages(pages, root, distance));
                return "catalogue not opened yet: its pages pick their offers now (" + pages.Count + " pages), the list follows";
            }
            return Offers(shown, root, distance, pages.Count);
        }

        static System.Collections.IEnumerator OpenPages(List<EngineComponentsCataloguePage> pages, Transform root, float distance)
        {
            var hidden = new List<GameObject>();
            foreach (EngineComponentsCataloguePage page in pages)
            {
                for (Transform t = page.transform; t != null && t != root; t = t.parent)
                {
                    if (!t.gameObject.activeSelf) { hidden.Add(t.gameObject); t.gameObject.SetActive(true); }
                }
            }
            yield return null;
            yield return null;
            foreach (GameObject go in hidden) { if (go != null) { go.SetActive(false); } }
            DevConsole.Instance.Report(Offers(pages[0], root, distance, pages.Count));
        }

        static string Offers(EngineComponentsCataloguePage page, Transform root, float distance, int count)
        {
            var sb = new StringBuilder("laika shop at " + DevCommands.At(root.position) + ", " + distance.ToString("0", CultureInfo.InvariantCulture) + " units, page " + page.name + " (one of " + count + ")");
            RouteGenerator g = Scene.Route();
            int country = EcoPartPrices.Country(page);
            sb.Append("\npart prices by economy ").Append(EcoPartPrices.On ? "on" : "off").Append(": country ").Append(country)
                .Append(", economy ").Append(g == null ? "?" : g.economyState.ToString(CultureInfo.InvariantCulture))
                .Append(", step ").Append(EcoPartPrices.Step(page)).Append(", factor ").Append(EcoPartPrices.Factor(page).ToString(CultureInfo.InvariantCulture));
            offerPage = page;
            {
                sb.Append("\nextras: ").Append(Offers(page.prefabExtrasSelected));
                var plain = new List<GameObject>();
                var pearl = new List<GameObject>();
                var decals = new List<GameObject>();
                if (page.prefabPaintDecalsSelected != null)
                {
                    foreach (GameObject item in page.prefabPaintDecalsSelected)
                    {
                        PaintCan can = item == null ? null : item.GetComponent(typeof(PaintCan)) as PaintCan;
                        (can == null ? decals : can.isMetalic ? pearl : plain).Add(item);
                    }
                }
                sb.Append("\npaints: ").Append(Offers(plain)).Append("\npearl paints: ").Append(Offers(pearl)).Append("\ndecals: ").Append(Offers(decals));
                sb.Append("\nparts: ").Append(Offers(page.prefabSelected));
            }
            offerPage = null;
            return sb.ToString();
        }

        // The page whose offers Offers(list) lists, for the price the catalogue charges.
        static EngineComponentsCataloguePage offerPage;

        static string Offers(List<GameObject> items)
        {
            if (items == null || items.Count == 0) { return "none"; }
            var sb = new StringBuilder(items.Count + " - ");
            for (int i = 0; i < items.Count; i++)
            {
                ObjectPickup pickup = items[i] == null ? null : items[i].GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                sb.Append(i == 0 ? "" : ", ").Append(items[i] == null ? "?" : items[i].name).Append(' ').Append(pickup == null ? "?" : Num(EcoPartPrices.Price(pickup, offerPage)));
                if (pickup != null && EcoPartPrices.Price(pickup, offerPage) != pickup.buyValue) { sb.Append(" (").Append(Num(pickup.buyValue)).Append(')'); }
            }
            return sb.ToString();
        }

        // What the mods' overlay shows: the World info lines (QolInfoText.Lines, as drawn now) and the
        // notes in the upper centre (Route info), read from MessageOverlay's private list.
        internal static string Overlay()
        {
            var sb = new StringBuilder();
            string[] info = QolInfoText.Lines();
            sb.Append(info == null ? "world info: off or not in the game scene" : "world info:");
            if (info != null) { foreach (string line in info) { sb.Append("\n  ").Append(line); } }
            FieldInfo field = typeof(MessageOverlay).GetField("notes", BindingFlags.NonPublic | BindingFlags.Static);
            var notes = field == null ? null : field.GetValue(null) as List<KeyValuePair<string, float>>;
            float now = Time.realtimeSinceStartup;
            sb.Append("\nnotes: ").Append(notes == null ? "-" : notes.Count.ToString(CultureInfo.InvariantCulture));
            if (notes != null) { foreach (KeyValuePair<string, float> n in notes) { sb.Append("\n  ").Append(n.Key).Append(" (").Append((now - n.Value).ToString("0.0", CultureInfo.InvariantCulture)).Append(" s ago)"); } }
            return sb.ToString();
        }

        // The scrapyard's shelf slots: free ones by height, the parts on the others. The game removes
        // a slot from ScrapYard.spawnLocs when it puts a part there, so spawnLocs holds the free slots.
        internal static string Scrapyard()
        {
            Vector3 from = PlayerPosition();
            float distance;
            ScrapYard yard = Nearest(typeof(ScrapYard), from, float.MaxValue, out distance) as ScrapYard;
            if (yard == null) { return "no scrapyard in the scene"; }
            // Parts the yard put on its shelves: loose, with a condition, near the yard.
            var parts = new List<ObjectPickup>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                ObjectPickup p = (ObjectPickup)o;
                if (p.transform.parent != null || p.GetComponent(typeof(EngineComponent)) == null || (p.transform.position - yard.transform.position).magnitude > 150f) { continue; }
                parts.Add(p);
            }
            var heights = new SortedDictionary<int, int>();
            foreach (Transform slot in yard.spawnLocs)
            {
                if (slot == null) { continue; }
                int h = Mathf.RoundToInt(slot.position.y * 10f);
                int n;
                heights.TryGetValue(h, out n);
                heights[h] = n + 1;
            }
            var sb = new StringBuilder("scrapyard at " + DevCommands.At(yard.transform.position) + ", " + distance.ToString("0", CultureInfo.InvariantCulture) + " units: "
                + parts.Count + " parts on shelves, " + yard.spawnLocs.Count + " free slots, " + yard.spawnCatalogue.Count + " part types not used");
            sb.Append("\nfree slots by height:");
            foreach (KeyValuePair<int, int> pair in heights) { sb.Append(' ').Append((pair.Key / 10f).ToString("0.0", CultureInfo.InvariantCulture)).Append(':').Append(pair.Value); }
            sb.Append('\n').Append(Gate(yard));
            for (int i = 0; i < parts.Count && i < MaxLines - 3; i++)
            {
                EngineComponent c = (EngineComponent)parts[i].GetComponent(typeof(EngineComponent));
                sb.Append('\n').Append(parts[i].name).Append(' ').Append(Num(c.condition)).Append('/').Append(Num(c.durability))
                    .Append(" at ").Append(DevCommands.At(parts[i].transform.position));
            }
            if (parts.Count > MaxLines - 3) { sb.Append("\n... ").Append(parts.Count - (MaxLines - 3)).Append(" more"); }
            return sb.ToString();
        }

        // The entrance gate's four parts and whether its lever would open it: the check of
        // ScrapYard.CancelTransaction (every part there with condition above 0, fuel and charge at
        // least 1).
        static string Gate(ScrapYard yard)
        {
            EngineComponent tank = GatePart(yard.gateGasTank), battery = GatePart(yard.gateBattery), engine = GatePart(yard.gateEngine), carb = GatePart(yard.gateCarburettor);
            bool opens = tank != null && tank.currentFuelAmount >= 1f && tank.condition > 0f && battery != null && battery.charge >= 1f && battery.condition > 0f
                && engine != null && engine.condition > 0f && carb != null && carb.condition > 0f;
            return "gate " + (opens ? "opens" : "stays shut")
                + ": fuel tank " + (tank == null ? "missing" : Num(tank.condition) + ", fuel " + Num(tank.currentFuelAmount))
                + "; battery " + (battery == null ? "missing" : Num(battery.condition) + ", charge " + Num(battery.charge))
                + "; engine " + (engine == null ? "missing" : Num(engine.condition))
                + "; carburettor " + (carb == null ? "missing" : Num(carb.condition));
        }

        static EngineComponent GatePart(GameObject part)
        {
            return part == null ? null : part.GetComponent(typeof(EngineComponent)) as EngineComponent;
        }

        // The wrecks in spawn order (later objects have lower instance ids, as for the segments).
        internal static List<abandonCar> WreckList()
        {
            var list = new List<abandonCar>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(abandonCar))) { list.Add((abandonCar)o); }
            list.Sort((x, y) => y.GetInstanceID().CompareTo(x.GetInstanceID()));
            return list;
        }

        internal static string Wrecks()
        {
            var list = WreckList();
            var loose = new List<ObjectPickup>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                ObjectPickup p = (ObjectPickup)o;
                if (p.transform.parent == null) { loose.Add(p); }
            }
            var tyresAround = new List<EngineComponent>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(EngineComponent)))
            {
                EngineComponent c = (EngineComponent)o;
                if (IsTyre(c)) { tyresAround.Add(c); }
            }
            var sb = new StringBuilder(list.Count + " wrecks");
            for (int i = 0; i < list.Count && i < MaxLines - 1; i++)
            {
                abandonCar w = list[i];
                var parts = new StringBuilder();
                var tyres = new StringBuilder();
                int tyreCount = 0;
                // Tyres hang at the wreck's tyreTargets, which need not lie below the abandonCar
                // object (abandonCar.SpawnTyre): they are taken from all tyres within 8 units.
                var found = new List<EngineComponent>(w.GetComponentsInChildren<EngineComponent>(true));
                foreach (EngineComponent t in tyresAround)
                {
                    if (!found.Contains(t) && (t.transform.position - w.transform.position).magnitude < WreckReach) { found.Add(t); }
                }
                foreach (EngineComponent c in found)
                {
                    string state = Num(c.condition) + "/" + Num(c.durability);
                    if (IsTyre(c))
                    {
                        tyreCount++;
                        tyres.Append(tyreCount == 1 ? "" : ", ").Append(c.tyreType >= 0 && c.tyreType < TyreKinds.Length ? TyreKinds[c.tyreType] : "?").Append(" h").Append(Hardness(c.name, c)).Append(' ').Append(state);
                    }
                    else { parts.Append(parts.Length == 0 ? "" : ", ").Append(c.name).Append(' ').Append(state); }
                }
                int boot = 0;
                foreach (ObjectPickup p in loose) { if ((p.transform.position - w.transform.position).magnitude < 12f) { boot++; } }
                sb.Append('\n').Append(i + 1).Append(' ').Append(w.name).Append(" at ").Append(DevCommands.At(w.transform.position))
                    .Append(": parts ").Append(parts.Length == 0 ? "none" : parts.ToString())
                    .Append("; tyres ").Append(tyreCount).Append(tyreCount == 0 ? "" : " (" + tyres + ")")
                    .Append("; plate ").Append(Plate(w)).Append("; boot items ").Append(boot);
            }
            if (list.Count > MaxLines - 1) { sb.Append("\n... ").Append(list.Count - (MaxLines - 1)).Append(" more"); }
            return sb.ToString();
        }

        static string Plate(abandonCar w)
        {
            if (w.licencePlate == null) { return "none"; }
            if (w.licencePlateTexts != null)
            {
                foreach (GameObject t in w.licencePlateTexts)
                {
                    TextMeshPro text = t != null && t.activeSelf ? t.GetComponent(typeof(TextMeshPro)) as TextMeshPro : null;
                    if (text != null) { return text.text; }
                }
            }
            return "yes";
        }

        internal sealed class Crate
        {
            internal Transform Transform;
            internal bool Locked;
            internal bool Opened;
            internal BoxContents Contents;
        }

        // Crates in spawn order: free ones (BoxLogic) and locked ones (padLock), each crate once.
        internal static List<Crate> CrateList()
        {
            var list = new List<Crate>();
            var seen = new Dictionary<int, bool>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(BoxLogic)))
            {
                BoxLogic box = (BoxLogic)o;
                Transform crate = box.transform.parent != null ? box.transform.parent : box.transform;
                if (seen.ContainsKey(crate.GetInstanceID())) { continue; }
                seen[crate.GetInstanceID()] = true;
                list.Add(new Crate { Transform = crate, Opened = box.debugOpen, Contents = crate.GetComponentInChildren(typeof(BoxContents)) as BoxContents });
            }
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(padLock)))
            {
                padLock padlock = (padLock)o;
                if (padlock.crateParent == null) { continue; }
                Transform crate = padlock.crateParent.transform;
                if (seen.ContainsKey(crate.GetInstanceID())) { continue; }
                seen[crate.GetInstanceID()] = true;
                list.Add(new Crate { Transform = crate, Locked = true, Opened = crate.rigidbody == null, Contents = crate.GetComponentInChildren(typeof(BoxContents)) as BoxContents });
            }
            list.Sort((x, y) => y.Transform.GetInstanceID().CompareTo(x.Transform.GetInstanceID()));
            return list;
        }

        // A crate's number as "route crates" numbers them, from the number or from "free" or "locked" (the
        // first crate of that kind not opened yet); 0 when there is none.
        internal static int CrateNumber(List<Crate> list, string text)
        {
            int n;
            if (int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out n)) { return n; }
            string kind = text.ToLowerInvariant();
            if (kind != "free" && kind != "locked") { return -1; }
            for (int i = 0; i < list.Count; i++)
            {
                if (!list[i].Opened && list[i].Locked == (kind == "locked")) { return i + 1; }
            }
            return 0;
        }

        internal static string Crates()
        {
            var list = CrateList();
            var sb = new StringBuilder(list.Count + " crates");
            for (int i = 0; i < list.Count && i < MaxLines - 1; i++)
            {
                Crate c = list[i];
                sb.Append('\n').Append(i + 1).Append(' ').Append(c.Transform.name).Append(" at ").Append(DevCommands.At(c.Transform.position))
                    .Append(": ").Append(c.Opened ? "opened" : c.Locked ? "locked" : "closed");
                if (c.Contents != null)
                {
                    sb.Append(", ").Append(c.Contents.rndContents >= 0 && c.Contents.rndContents < CrateGoods.Length ? CrateGoods[c.Contents.rndContents] : "?")
                        .Append(" x").Append(c.Contents.spawnedItems);
                }
                // The crate's animator: Open is set when the opening starts, Die when it unfolds.
                Animator anim = c.Transform.GetComponent(typeof(Animator)) as Animator;
                if (anim != null) { sb.Append(", animator Open ").Append(anim.GetBool("Open")).Append(" Die ").Append(anim.GetBool("Die")); }
            }
            if (list.Count > MaxLines - 1) { sb.Append("\n... ").Append(list.Count - (MaxLines - 1)).Append(" more"); }
            return sb.ToString();
        }

        // Doors (EnvironmentDoors) near the player: locked, open, and the icon of the Door icons mod.
        internal static string Doors()
        {
            Vector3 from = PlayerPosition();
            var list = new List<EnvironmentDoors>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(EnvironmentDoors)))
            {
                EnvironmentDoors d = (EnvironmentDoors)o;
                if ((d.transform.position - from).magnitude <= DoorRange) { list.Add(d); }
            }
            list.Sort((x, y) => (x.transform.position - from).sqrMagnitude.CompareTo((y.transform.position - from).sqrMagnitude));
            bool iconsOn = Settings.On(ModKeys.DoorIcons);
            var sb = new StringBuilder(list.Count + " doors within " + DoorRange + " units" + (iconsOn ? "" : " (Door icons off)"));
            for (int i = 0; i < list.Count && i < MaxLines - 1; i++)
            {
                EnvironmentDoors d = list[i];
                // The mod's icon child (QolDoorIcons.IconName).
                Transform icon = d.transform.Find("NorasJalopyModsDoorIcon");
                sb.Append('\n').Append(d.transform.parent != null ? d.transform.parent.name + "/" : "").Append(d.name).Append(" at ").Append(DevCommands.At(d.transform.position))
                    .Append(", ").Append((d.transform.position - from).magnitude.ToString("0", CultureInfo.InvariantCulture)).Append(" units, ")
                    .Append(d.isLocked ? "locked" : "unlocked").Append(", ").Append(d.open ? "open" : "closed")
                    .Append(string.IsNullOrEmpty(d.keyName) ? "" : ", key " + d.keyName)
                    .Append(", icon ").Append(icon == null ? "none" : icon.gameObject.activeSelf ? "shown" : "hidden");
            }
            if (list.Count > MaxLines - 1) { sb.Append("\n... ").Append(list.Count - (MaxLines - 1)).Append(" more"); }
            return sb.ToString();
        }

        // The notepad's widgets (DragRigidbody.componentUI, componentHeader, componentTitles), also
        // while it is hidden: path, active state, local position, size, pivot, overflow, font size,
        // and text.
        static string NotepadUi()
        {
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null || hands.componentUI == null) { return "no notepad"; }
            var sb = new System.Text.StringBuilder("notepad " + Path(hands.componentUI.transform) + " active " + hands.componentUI.activeInHierarchy + " local " + hands.componentUI.transform.localPosition);
            NotepadWidget(sb, "header", hands.componentHeader);
            if (hands.componentTitles != null)
            {
                for (int i = 0; i < hands.componentTitles.Length; i++) { NotepadWidget(sb, "title " + i, hands.componentTitles[i]); }
            }
            return sb.ToString();
        }

        static void NotepadWidget(System.Text.StringBuilder sb, string what, GameObject go)
        {
            sb.Append("\n").Append(what).Append(": ");
            if (go == null) { sb.Append("-"); return; }
            sb.Append(go.name).Append(" local ").Append(go.transform.localPosition);
            UILabel l = go.GetComponent(typeof(UILabel)) as UILabel;
            if (l != null)
            {
                sb.Append(" size ").Append(l.width).Append("x").Append(l.height).Append(" pivot ").Append(l.pivot).Append(" overflow ").Append(l.overflowMethod)
                  .Append(" font ").Append(l.fontSize).Append(" align ").Append(l.alignment).Append(" text \"").Append(l.text.Replace("\n", " / ")).Append("\"");
            }
        }

        static string Path(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
            return path;
        }

        // The inspector notepad's text for an item, as DragRigidbody writes it (SetEngineCompUI1 for
        // engine parts, the pickup branch of Update for other items) and as the price mods change
        // the price labels (QolPriceInfo.Text and TextRight, CheatShopsBuyEverything.SellValue). Without a
        // name: the item in the hand; "notepad ui": the notepad's widgets.
        internal static string Notepad(string[] a)
        {
            if (a.Length == 2 && a[1].ToLowerInvariant() == "ui") { return NotepadUi(); }
            ObjectPickup p;
            float distance = 0f;
            if (a.Length < 2)
            {
                DragRigidbody hands = PlayerHands.Get();
                p = hands == null || hands.isHolding1 == null ? null : hands.isHolding1.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (p == null) { return DevHelp.Usage("item notepad"); }
            }
            else
            {
                p = DevItems.NearestPickup(string.Join(" ", a, 1, a.Length - 1), 100f, out distance);
                if (p == null) { return "no item named like " + string.Join(" ", a, 1, a.Length - 1) + " within 100 units"; }
            }
            EngineComponent engine = p.GetComponent(typeof(EngineComponent)) as EngineComponent;
            string header = engine != null ? engine.componentHeader : p.componentHeader;
            if (engine == null && string.IsNullOrEmpty(header)) { return p.name + " has no notepad text (no component header)"; }
            string sell = CheatShopsBuyEverything.SellValue(p).ToString(CultureInfo.InvariantCulture);
            string buy = p.buyValue.ToString(CultureInfo.InvariantCulture);
            string sellLabel = Language.Get("ui_pickup_14", "Inspector_UI");
            string buyLabel = Language.Get("ui_pickup_15", "Inspector_UI");
            // The game's own lines (it writes " : " twice before the buy value of a purchased item).
            string game = engine != null ? sellLabel + " : " + sell
                : p.isPurchased ? sellLabel + " : " + sell + "\n(" + buyLabel + " : " + " : " + buy + ")"
                : buyLabel + " : " + buy;
            // Right label (componentTitles[6]): empty for other items, the condition for parts.
            string shown = engine != null ? QolPriceInfo.TextPart(game, p) : QolPriceInfo.Text(game, p);
            string shownRight = engine != null ? "" : QolPriceInfo.TextRight("", p);
            var sb = new StringBuilder();
            sb.Append(p.name).Append(" (").Append(distance.ToString("0", CultureInfo.InvariantCulture)).Append(" units, ").Append(p.isPurchased ? "purchased" : "not purchased")
                .Append(p.isTradeGood ? ", trade good " + p.supplyNumber : "").Append(")");
            sb.Append("\n").Append(Language.Get(header, "Inspector_UI"));
            sb.Append("\n").Append(Language.Get(engine != null ? engine.flavourText : p.flavourText, "Inspector_UI"));
            sb.Append("\nprice left: ").Append(shown.Replace("\n", " / "));
            if (shownRight.Length > 0) { sb.Append("\nprice right: ").Append(shownRight.Replace("\n", " / ")); }
            if (shown != game) { sb.Append("\ngame: ").Append(game.Replace("\n", " / ")); }
            if (engine != null)
            {
                sb.Append("\n").Append(Language.Get("ui_pickup_21", "Inspector_UI")).Append(" : ").Append(Mathf.Round(engine.condition).ToString(CultureInfo.InvariantCulture)).Append("/").Append(engine.durability.ToString(CultureInfo.InvariantCulture));
                if (!string.IsNullOrEmpty(engine.uniqueProperty)) { sb.Append("\n").Append(engine.uniqueProperty); }
            }
            return sb.ToString();
        }

        // A shop whose Shop script has petrol pumps (the route's petrol station) rather than the
        // town's market.
        internal static bool IsPetrol(Shop shop)
        {
            if (shop == null) { return false; }
            // The town's shop (below a Hub_CitySpawn) may have a fuel handle too; petrol stations
            // are only stop-offs on the leg.
            if (shop.GetComponentInParent(typeof(Hub_CitySpawn)) != null) { return false; }
            if (shop.fuelHandle != null) { return true; }
            if (shop.petrolCounters != null) { foreach (GameObject counter in shop.petrolCounters) { if (counter != null) { return true; } } }
            return shop.transform.parent != null && shop.transform.parent.GetComponentInChildren(typeof(RefuelLogic)) != null;
        }

        // A tyre is an EngineComponent with grip values (the repair kit mods test the same); the
        // name does not tell it (a shop's tyres are called "Wheel", the tyre repair kit has "Tyre").
        const float WreckReach = 8f;

        internal static bool IsTyre(EngineComponent c)
        {
            return c != null && (c.roadGrip > 0f || c.wetGrip > 0f || c.offRoadGrip > 0f);
        }

        // The hardness from the prefab name's suffix (HelperShopRules.Hardness), else the compound type
        // the component carries, plus one.
        internal static int Hardness(string name, EngineComponent c)
        {
            int byName = HelperShopRules.Hardness(name);
            return byName > 0 || c == null ? byName : c.compoundType + 1;
        }

        // "shop pump": the nearest fuel pump, its price per litre, and its bill (Fuel price by economy).
        internal static string Pump()
        {
            float distance;
            RefuelLogic pump = Nearest(typeof(RefuelLogic), PlayerPosition(), float.MaxValue, out distance) as RefuelLogic;
            if (pump == null) { return "no fuel pump in the scene"; }
            RouteGenerator g = Scene.Route();
            int price = EcoFuelPrice.PriceCents(pump);
            Shop shop = pump.shop == null ? null : pump.shop.GetComponent(typeof(Shop)) as Shop;
            Director director = pump.director == null ? null : pump.director.GetComponent(typeof(Director)) as Director;
            TextMesh till = shop == null || shop.visualPrice == null ? null : shop.visualPrice.GetComponent(typeof(TextMesh)) as TextMesh;
            var sb = new StringBuilder("pump " + (pump.store != null ? pump.store.name : pump.name) + " at " + DevCommands.At(pump.transform.position) + ", " + distance.ToString("0", CultureInfo.InvariantCulture) + " units");
            sb.Append("\nfuel price by economy ").Append(EcoFuelPrice.On ? "on" : "off").Append(": country ").Append(EcoFuelPrice.Country(pump))
                .Append(", economy ").Append(g == null ? "?" : g.economyState.ToString(CultureInfo.InvariantCulture))
                .Append(", step ").Append(EcoFuelPrice.Step(pump)).Append(", ").Append(HelperEconomyStepRules.Money(price)).Append(" per litre");
            int litres = Mathf.RoundToInt(pump.fuelWatcher) - 1;
            sb.Append("\nlitres billed ").Append(litres).Append(" = ").Append(HelperEconomyStepRules.Money(HelperEconomyStepRules.PumpCents(litres, price)))
                .Append(", shop total ").Append(shop == null ? "?" : Num(shop.totalPrice)).Append(", till \"").Append(till == null ? "-" : till.text).Append('"')
                .Append(", wheels ").Append(EcoFuelPrice.ShownDigits(pump));
            if (director != null)
            {
                sb.Append("\nmoney ").Append(director.totalWealth).Append(EcoMoneyCents.Cents > 0 ? "." + EcoMoneyCents.Cents.ToString("00", CultureInfo.InvariantCulture) : "")
                    .Append(": the pump stops at litre counter ").Append(Num(EcoFuelPrice.Limit(director.totalWealth, pump)));
            }
            return sb.ToString();
        }

        // "shop pump fill": the nearest pump's nozzle into the car's tank, as the game's use of the
        // nozzle on the fuel lid does (RefuelLogic.Action with ObjectInteractions.target the lid).
        // The pump then fills while the fire button is held (RefuelLogic.Update reads the real
        // input) and returns the nozzle to the hand when it is released.
        internal static string PumpFill()
        {
            float distance;
            RefuelLogic pump = Nearest(typeof(RefuelLogic), PlayerPosition(), float.MaxValue, out distance) as RefuelLogic;
            if (pump == null) { return "no fuel pump in the scene"; }
            CarPerformance perf = pump.carLogic == null ? null : pump.carLogic.GetComponent(typeof(CarPerformance)) as CarPerformance;
            EngineComponent tank = perf == null || perf.installedFuelTank == null ? null : perf.installedFuelTank.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (tank == null || tank.fuelLid == null) { return "the car has no fuel tank"; }
            ObjectInteractions interactions = pump.GetComponent(typeof(ObjectInteractions)) as ObjectInteractions;
            if (interactions == null) { return "the pump's nozzle has no ObjectInteractions"; }
            System.Reflection.FieldInfo triggered = typeof(RefuelLogic).GetField("isTriggered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (triggered == null) { return "RefuelLogic.isTriggered not found"; }
            if ((bool)triggered.GetValue(pump)) { return "the nozzle is in use already"; }
            pump.fuelLid = tank.fuelLid;
            pump.fuelTarget = null;
            interactions.target = tank.fuelLid;
            pump.Action();
            return (bool)triggered.GetValue(pump)
                ? "nozzle in the tank (" + Num(tank.currentFuelAmount) + " of " + Num(tank.totalFuelAmount) + " litres); hold the fire button to fill"
                : "the pump refused (tank full?)";
        }

        // "world economy": the price step of every country in the economy state, with its fuel
        // price and part factor (Fuel price by economy, Part prices by economy).
        internal static string EconomySteps(int state)
        {
            string[] names = { "Germany", "Czechoslovakia", "Hungary", "Yugoslavia", "Bulgaria", "Turkey" };
            var sb = new StringBuilder();
            sb.Append("\nfuel price by economy ").Append(EcoFuelPrice.On ? "on" : "off").Append(", part prices by economy ").Append(EcoPartPrices.On ? "on" : "off");
            for (int c = 0; c < names.Length; c++)
            {
                int step = HelperEconomyStepRules.Step(c, state);
                sb.Append("\n  ").Append(names[c]).Append(": step ").Append(step).Append(", fuel ").Append(HelperEconomyStepRules.Money(BigHardModeRules.FuelPriceCents(BigHardMode.HardLevel, HelperEconomyStepRules.FuelPriceCents(step))))
                    .Append(" per litre, parts x").Append(HelperEconomyStepRules.PartFactor(step).ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        // The nearest scene object of a script type within max units of a point, or null.
        internal static Component Nearest(Type type, Vector3 from, float max, out float distance)
        {
            Component best = null;
            distance = max;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(type))
            {
                Component c = (Component)o;
                float d = (c.transform.position - from).magnitude;
                if (d <= distance) { distance = d; best = c; }
            }
            return best;
        }

        internal static Vector3 PlayerPosition()
        {
            Player.Controller(ref playerCache);
            if (playerCache != null) { return playerCache.transform.position; }
            return Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        }

        // An int field of the generator that the game keeps private, -1 when it does not exist.
        static int Private(RouteGenerator g, string name)
        {
            FieldInfo f = typeof(RouteGenerator).GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return f == null ? -1 : (int)f.GetValue(g);
        }

        internal static string Num(float v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
