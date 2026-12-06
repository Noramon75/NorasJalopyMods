using UnityEngine;

namespace NorasJalopyMods
{
    // The player's hands: DragRigidbody on the player camera, with up to three held items
    // (isHolding1 is the item in the hand, 2 and 3 the slots beside it). Shared by the mods that
    // take items out of the hands or check what is held.
    internal static class PlayerHands
    {
        // The DragRigidbody on Camera.main, or null.
        internal static DragRigidbody Get()
        {
            Camera cam = Camera.main;
            return cam == null ? null : cam.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
        }

        internal static GameObject[] Held(DragRigidbody hands)
        {
            return new[] { hands.isHolding1, hands.isHolding2, hands.isHolding3 };
        }

        // 0, 1, or 2 for the slot holding go, -1 when go is null or not held.
        internal static int HandOf(DragRigidbody hands, GameObject go)
        {
            if (go == null) { return -1; }
            if (hands.isHolding1 == go) { return 0; }
            if (hands.isHolding2 == go) { return 1; }
            if (hands.isHolding3 == go) { return 2; }
            return -1;
        }

        // go is in one of the three slots (for a null go: a slot is empty).
        internal static bool Holds(DragRigidbody hands, GameObject go)
        {
            return go == hands.isHolding1 || go == hands.isHolding2 || go == hands.isHolding3;
        }

        // Takes go out of the hands without dropping it, as the game does when an item is put
        // down: from slot 1 the item of slot 2 moves into the hand (Holding2ToHands), else the
        // slot is cleared. False when go is in no slot.
        internal static bool Release(DragRigidbody hands, GameObject go)
        {
            if (hands.isHolding1 == go) { if (hands.isHolding2 != null) { hands.Holding2ToHands(); } else { hands.isHolding1 = null; } }
            else if (hands.isHolding2 == go) { hands.isHolding2 = null; }
            else if (hands.isHolding3 == go) { hands.isHolding3 = null; }
            else { return false; }
            return true;
        }

        // A released item leaves the hand layer: its tween stops and it and its active children
        // go back to the layer "Default".
        internal static void ResetLayer(GameObject go)
        {
            iTween.Stop(go);
            foreach (Transform t in go.GetComponentsInChildren(typeof(Transform))) { t.gameObject.layer = LayerMask.NameToLayer("Default"); }
        }
    }
}
