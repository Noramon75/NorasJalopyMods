using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Car key kept when getting into the car (key KeyInHandFix). DragRigidbody.DropAllItems,
    // which sitting down in the car (SeatLogic.Trigger), going to bed (BedLogic), and the magazine
    // run, throws everything the player holds except a car key in hand 1: the tests for hand 2 and
    // hand 3 have no key exception, so a key held in one of them is thrown into the car like any
    // other item (docs/game/player.md). With the fix the key is taken out of hand 2 or 3 before the
    // method runs and put into hand 1 after it, where the game keeps it.
    public static class FixKeyInHand
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.KeyInHandFix);
        static GameObject key;

        // Prefix of DragRigidbody.DropAllItems.
        public static void Before(DragRigidbody hands)
        {
            key = null;
            if (!on.On || hands == null) { return; }
            if (IsKey(hands.isHolding2)) { key = hands.isHolding2; hands.isHolding2 = null; }
            else if (IsKey(hands.isHolding3)) { key = hands.isHolding3; hands.isHolding3 = null; }
        }

        // Postfix of DragRigidbody.DropAllItems: hand 1 is empty then (the method clears all three).
        public static void After(DragRigidbody hands)
        {
            GameObject kept = key;
            key = null;
            if (kept == null || hands == null) { return; }
            hands.isHolding2 = kept;
            hands.Holding2ToHands();
        }

        // The game's own test: the held object is named CarKey.
        static bool IsKey(GameObject held) { return held != null && held.transform.name == "CarKey"; }
    }
}
