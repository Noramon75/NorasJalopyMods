using UnityEngine;

namespace JalopyMod
{
    // Basket collects goods: with a basket (an item with its own inventory) in hand 1, a picked-up
    // item goes into the basket instead of staying in the hand. The game picks the item up as
    // usual (item to hand 1, basket to hand 2); when that is done, the basket's own
    // InventoryLogic.InstantTrigger() places the item from hand 1 into the basket, and the game
    // moves the basket back to hand 1 (MoveItemsRightInventory). Items that do not fit stay in
    // the hand.
    public static class BasketCollect
    {
        const float Timeout = 3f;

        static GameObject pendingItem;
        static GameObject pendingBasket;
        static float pendingSince;

        // Prefix of ObjectPickup.PickUp(): remember the item when a basket is in hand 1.
        public static void BeforePickUp(ObjectPickup item)
        {
            Camera cam = Camera.main;
            if (cam == null) { return; }
            DragRigidbody drag = cam.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
            if (drag == null || drag.isHolding1 == null) { return; }
            GameObject basket = drag.isHolding1;
            if (basket == item.gameObject || BasketInventory(basket) == null || BasketInventory(item.gameObject) != null) { return; }
            pendingItem = item.gameObject;
            pendingBasket = basket;
            pendingSince = Time.time;
        }

        // Prefix of DragRigidbody.Update(): once the pick-up is finished, put the item into the basket.
        public static void Tick(DragRigidbody drag)
        {
            if (pendingItem == null) { return; }
            if (Time.time - pendingSince > Timeout || pendingBasket == null) { Clear(); return; }
            if (drag.pickingUp) { return; }
            if (drag.isHolding1 != pendingItem || drag.isHolding2 != pendingBasket) { Clear(); return; }
            InventoryLogic inventory = BasketInventory(pendingBasket);
            if (inventory == null || inventory.slotsAvailable <= 0) { Clear(); return; }
            // Does nothing while the basket is busy; then it is tried again in the next frame.
            inventory.InstantTrigger();
            if (drag.isHolding1 != pendingItem) { Clear(); }
        }

        static void Clear()
        {
            pendingItem = null;
            pendingBasket = null;
        }

        // A carried container: an inventory below the item that is not a home or crate inventory.
        static InventoryLogic BasketInventory(GameObject go)
        {
            InventoryLogic inventory = go.GetComponentInChildren(typeof(InventoryLogic)) as InventoryLogic;
            if (inventory == null || inventory.isHomeInventory || inventory.isCrateInventory) { return null; }
            return inventory;
        }
    }
}
