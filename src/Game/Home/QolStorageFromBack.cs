using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Home storage fills from the back (QoL > Home, key StorageFromBack), docs/game/home.md. A storage
    // shelf (HomeStorageClipboard.storagePrefab) has one InventoryLogic with 48 small places in two
    // boxes and markers for the larger item sizes; the game takes the first free one in their
    // order, which begins at the front, and saves an item with its place's index. Turning the
    // places of each box about the box's middle keeps that order, the sizes, and the save, and only
    // moves the first places to the back. The shelf, the boxes' meshes, and the tyre holders stay.
    public static class QolStorageFromBack
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.StorageFromBack);
        // The tyre holders carry the same script as the places.
        const string TyreHolder = "WheelHolder";

        // Prefix of ShelfInventoryTweens.Start: runs once for every shelf, bought or loaded. Items
        // that a load has put into the places already are their children and turn with them.
        public static void Turn(ShelfInventoryTweens shelf)
        {
            if (!on.On || shelf == null) { return; }
            InventoryLogic inventory = shelf.GetComponent(typeof(InventoryLogic)) as InventoryLogic;
            if (inventory == null || inventory.inventorySlots == null || inventory.inventorySlots.Length == 0) { return; }
            Transform root = shelf.transform;
            var min = new Vector2[2];
            var max = new Vector2[2];
            var seen = new bool[2];
            foreach (GameObject slot in inventory.inventorySlots)
            {
                if (slot == null) { continue; }
                Vector3 p = root.InverseTransformPoint(slot.transform.position);
                int box = QolStorageFromBackRules.Box(p.y);
                var at = new Vector2(p.x, p.y);
                min[box] = seen[box] ? Vector2.Min(min[box], at) : at;
                max[box] = seen[box] ? Vector2.Max(max[box], at) : at;
                seen[box] = true;
            }
            int turned = 0;
            foreach (Component c in shelf.GetComponentsInChildren(typeof(InventoryRelay), true))
            {
                Transform place = c.transform;
                // An item in a place can have places of its own (a basket): it turns with its place.
                if (place == root || place.name.StartsWith(TyreHolder) || Inside(place, root)) { continue; }
                int box = QolStorageFromBackRules.Box(root.InverseTransformPoint(place.position).y);
                if (!seen[box]) { continue; }
                var middle = new Vector3(QolStorageFromBackRules.Middle(min[box].x, max[box].x), QolStorageFromBackRules.Middle(min[box].y, max[box].y), 0f);
                place.RotateAround(root.TransformPoint(middle), root.forward, 180f);
                turned++;
            }
            Log(Level.Debug, "Home storage: " + turned + " places of a shelf turned");
        }

        // Below another place, not only below the shelf or one of its groups.
        static bool Inside(Transform place, Transform root)
        {
            for (Transform t = place.parent; t != null && t != root; t = t.parent)
            {
                if (t.GetComponent(typeof(InventoryRelay)) != null) { return true; }
            }
            return false;
        }
    }
}
