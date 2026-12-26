using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // The goods in an inventory (InventoryLogic: the boot, the roof rack, a home shelf, a basket).
    // The game keeps an item in a place of its size: the single places are inventorySlots, every
    // larger size has places of its own (slot<WxHxD>, other objects than the single places they
    // cover), and the tyres hang on the wheel holders. Code that looks for goods goes through this
    // class, so no size is left out; a test checks that Places covers every place field of
    // InventoryLogic and that no other code reads those fields, except where single places or free
    // places are meant.
    internal static class Cargo
    {
        internal static InventoryLogic Of(GameObject inventory)
        {
            return inventory == null ? null : inventory.GetComponent(typeof(InventoryLogic)) as InventoryLogic;
        }

        // The car's inventories: the boot and, with roof, the roof rack (its inventory exists
        // without a fitted roof rack too).
        internal static List<InventoryLogic> OfCar(CarLogic car, bool roof)
        {
            var inventories = new List<InventoryLogic>();
            if (car == null) { return inventories; }
            InventoryLogic boot = Of(car.bootInventory);
            if (boot != null) { inventories.Add(boot); }
            InventoryLogic rack = roof ? Of(car.roofInventory) : null;
            if (rack != null) { inventories.Add(rack); }
            return inventories;
        }

        // Every place of the inventory, of all sizes, and the wheel holders.
        internal static List<Transform> Places(InventoryLogic logic)
        {
            var places = new List<Transform>();
            if (logic == null) { return places; }
            if (logic.inventorySlots != null) { foreach (GameObject slot in logic.inventorySlots) { if (slot != null) { places.Add(slot.transform); } } }
            Transform[][] large =
            {
                logic.slot3x2x1, logic.slot2x2x1, logic.slot2x1x2, logic.slot2x2x2, logic.slot2x2x3, logic.slot3x2x3,
                logic.slot4x2x2, logic.slot4x2x3, logic.slot4x1x1, logic.slot4x2x1, logic.slot2x1x3,
            };
            foreach (Transform[] slots in large) { if (slots != null) { foreach (Transform slot in slots) { if (slot != null) { places.Add(slot); } } } }
            foreach (GameObject holder in new[] { logic.wheelHolder1, logic.wheelHolder2, logic.wheelHolder3, logic.wheelHolder4 })
            {
                if (holder != null) { places.Add(holder.transform); }
            }
            return places;
        }

        // The items lying in the inventory's places; a container counts once with what it holds.
        internal static List<ObjectPickup> Items(InventoryLogic logic)
        {
            var items = new List<ObjectPickup>();
            foreach (Transform place in Places(logic)) { AddItems(place, items); }
            return items;
        }

        // The items lying in the inventories and, at any depth, in the containers among them.
        internal static Contents Deep(IEnumerable<InventoryLogic> inventories)
        {
            var contents = new Contents();
            foreach (InventoryLogic logic in inventories)
            {
                foreach (ObjectPickup item in Items(logic)) { contents.Add(item, null); }
            }
            return contents;
        }

        // Only items lying in a place count; an item's own parts that carry an ObjectPickup of their
        // own (such as on the jack) are not separate goods.
        static void AddItems(Transform place, List<ObjectPickup> items)
        {
            if (place == null) { return; }
            foreach (Transform child in place)
            {
                var item = child.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (item != null) { items.Add(item); }
            }
        }

        internal sealed class Contents
        {
            internal readonly List<ObjectPickup> Items = new List<ObjectPickup>();
            readonly HashSet<int> seen = new HashSet<int>();
            readonly Dictionary<int, List<ObjectPickup>> inside = new Dictionary<int, List<ObjectPickup>>();

            // The items lying directly in the container; empty for anything else.
            internal List<ObjectPickup> In(ObjectPickup container)
            {
                List<ObjectPickup> items;
                return inside.TryGetValue(container.GetInstanceID(), out items) ? items : new List<ObjectPickup>();
            }

            // A container is a basket, with an inventory of its own on one of its children, or a
            // crate with its goods in BoxContents.slots.
            internal void Add(ObjectPickup item, ObjectPickup container)
            {
                if (item == null || !seen.Add(item.GetInstanceID())) { return; }
                Items.Add(item);
                if (container != null)
                {
                    List<ObjectPickup> items;
                    if (!inside.TryGetValue(container.GetInstanceID(), out items)) { items = new List<ObjectPickup>(); inside[container.GetInstanceID()] = items; }
                    items.Add(item);
                }
                var held = new List<ObjectPickup>();
                foreach (Component c in item.GetComponentsInChildren(typeof(InventoryLogic))) { held.AddRange(Cargo.Items((InventoryLogic)c)); }
                foreach (Component c in item.GetComponentsInChildren(typeof(BoxContents)))
                {
                    Transform[] slots = ((BoxContents)c).slots;
                    if (slots != null) { foreach (Transform slot in slots) { AddItems(slot, held); } }
                }
                foreach (ObjectPickup p in held) { Add(p, item); }
            }
        }
    }
}
