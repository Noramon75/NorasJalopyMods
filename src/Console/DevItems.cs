using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: items. "item give" spawns a game item in front of the player, "item hold" puts the nearest
    // item of a name into the player's hand, "item list" lists the items near the player and in the boot.
    //
    // Where the items come from (game 1.0): there is no list of all items, so "item give" collects the
    // prefabs the game's own spawners hold: the shops' catalogues (Store: tools, trade goods, petrol
    // cans, repair kits, tyre repair kits, water, oil, tyres, crate goods), the scrapyard's parts
    // (ScrapYard.spawnCatalogue), the wrecks' parts, tyres, boot items and paints (abandonCar), the
    // crates' goods (BoxContents.supplies) and the Laika shop's parts and paints
    // (EngineComponentsCataloguePage), then every other ObjectPickup that is loaded (the sponge,
    // bucket, basket, passport, wallet, ... of the scene). Prefabs of other scenes' shops that are not
    // loaded are not found.
    //
    // A given item is built like the scrapyard's and the wrecks' loose items: purchased (a bought
    // item has no shop to return to: ObjectPickup.Start would look for the shelf of an unpurchased
    // one and fail), colliders solid, rigidbody dynamic. The count of an item in a shop's or crate's
    // slots is the game's; here every item stands alone in the world.
    internal static class DevItems
    {
        const int MaxLines = 15;
        const int MaxCount = 50;
        const float HoldRange = 40f;
        const float DefaultRadius = 10f;
        static readonly string[] Where = { "hand", "hand 2", "hand 3" };

        // "item give [broken|stolen|illegal] <item> [n]" (a[0] is "give"), "give list [text]" (item names), or "give" alone for the list.
        internal static string Give(string[] a)
        {
            int first = 1;
            string mode = "";
            if (a.Length > 1 && (a[1].ToLowerInvariant() == "broken" || a[1].ToLowerInvariant() == "stolen" || a[1].ToLowerInvariant() == "illegal")) { mode = a[1].ToLowerInvariant(); first = 2; }
            int last = a.Length;
            int count = 1;
            if (last > first)
            {
                int n;
                // The count follows the name; "give illegal <n>" needs no name (the banned good).
                if (int.TryParse(a[last - 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && (last - 1 > first || mode == "illegal")) { count = n; last--; }
            }
            if (count < 1 || count > MaxCount) { return "count 1.." + MaxCount; }
            string name = last > first ? string.Join(" ", a, first, last - first) : "";
            var catalogue = Catalogue();
            // "list" is what "item names" passes; a give without a name lists too.
            if (mode == "" && (name == "" || (a.Length > 1 && a[1].ToLowerInvariant() == "list")))
            {
                return List(catalogue, a.Length > 2 ? string.Join(" ", a, 2, a.Length - 2) : "");
            }
            GameObject prefab;
            if (mode == "illegal")
            {
                string error;
                prefab = Illegal(catalogue, name, out error);
                if (prefab == null) { return error; }
            }
            else
            {
                if (name == "") { return DevHelp.Usage("item give"); }
                string error;
                prefab = Match(catalogue, name, out error);
                if (prefab == null) { return error; }
            }
            Camera cam = Camera.main;
            if (cam == null) { return "no camera"; }
            // Ahead of the camera, a little below it; several in rows of five across the view, the
            // rows one above the other.
            Vector3 at = cam.transform.position + cam.transform.forward * 3f - Vector3.up * 0.5f;
            var placed = new List<ObjectPickup>();
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = cam.transform.right * (0.5f * (i % 5 - 2)) + Vector3.up * (0.6f * (i / 5));
                ObjectPickup p = Spawn(prefab, (count == 1 ? at : at + offset), mode == "broken");
                if (p != null) { placed.Add(p); }
            }
            if (mode == "stolen" && DevConsole.Instance != null)
            {
                foreach (ObjectPickup p in placed) { DevConsole.Instance.StartCoroutine(MarkStolen(p)); }
            }
            return "gave " + placed.Count + " x " + prefab.name + (mode == "" ? "" : " (" + mode + ")") + " at " + DevCommands.At(at)
                + (mode == "stolen" ? "; unpaid once it is in a boot or roof inventory" : "");
        }

        // A bought item is purchased; the guards and karma count unpurchased ones in the boot as stolen.
        // The flag is cleared only once the item sits in an inventory: picking up an unpurchased item
        // that never was on a shelf fails in the game (ObjectPickup.PickUp reads its shelf parents),
        // so an item given as stolen cannot be taken out of the boot again.
        static IEnumerator MarkStolen(ObjectPickup p)
        {
            float end = Time.realtimeSinceStartup + 120f;
            while (p != null && Time.realtimeSinceStartup < end)
            {
                if (p.inventoryPlacedAt != null) { p.isPurchased = false; yield break; }
                yield return new WaitForSeconds(0.5f);
            }
        }

        // Builds the item like the scrapyard's and the wrecks' loose items.
        static ObjectPickup Spawn(GameObject prefab, Vector3 at, bool broken)
        {
            GameObject go = (GameObject)UnityEngine.Object.Instantiate(prefab, at, prefab.transform.rotation);
            go.name = prefab.name;
            if (go.transform.parent != null) { go.transform.parent = null; }
            if (!go.activeSelf) { go.SetActive(true); }
            ObjectPickup pickup = go.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (pickup == null) { UnityEngine.Object.Destroy(go); return null; }
            lastGiven = pickup;
            pickup.isPurchased = true;
            // The prefab found for a car part can be the one fitted in the car.
            pickup.isInEngine = false;
            pickup.placedAt = null;
            pickup.forceCollision = true;
            foreach (Collider c in go.GetComponents<Collider>()) { c.isTrigger = false; c.enabled = true; }
            if (go.rigidbody == null) { go.AddComponent(typeof(Rigidbody)); }
            go.rigidbody.isKinematic = false;
            go.rigidbody.useGravity = true;
            EngineComponent engine = go.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (engine != null && broken)
            {
                engine.condition = 0f;
                engine.UpdateCondition();
            }
            return pickup;
        }

        // The illegal good of the next border (BorderLogic.bannedNumber is a trade good's supplyNumber).
        static GameObject Illegal(Dictionary<string, GameObject> catalogue, string name, out string error)
        {
            string note;
            BorderLogic border = DevCommands.OnwardBorder(out note);
            if (border == null) { error = "no border in this town; item give <trade good> works without one"; return null; }
            GameObject match = null;
            foreach (KeyValuePair<string, GameObject> pair in catalogue)
            {
                ObjectPickup p = pair.Value.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (p != null && p.isTradeGood && p.supplyNumber == border.bannedNumber && (name == "" || Normal(pair.Value.name).IndexOf(Normal(name), StringComparison.Ordinal) >= 0)) { match = pair.Value; break; }
            }
            error = match == null ? "no trade good with number " + border.bannedNumber + " (banned at " + border.name + ") in the catalogues" : null;
            return match;
        }

        // The nearest item whose name contains the text, within HoldRange of the player; the item in the
        // hand is taken out of the hands first.
        // The item the last give made ("item hold last": its name may not be known before, as for the
        // banned good of give illegal).
        static ObjectPickup lastGiven;

        internal static string Hold(string[] a)
        {
            if (a.Length < 2) { return DevHelp.Usage("item hold"); }
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null) { return "no hands (the player camera has no DragRigidbody)"; }
            if (hands.isHolding1 != null && hands.isHolding2 != null && hands.isHolding3 != null) { return "all three hand slots are full"; }
            string text = string.Join(" ", a, 1, a.Length - 1);
            float distance;
            ObjectPickup p;
            if (text.ToLowerInvariant() == "last")
            {
                p = lastGiven;
                if (p == null) { return "item give has made no item yet"; }
                distance = DevCommands.PlayerDistance(p.transform.position);
            }
            else if (text.ToLowerInvariant() == "shelf") { p = NearestShelfItem(hands, out distance); }
            else if (text.ToLowerInvariant() == "crate") { p = NearestCrate(out distance); }
            else { p = NearestPickup(text, HoldRange, out distance, hands); }
            if (p == null) { return "no item named like " + text + " within " + HoldRange + " units that is not held"; }
            // What the game's click does: the hands are busy until the pickup has run, then the item's
            // own PickUp (shelf, boot, ground; the tween into the hand included).
            hands.pickingUp = true;
            p.SendMessage("PickUp", SendMessageOptions.DontRequireReceiver);
            return "picking up " + p.name + " at " + DevCommands.At(p.transform.position) + " (" + distance.ToString("0", CultureInfo.InvariantCulture) + " units)";
        }

        // The nearest crate of the leg that is not opened, within HoldRange (its root's ObjectPickup).
        static ObjectPickup NearestCrate(out float distance)
        {
            distance = 0f;
            ObjectPickup best = null;
            foreach (DevWorld.Crate c in DevWorld.CrateList())
            {
                if (c.Opened) { continue; }
                var p = c.Transform.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (p == null) { continue; }
                float d = DevCommands.PlayerDistance(p.transform.position);
                if (d <= HoldRange && (best == null || d < distance)) { best = p; distance = d; }
            }
            return best;
        }

        // "item remove <name> [n]": the n items named like the text wherever they are, nearest first:
        // loose in the world (a shop's shelf too), in the hands, in the boot or on the roof rack.
        // "item remove car|boot|roof <name> [n]": only from the car's inventories (car: both).
        // From the car as the border guard does (ObjectPickup.BorderRemoveFromInventory frees the
        // slot, takes the weight off the car, and destroys the item); a held item is first taken out
        // of the hands (PlayerHands.Release); a loose or held item leaves the route generator's
        // cleanup list as a pick-up takes it out (RemoveAt and UpdateGarbageCollection), then it is
        // destroyed. Parts installed in the car and items in other inventories (home storage) stay.
        internal static string Remove(string[] a)
        {
            if (a.Length < 2) { return DevHelp.Usage("item remove"); }
            int first = 1;
            string place = "";
            string word = a[1].ToLowerInvariant();
            if (word == "car" || word == "boot" || word == "roof") { place = word; first = 2; }
            int last = a.Length;
            int count = 1;
            int n;
            if (last > first + 1 && int.TryParse(a[last - 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) { count = n; last--; }
            if (last <= first) { return DevHelp.Usage("item remove"); }
            if (count < 1) { return "count 1 or more"; }
            string wanted = Normal(string.Join(" ", a, first, last - first));
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null && place != "") { return "no car"; }
            DragRigidbody hands = PlayerHands.Get();
            Vector3 from = DevWorld.PlayerPosition();
            var found = new List<Row>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                ObjectPickup p = (ObjectPickup)o;
                if (p.isInEngine || p.isInGateLock || Normal(p.name).IndexOf(wanted, StringComparison.Ordinal) < 0) { continue; }
                bool inBoot = car != null && car.bootInventory != null && p.transform.IsChildOf(car.bootInventory.transform);
                bool onRoof = car != null && car.roofInventory != null && p.transform.IsChildOf(car.roofInventory.transform);
                bool held = hands != null && PlayerHands.HandOf(hands, p.gameObject) >= 0;
                string where;
                if (inBoot && p.inventoryPlacedAt != null) { where = "boot"; }
                else if (onRoof && p.inventoryPlacedAt != null) { where = "roof"; }
                else if (held) { where = "hand"; }
                else if (p.inventoryPlacedAt == null) { where = "world"; }
                else { continue; }
                bool wantedHere = place == "" || (place == "car" && (where == "boot" || where == "roof")) || place == where;
                if (wantedHere) { found.Add(new Row { Pickup = p, Where = where, Distance = (p.transform.position - from).magnitude }); }
            }
            found.Sort((x, y) => x.Distance.CompareTo(y.Distance));
            var where2 = new Dictionary<string, int>();
            int removed = 0;
            for (int i = 0; i < found.Count && removed < count; i++, removed++)
            {
                ObjectPickup p = found[i].Pickup;
                string where = found[i].Where;
                where2[where] = (where2.ContainsKey(where) ? where2[where] : 0) + 1;
                if (where == "boot" || where == "roof") { p.StartCoroutine(p.BorderRemoveFromInventory()); continue; }
                if (where == "hand") { PlayerHands.Release(hands, p.gameObject); }
                LeaveCleanupList(p);
                UnityEngine.Object.Destroy(p.gameObject);
            }
            var sb = new StringBuilder("removing " + removed + " of " + found.Count + " items named like " + wanted + (place == "" ? "" : " (" + place + ")"));
            foreach (KeyValuePair<string, int> pair in where2) { sb.Append(", ").Append(pair.Value).Append(' ').Append(pair.Key); }
            return sb.ToString();
        }

        // As ObjectPickup.PickUp takes an item out of RouteGenerator.cratesToBeCleanedUp.
        static void LeaveCleanupList(ObjectPickup p)
        {
            RouteGenerator g = Scene.Route();
            int index = p.isInGarbageCollection;
            if (g == null || index < 0 || index >= g.cratesToBeCleanedUp.Count) { return; }
            g.cratesToBeCleanedUp.RemoveAt(index);
            g.UpdateGarbageCollection(index);
            p.isInGarbageCollection = -1;
        }

        // "item cabinets": the items in the home cabinets of the current start area: the starter set,
        // with which the player also rebuilds the car after a sale to the Laika fan.
        internal static string Cabinets()
        {
            RouteGenerator rg = Scene.Route();
            GameObject start = rg != null ? rg.startingEnvironment : null;
            Transform building = start != null ? start.transform.Find("LaikaStartBuilding") : null;
            if (building == null) { return "no start area (Berlin) here"; }
            var sb = new StringBuilder("home cabinets of " + start.name);
            foreach (string name in new[] { "SparePartsCabinet", "SpareTyresFuelStorage" })
            {
                Transform cabinet = building.Find(name);
                if (cabinet == null) { sb.Append("\n  ").Append(name).Append(": missing"); continue; }
                Component[] items = cabinet.GetComponentsInChildren(typeof(ObjectPickup), true);
                sb.Append("\n  ").Append(name).Append(": ").Append(items.Length).Append(" items");
                foreach (Component c in items)
                {
                    ObjectPickup p = (ObjectPickup)c;
                    EngineComponent ec = p.GetComponent(typeof(EngineComponent)) as EngineComponent;
                    sb.Append("\n    ").Append(p.name).Append(ec != null ? " (part, load id " + ec.loadID + ", condition " + ec.condition.ToString("0.##", CultureInfo.InvariantCulture) + ")" : "")
                        .Append(p.gameObject.activeInHierarchy ? "" : " inactive").Append(" at ").Append(DevCommands.At(p.transform.position));
                }
            }
            return sb.ToString();
        }

        // "item illegal": the trade good banned at the next border post (BorderLogic.bannedNumber is a
        // trade good's supplyNumber) with the item names that carry it.
        internal static string IllegalList()
        {
            string note;
            BorderLogic border = DevCommands.OnwardBorder(out note);
            if (border == null) { return "no border post onwards in this town"; }
            var names = new List<string>();
            foreach (KeyValuePair<string, GameObject> pair in Catalogue())
            {
                ObjectPickup p = pair.Value.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (p != null && p.isTradeGood && p.supplyNumber == border.bannedNumber) { names.Add(pair.Value.name); }
            }
            RouteGenerator g = Scene.Route();
            return "banned at " + border.name + ": trade good " + border.bannedNumber + " (" + (names.Count == 0 ? "no item of it in the catalogues" : string.Join(", ", names.ToArray())) + ")"
                + (g != null ? ", economy " + g.economyState : "") + "\n" + PostSigns();
        }

        // Every post of the scene: its town, direction, banned goods (Hard+'s second too), and which
        // prohibition marks and board are active (Hard mode switches them by the newspaper); and the
        // newspaper read of today.
        static string PostSigns()
        {
            var lines = new List<string>();
            GameObject d = GameObject.FindWithTag("Director");
            Director director = d != null ? d.GetComponent(typeof(Director)) as Director : null;
            lines.Add("newspaper read today: " + (director == null ? "?" : BigHardMode.ReadTown(director) < 0 ? "none" : "town " + BigHardMode.ReadTown(director))
                + (director != null ? " (day " + director.daysPassed + ")" : ""));
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                var b = (BorderLogic)o;
                var marks = new List<string>();
                GameObject board = null;
                if (b.bannedSigns != null)
                {
                    foreach (GameObject m in b.bannedSigns)
                    {
                        if (m == null) { continue; }
                        if (board == null && m.transform.parent != null) { board = m.transform.parent.gameObject; }
                        if (m.activeSelf && m.transform.localPosition == Vector3.zero) { marks.Add(m.name); }
                    }
                }
                int second = BigHardMode.SecondBannedGood(b);
                lines.Add(b.transform.root.name + "/" + b.name + " (town " + BigHardMode.TownOf(b.transform) + (b.isReturnBorder ? ", way home" : ", way out")
                    + "): banned " + b.bannedNumber + (second >= 0 ? " and " + second : "")
                    + ", marks shown: " + (marks.Count == 0 ? "none" : string.Join(", ", marks.ToArray()))
                    + (board != null ? ", board " + board.name + (board.activeSelf ? " shown" : " hidden") : ""));
            }
            return string.Join("\n", lines.ToArray());
        }

        // Items within a radius of the player (default DefaultRadius units) and everything in the boot.
        internal static string Items(string[] a)
        {
            float radius = DefaultRadius;
            if (a.Length > 1 && !float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out radius)) { return "not a number: " + a[1]; }
            Vector3 from = DevWorld.PlayerPosition();
            DragRigidbody hands = PlayerHands.Get();
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            GameObject boot = car == null ? null : car.bootInventory;
            GameObject roof = car == null ? null : car.roofInventory;
            var rows = new List<Row>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                ObjectPickup p = (ObjectPickup)o;
                // Parts installed in the car (and the scrapyard's gate) are not loose items.
                if (p.isInEngine || p.isInGateLock) { continue; }
                string where = "";
                if (hands != null) { int hand = PlayerHands.HandOf(hands, p.gameObject); if (hand >= 0) { where = Where[hand]; } }
                if (where == "" && boot != null && p.transform.IsChildOf(boot.transform)) { where = "boot"; }
                if (where == "" && roof != null && p.transform.IsChildOf(roof.transform)) { where = "roof"; }
                if (where == "" && p.inventoryPlacedAt != null)
                {
                    InventoryRelay relay = p.inventoryPlacedAt.GetComponent(typeof(InventoryRelay)) as InventoryRelay;
                    InventoryLogic inventory = relay != null && relay.inventoryBase != null ? relay.inventoryBase.GetComponent(typeof(InventoryLogic)) as InventoryLogic : null;
                    where = relay != null && relay.inventoryBase == boot ? "boot" : relay != null && relay.inventoryBase == roof ? "roof" : inventory != null && inventory.isHomeInventory ? "home storage" : "inventory";
                }
                float d = (p.transform.position - from).magnitude;
                if (where == "" && d > radius) { continue; }
                rows.Add(new Row { Pickup = p, Where = where == "" ? "world" : where, Distance = d });
            }
            rows.Sort((x, y) => x.Distance.CompareTo(y.Distance));
            var sb = new StringBuilder(rows.Count + " items within " + radius.ToString("0.#", CultureInfo.InvariantCulture) + " units and in the boot");
            for (int i = 0; i < rows.Count && i < MaxLines - 1; i++)
            {
                ObjectPickup p = rows[i].Pickup;
                EngineComponent engine = p.GetComponent(typeof(EngineComponent)) as EngineComponent;
                sb.Append('\n').Append(p.name).Append(", ").Append(rows[i].Where).Append(", ").Append(rows[i].Distance.ToString("0", CultureInfo.InvariantCulture)).Append(" units")
                    .Append(engine != null ? ", condition " + DevWorld.Num(engine.condition) + "/" + DevWorld.Num(engine.durability) : "")
                    .Append(", sell ").Append(DevWorld.Num(CheatShopsBuyEverything.SellValue(p))).Append(", buy ").Append(DevWorld.Num(p.buyValue))
                    .Append(p.isPurchased ? "" : ", unpurchased");
            }
            if (rows.Count > MaxLines - 1) { sb.Append("\n... ").Append(rows.Count - (MaxLines - 1)).Append(" more"); }
            return sb.ToString();
        }

        sealed class Row
        {
            internal ObjectPickup Pickup;
            internal string Where;
            internal float Distance;
        }

        internal static ObjectPickup NearestPickup(string text, float max, out float distance)
        {
            return NearestPickup(text, max, out distance, null);
        }

        // The nearest ObjectPickup whose name contains the text (ignoring case, spaces and underscores),
        // not one that hands already hold.
        static ObjectPickup NearestPickup(string text, float max, out float distance, DragRigidbody hands)
        {
            Vector3 from = DevWorld.PlayerPosition();
            string wanted = Normal(text);
            ObjectPickup best = null;
            distance = max;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                ObjectPickup p = (ObjectPickup)o;
                if (Normal(p.name).IndexOf(wanted, StringComparison.Ordinal) < 0) { continue; }
                if (hands != null && PlayerHands.HandOf(hands, p.gameObject) >= 0) { continue; }
                float d = (p.transform.position - from).magnitude;
                if (d <= distance) { distance = d; best = p; }
            }
            return best;
        }

        // The nearest good on a shop's shelf (not purchased, with a shop to return to) within HoldRange
        // that no hand holds: "item hold shelf", the click on a shelf good whatever the shop stocks.
        static ObjectPickup NearestShelfItem(DragRigidbody hands, out float distance)
        {
            Vector3 from = DevWorld.PlayerPosition();
            ObjectPickup best = null;
            distance = HoldRange;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                ObjectPickup p = (ObjectPickup)o;
                if (p.isPurchased || p.store == null || PlayerHands.HandOf(hands, p.gameObject) >= 0) { continue; }
                float d = (p.transform.position - from).magnitude;
                if (d <= distance) { distance = d; best = p; }
            }
            return best;
        }

        // Lower case without spaces, underscores, hyphens, and "(clone)", so "repair kit" finds RepairKit.
        static string Normal(string s)
        {
            return s.ToLowerInvariant().Replace("(clone)", "").Replace(" ", "").Replace("_", "").Replace("-", "");
        }

        static string List(Dictionary<string, GameObject> catalogue, string filter)
        {
            var names = new List<string>();
            foreach (KeyValuePair<string, GameObject> pair in catalogue)
            {
                if (filter == "" || Normal(pair.Value.name).IndexOf(Normal(filter), StringComparison.Ordinal) >= 0) { names.Add(pair.Value.name); }
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            var sb = new StringBuilder(names.Count + " items" + (filter == "" ? "" : " like " + filter) + " (item give [broken|stolen|illegal] <name> [n]):");
            var line = new StringBuilder();
            int lines = 0;
            foreach (string n in names)
            {
                if (line.Length + n.Length > 110) { sb.Append('\n').Append(line); line.Length = 0; lines++; if (lines >= MaxLines - 2) { line.Append("..."); break; } }
                line.Append(line.Length == 0 ? "" : ", ").Append(n);
            }
            if (line.Length > 0) { sb.Append('\n').Append(line); }
            return sb.ToString();
        }

        // An exact name wins, then the only item whose name contains the text; several give a list.
        static GameObject Match(Dictionary<string, GameObject> catalogue, string text, out string error)
        {
            string wanted = Normal(text);
            error = null;
            var found = new List<GameObject>();
            foreach (KeyValuePair<string, GameObject> pair in catalogue)
            {
                string n = Normal(pair.Value.name);
                if (n == wanted) { return pair.Value; }
                if (n.IndexOf(wanted, StringComparison.Ordinal) >= 0) { found.Add(pair.Value); }
            }
            if (found.Count == 1) { return found[0]; }
            if (found.Count == 0) { error = "no item named like " + text + "; item names lists them"; return null; }
            var sb = new StringBuilder(found.Count + " items like " + text + ":");
            for (int i = 0; i < found.Count && i < 10; i++) { sb.Append(i == 0 ? " " : ", ").Append(found[i].name); }
            error = sb.ToString();
            return null;
        }

        // Prefabs by normalised name; the first source of a name wins (the spawners' arrays before the
        // loaded pickups).
        static Dictionary<string, GameObject> Catalogue()
        {
            var all = new Dictionary<string, GameObject>();
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Store)))
            {
                Store s = (Store)o;
                Add(all, s.toolCatalogue, s.supplyCatalogue, s.gasCanCatalogue, s.repairKitCatalogue, s.tyreRepairKitCatalogue, s.waterCatalogue, s.oilCatalogue, s.crateSpawnCatalogue, s.offRoadTyre, s.onRoadTyre, s.wetTyre);
            }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(ScrapYard)))
            {
                ScrapYard y = (ScrapYard)o;
                if (y.spawnCatalogue != null) { Add(all, y.spawnCatalogue.ToArray()); }
            }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(abandonCar)))
            {
                abandonCar w = (abandonCar)o;
                Add(all, w.engineBlocks, w.airFilters, w.carburettors, w.ignitionCoils, w.fuelTanks, w.batteries, w.waterTanks, w.tyres, w.bootSpawns, w.paintAndDecals);
            }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(BoxContents))) { Add(all, ((BoxContents)o).supplies); }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(EngineComponentsCataloguePage)))
            {
                EngineComponentsCataloguePage page = (EngineComponentsCataloguePage)o;
                if (page.prefabs != null) { Add(all, page.prefabs.ToArray()); }
                if (page.prefabPaintDecals != null) { Add(all, page.prefabPaintDecals.ToArray()); }
            }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(ObjectPickup)))
            {
                ObjectPickup p = (ObjectPickup)o;
                Add(all, new[] { p.gameObject });
            }
            return all;
        }

        static void Add(Dictionary<string, GameObject> all, params GameObject[][] sources)
        {
            foreach (GameObject[] source in sources)
            {
                if (source == null) { continue; }
                foreach (GameObject go in source)
                {
                    if (go == null || go.GetComponent(typeof(ObjectPickup)) == null) { continue; }
                    string key = Normal(go.name);
                    if (key.Length > 0 && !all.ContainsKey(key)) { all[key] = go; }
                }
            }
        }
    }
}
