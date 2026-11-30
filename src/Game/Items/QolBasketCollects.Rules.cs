namespace NorasJalopyMods
{
    // Pure rules of Basket collects (docs/basket-collect.md), engine-free so the app-side tests can
    // check them. Hands are the three fields DragRigidbody.isHolding1..3, index 0..2.
    internal static class QolBasketCollectsRules
    {
        // How InventoryLogic.InstantTrigger places an item of the given dimensions: Small (1x1x1)
        // into the next free inventory slot, Tall (1x2x1, bottles) into a slot with a free slot
        // above it, Slots into one of the inventory's slot<X>x<Y>x<Z> arrays. None: the game has no
        // placement for that size and does nothing.
        public enum Shape { None, Small, Tall, Slots }

        // The sizes with a slot array of their own, as InventoryLogic.InstantTrigger tests them.
        static readonly string[] SlotShapes = { "2x2x1", "3x2x1", "2x1x2", "2x2x2", "2x2x3", "2x1x3", "3x2x3", "4x2x2", "4x2x3", "4x1x1", "4x2x1" };

        public static string SizeName(int x, int y, int z) { return x + "x" + y + "x" + z; }

        public static Shape ShapeOf(int x, int y, int z)
        {
            if (x == 1 && y == 1 && z == 1) { return Shape.Small; }
            if (x == 1 && y == 2 && z == 1) { return Shape.Tall; }
            string name = SizeName(x, y, z);
            foreach (string s in SlotShapes) { if (s == name) { return Shape.Slots; } }
            return Shape.None;
        }

        // Items InventoryLogic.Trigger (the player's click on an inventory) refuses with an error:
        // the car key, the passport, and the wallet (objectID 0 and these names). InstantTrigger
        // has no such test, so the mod makes it.
        public static bool IsPersonal(string name, int objectID)
        {
            return objectID == 0 && (name == "CarKey" || name == "PassportStuff" || name == "Wallet");
        }

        // The hand fields for the placement: the item first (InstantTrigger always takes
        // isHolding1), then the other hands in their order. After the placement the game sets
        // isHolding1 to null and calls MoveItemsRightInventory, which then gives back exactly the
        // other hands in their old order (AfterPlacement).
        public static T[] Arrange<T>(T[] hands, int itemIndex) where T : class
        {
            var result = new T[3];
            result[0] = hands[itemIndex];
            int n = 1;
            for (int i = 0; i < 3; i++)
            {
                if (i != itemIndex) { result[n++] = hands[i]; }
            }
            return result;
        }

        // What DragRigidbody.MoveItemsRightInventory makes of the hands once the placement has
        // set isHolding1 to null (game 1.0): nothing without a second hand; with a third hand
        // 2 -> 1, 3 -> 2, 1 (null) -> 3; else 2 -> 1, 1 (null) -> 2.
        public static T[] AfterPlacement<T>(T[] arranged) where T : class
        {
            T h2 = arranged[1], h3 = arranged[2];
            if (h2 == null) { return new T[] { null, null, h3 }; }
            if (h3 != null) { return new T[] { h2, h3, null }; }
            return new T[] { h2, null, null };
        }

        // The first hand that is free, or -1: ObjectPickup.PickUp fills hand 1, then 2, then 3 and
        // refuses with all three full.
        public static int FreeHand<T>(T[] hands) where T : class
        {
            for (int i = 0; i < 3; i++) { if (hands[i] == null) { return i; } }
            return -1;
        }
    }
}
