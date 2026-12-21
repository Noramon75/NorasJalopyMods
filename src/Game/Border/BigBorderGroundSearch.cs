using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Border search includes the ground, a part of Hard mode's border control (docs/game/border.md).
    // The game's searches look only into the slots of the boot and the roof rack, so goods put
    // down before the check and loaded again afterwards pass. Search runs from the shared hook
    // BorderSearchDone (prefix of BorderLogic.BannedGoodsSearch, which both searches start after
    // counting the car's goods and before the fine is announced) and adds what lies free around
    // the post to the same counters, so the game's speech and fine cover it.
    // Free means no parent: a dropped item (ObjectPickup.Drop clears the parent; loose items in
    // the cabin too), an item in the player's hands (parented to the hand holders), and the
    // content of a basket that is itself free. Fitted parts, inventory slots, shop shelves, and
    // the props of the town hubs all have a parent and stay out. Free items already lying near a
    // post when it is first seen (Baseline, from the BorderUpdate hook) are its scenery and stay too.
    public static class BigBorderGroundSearch
    {
        const int BasketID = 210;
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderGroundSearch);

        // Per post (instance id): the instance ids of the free items in the search box at the first sight.
        static readonly Dictionary<int, HashSet<int>> baselines = new Dictionary<int, HashSet<int>>();

        internal static bool On { get { return on.On; } }

        // From BorderUpdate.Tick: the post's scenery, recorded once per post.
        internal static void Baseline(BorderLogic border)
        {
            int id = border.GetInstanceID();
            if (baselines.ContainsKey(id)) { return; }
            var seen = new HashSet<int>();
            DragRigidbody hands = PlayerHands.Get();
            foreach (Object o in Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                var p = (ObjectPickup)o;
                if (p.transform.parent != null || (hands != null && PlayerHands.Holds(hands, p.gameObject))) { continue; }
                if (Near(p.transform.position, border)) { seen.Add(p.GetInstanceID()); }
            }
            baselines[id] = seen;
            if (seen.Count > 0) { Log(Level.Debug, "Border search includes the ground: " + seen.Count + " item(s) lie near " + border.name + " as scenery"); }
        }

        internal static void Search(BorderLogic border)
        {
            if (!on.On || (object)border == null) { return; }
            HashSet<int> scenery;
            baselines.TryGetValue(border.GetInstanceID(), out scenery);
            DragRigidbody hands = PlayerHands.Get();
            int banned = 0, stolen = 0;
            // The shop prices of the stolen finds (Hard mode fines them at their price).
            var prices = new List<float>();
            var remove = new List<ObjectPickup>();
            // Basket content already on its way out: BorderRemoveFromInventory clears the slot a frame later.
            var leaving = new HashSet<int>();

            foreach (Object o in Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                var p = (ObjectPickup)o;
                bool held = hands != null && PlayerHands.Holds(hands, p.gameObject);
                bool free = held || p.transform.parent == null;
                if (!free) { continue; }
                bool inBox = Near(p.transform.position, border);
                bool isScenery = scenery != null && scenery.Contains(p.GetInstanceID());
                if (p.objectID == BasketID && inBox && !isScenery)
                {
                    // A free basket's content, as the car search looks into the baskets in the boot.
                    foreach (ObjectPickup inside in BasketContent(p))
                    {
                        BigBorderGroundSearchRules.Find found = Classify(inside, border, true, true, false);
                        if (found == BigBorderGroundSearchRules.Find.Ignore) { continue; }
                        if (found == BigBorderGroundSearchRules.Find.Banned) { banned++; } else { stolen++; prices.Add(inside.buyValue); }
                        // Frees the basket's slot and the weight it added, then destroys the item.
                        leaving.Add(inside.GetInstanceID());
                        inside.StartCoroutine(inside.BorderRemoveFromInventory());
                    }
                }
                BigBorderGroundSearchRules.Find verdict = Classify(p, border, free, inBox, isScenery);
                if (verdict == BigBorderGroundSearchRules.Find.Ignore) { continue; }
                if (p.objectID == BasketID && HoldsOther(p, leaving))
                {
                    // An unpaid basket with goods of the player's own in it stays, so they are not destroyed with it.
                    Log(Level.Info, "Border search includes the ground: an unpaid basket with other items in it stays");
                    continue;
                }
                if (verdict == BigBorderGroundSearchRules.Find.Banned) { banned++; } else { stolen++; prices.Add(p.buyValue); }
                remove.Add(p);
            }

            foreach (ObjectPickup p in remove)
            {
                if (hands != null && PlayerHands.Release(hands, p.gameObject)) { PlayerHands.ResetLayer(p.gameObject); }
                LeaveCleanupList(p);
                Object.Destroy(p.gameObject);
            }
            if (banned + stolen == 0) { return; }
            border.bannedGoodsFound += banned;
            border.stolenGoodsFound += stolen;
            BigHardMode.StolenFound(border, prices);
            Log(Level.Info, "Border search includes the ground: " + banned + " banned and " + stolen + " stolen item(s) found around " + border.name);
        }

        static BigBorderGroundSearchRules.Find Classify(ObjectPickup p, BorderLogic border, bool free, bool inBox, bool isScenery)
        {
            var item = new BigBorderGroundSearchRules.Item
            {
                Name = p.name, ObjectID = p.objectID, Free = free, InBox = inBox, Baseline = isScenery,
                InEngine = p.isInEngine, InGateLock = p.isInGateLock, BeingRemoved = p.isBeingRemoved, TradeGood = p.isTradeGood,
            };
            // The car search's own reads, with the mods that change them: Hard+'s second banned
            // good and Goods never banned, Stolen goods are ignored. Only read where the rule needs them,
            // so their log lines come for the items that count.
            if (!free || !inBox || isScenery || p.isInEngine || p.isInGateLock || p.isBeingRemoved || BigBorderGroundSearchRules.IsPersonal(p.name, p.objectID))
            {
                return BigBorderGroundSearchRules.Find.Ignore;
            }
            if (item.TradeGood) { item.Banned = CheatNoIllegalGoods.IsBanned(p.supplyNumber, border.bannedNumber, border); }
            else { item.Purchased = CheatIgnoreStolenGoods.Purchased(p.isPurchased); }
            return BigBorderGroundSearchRules.Classify(item);
        }

        // The item lies in the post's search box (HelperBorderBoxes.Frame.Search, aligned with the
        // gate; the square on the world axes while the gate is not known), within
        // GroundSearchHalfHeight above or below the post.
        static bool Near(Vector3 item, BorderLogic border)
        {
            Vector3 d = item - border.transform.position;
            HelperBorderBoxes.Frame frame = HelperBorderBoxes.Of(border);
            if (frame == null)
            {
                return BigBorderGroundSearchRules.InSearchBox(d.x, d.y, d.z, 0f, 1f, HelperBorderTuning.GroundSearchHalf, HelperBorderTuning.GroundSearchHalfHeight);
            }
            if (System.Math.Abs(d.y) > HelperBorderTuning.GroundSearchHalfHeight) { return false; }
            float[] box = frame.Search;
            return BigBorderZoneRules.Outside(item.x, item.z, frame.gx, frame.gz, frame.nx, frame.nz, box[0], box[1], box[2], box[3]) == BigBorderZoneRules.Edge.None;
        }

        // The items in the slots of a basket (its child 0 holds the basket's InventoryLogic).
        static List<ObjectPickup> BasketContent(ObjectPickup basket)
        {
            var items = new List<ObjectPickup>();
            if (basket.transform.childCount == 0) { return items; }
            var inventory = basket.transform.GetChild(0).GetComponent(typeof(InventoryLogic)) as InventoryLogic;
            if (inventory == null || inventory.inventorySlots == null) { return items; }
            foreach (GameObject slot in inventory.inventorySlots)
            {
                if (slot == null) { continue; }
                foreach (Transform t in slot.transform)
                {
                    var p = t.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                    if (p != null && !p.isBeingRemoved) { items.Add(p); }
                }
            }
            return items;
        }

        // The basket still holds an item that is not on its way out.
        static bool HoldsOther(ObjectPickup basket, HashSet<int> leaving)
        {
            foreach (ObjectPickup p in BasketContent(basket))
            {
                if (!leaving.Contains(p.GetInstanceID())) { return true; }
            }
            return false;
        }

        // A dropped item is in RouteGenerator.cratesToBeCleanedUp (ObjectPickup.Drop adds it); it
        // leaves the list as ObjectPickup.PickUp takes it out, so the list keeps no destroyed item.
        static void LeaveCleanupList(ObjectPickup p)
        {
            RouteGenerator g = Scene.Route();
            int index = p.isInGarbageCollection;
            if (g == null || index < 0 || index >= g.cratesToBeCleanedUp.Count) { return; }
            g.cratesToBeCleanedUp.RemoveAt(index);
            g.UpdateGarbageCollection(index);
            p.isInGarbageCollection = -1;
        }
    }
}
