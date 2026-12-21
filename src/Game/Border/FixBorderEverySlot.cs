using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Border search checks every slot size (key BorderEverySlotFix). BorderLogic.PerformBootSearch
    // looks only at the items lying directly in the small slots of the boot and the roof rack
    // (InventoryLogic.inventorySlots) and into the small slots of baskets in the large slots; an
    // item in a large slot (slot3x2x3 and the other slotNxNxN arrays), on a wheel holder, in a
    // basket's large slot, or in a crate is never checked. With the fix, after the game's boot
    // search (from BorderSearchDone, before the guard announces the fine) every item in those slots
    // and in the baskets and crates among them is checked with the game's own test and counted in bannedGoodsFound and
    // stolenGoodsFound; the items the game's loops already took are marked by BorderItemRemove and
    // skipped. The crate search of the game's roll (searchState 2) is left as it is.
    public static class FixBorderEverySlot
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderEverySlotFix);

        internal static void Search(BorderLogic border)
        {
            if (!on.On || border == null || border.carLogic == null || !FixBorderEverySlotRules.Completes(border.searchState)) { return; }
            var car = border.carLogic.GetComponent(typeof(CarLogic)) as CarLogic;
            if (car == null) { return; }
            var found = new Found();
            Collect(car.bootInventory == null ? null : car.bootInventory.GetComponent(typeof(InventoryLogic)) as InventoryLogic, found);
            var extras = border.carLogic.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
            if (extras != null && extras.roofRackInstalled && car.roofInventory != null)
            {
                Collect(car.roofInventory.GetComponent(typeof(InventoryLogic)) as InventoryLogic, found);
            }
            // The deepest first: a container's goods are decided before the container itself.
            found.Items.Sort((a, b) => Depth(b.transform).CompareTo(Depth(a.transform)));

            var removed = new HashSet<int>();
            int banned = 0, stolen = 0;
            var names = new List<string>();
            foreach (ObjectPickup p in found.Items)
            {
                if (p == null) { continue; }
                FixBorderEverySlotRules.Find verdict = Classify(p, border);
                if (verdict == FixBorderEverySlotRules.Find.Ignore) { continue; }
                int staying = Staying(p, found, removed);
                if (FixBorderEverySlotRules.Keeps(verdict, staying))
                {
                    Log(Level.Info, "Border search, every slot size: " + p.name + " stays, it holds " + staying + " other item(s)");
                    continue;
                }
                if (verdict == FixBorderEverySlotRules.Find.Banned) { banned++; border.bannedGoodsFound++; }
                else { stolen++; border.stolenGoodsFound++; }
                names.Add(p.name);
                Remove(p, border, verdict == FixBorderEverySlotRules.Find.Stolen, removed);
            }
            if (banned + stolen == 0) { return; }
            Log(Level.Info, "Border search, every slot size: " + banned + " banned and " + stolen + " stolen item(s) the game's search misses (" + string.Join(", ", names.ToArray()) + ")");
        }

        // The items found, and for each container (by instance ID) the items lying in it.
        sealed class Found
        {
            internal readonly List<ObjectPickup> Items = new List<ObjectPickup>();
            internal readonly HashSet<int> Seen = new HashSet<int>();
            internal readonly Dictionary<int, List<ObjectPickup>> Contents = new Dictionary<int, List<ObjectPickup>>();
        }

        static FixBorderEverySlotRules.Find Classify(ObjectPickup p, BorderLogic border)
        {
            bool leaving = BorderItemRemove.Leaving(p);
            bool fitted = p.isInEngine || p.isInGateLock;
            bool personal = BigBorderGroundSearchRules.IsPersonal(p.name, p.objectID);
            if (leaving || fitted || personal) { return FixBorderEverySlotRules.Find.Ignore; }
            // The car search's reads with the mods that change them, read only where needed so
            // their log lines come for the items that count.
            bool isBanned = p.isTradeGood && CheatNoIllegalGoods.IsBanned(p.supplyNumber, border.bannedNumber, border);
            bool purchased = p.isTradeGood || CheatIgnoreStolenGoods.Purchased(p.isPurchased);
            return FixBorderEverySlotRules.Classify(false, false, false, p.isTradeGood, isBanned, purchased);
        }

        // Every item in the inventory's slots of all sizes and on its wheel holders, and the items
        // inside the containers among them: a basket's own inventory (on one of its children) and
        // a crate's slots (BoxContents.slots), at any depth. Only items lying in a slot count; an
        // item's own parts that carry an ObjectPickup of their own are not separate goods.
        static void Collect(InventoryLogic logic, Found found)
        {
            if (logic == null) { return; }
            foreach (Transform root in Slots(logic))
            {
                foreach (Transform child in root) { Add(child.GetComponent(typeof(ObjectPickup)) as ObjectPickup, null, found); }
            }
        }

        static List<Transform> Slots(InventoryLogic logic)
        {
            var roots = new List<Transform>();
            if (logic.inventorySlots != null) { foreach (GameObject slot in logic.inventorySlots) { if (slot != null) { roots.Add(slot.transform); } } }
            Transform[][] large =
            {
                logic.slot3x2x1, logic.slot2x2x1, logic.slot2x1x2, logic.slot2x2x2, logic.slot2x2x3, logic.slot3x2x3,
                logic.slot4x2x2, logic.slot4x2x3, logic.slot4x1x1, logic.slot4x2x1, logic.slot2x1x3,
            };
            foreach (Transform[] slots in large) { if (slots != null) { foreach (Transform t in slots) { if (t != null) { roots.Add(t); } } } }
            foreach (GameObject holder in new[] { logic.wheelHolder1, logic.wheelHolder2, logic.wheelHolder3, logic.wheelHolder4 })
            {
                if (holder != null) { roots.Add(holder.transform); }
            }
            return roots;
        }

        static void Add(ObjectPickup p, ObjectPickup container, Found found)
        {
            if (p == null || !found.Seen.Add(p.GetInstanceID())) { return; }
            found.Items.Add(p);
            if (container != null)
            {
                List<ObjectPickup> list;
                if (!found.Contents.TryGetValue(container.GetInstanceID(), out list)) { list = new List<ObjectPickup>(); found.Contents[container.GetInstanceID()] = list; }
                list.Add(p);
            }
            foreach (Component c in p.GetComponentsInChildren(typeof(InventoryLogic)))
            {
                foreach (Transform root in Slots((InventoryLogic)c))
                {
                    foreach (Transform child in root) { Add(child.GetComponent(typeof(ObjectPickup)) as ObjectPickup, p, found); }
                }
            }
            foreach (Component c in p.GetComponentsInChildren(typeof(BoxContents)))
            {
                var box = (BoxContents)c;
                if (box.slots == null) { continue; }
                foreach (Transform slot in box.slots)
                {
                    if (slot == null) { continue; }
                    foreach (Transform child in slot) { Add(child.GetComponent(typeof(ObjectPickup)) as ObjectPickup, p, found); }
                }
            }
        }

        static int Depth(Transform t)
        {
            int depth = 0;
            for (Transform p = t.parent; p != null; p = p.parent) { depth++; }
            return depth;
        }

        // The items lying in container p that stay: not taken by a search and not removed here.
        static int Staying(ObjectPickup p, Found found, HashSet<int> removed)
        {
            List<ObjectPickup> contents;
            if (!found.Contents.TryGetValue(p.GetInstanceID(), out contents)) { return 0; }
            int staying = 0;
            foreach (ObjectPickup inside in contents)
            {
                if (inside == null || removed.Contains(inside.GetInstanceID()) || BorderItemRemove.Leaving(inside)) { continue; }
                staying++;
            }
            return staying;
        }

        // An item in a slot leaves through the game's BorderRemoveFromInventory, which frees the
        // slot and the weight it added (and, through BorderItemRemove, records a stolen item's
        // price for Hard mode). That coroutine needs the slot's InventoryRelay: a tyre on a wheel
        // holder is taken off with InventoryLogic.WheelOut, and goods in a crate, which lie in the
        // crate's slots without an inventory, leave the crate's count (BoxContents.spawnedItems, as
        // when they are picked out of it); both are destroyed directly.
        static void Remove(ObjectPickup p, BorderLogic border, bool stolen, HashSet<int> removed)
        {
            removed.Add(p.GetInstanceID());
            GameObject at = p.inventoryPlacedAt;
            if (at != null && at.GetComponent(typeof(InventoryRelay)) != null)
            {
                p.StartCoroutine(p.BorderRemoveFromInventory());
                return;
            }
            if (at != null && at.transform.parent != null)
            {
                var holder = at.transform.parent.GetComponent(typeof(InventoryLogic)) as InventoryLogic;
                if (holder != null) { holder.WheelOut(p.gameObject); }
            }
            BoxContents crate = Crate(p.transform.parent);
            if (crate != null && crate.spawnedItems > 0) { crate.spawnedItems--; }
            if (stolen) { BigHardMode.StolenFound(border, new List<float> { p.buyValue }); }
            Object.Destroy(p.gameObject);
        }

        static BoxContents Crate(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                var box = t.GetComponent(typeof(BoxContents)) as BoxContents;
                if (box != null) { return box; }
            }
            return null;
        }
    }
}
