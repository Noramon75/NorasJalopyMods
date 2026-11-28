using UnityEngine;

namespace NorasJalopyMods
{
    // Insert the key when getting in (docs/home-and-car.md). Postfix of SeatLogic.Trigger, which
    // the click on the driver's seat ends in. The key is put into the ignition's drop-off point
    // the way DragRigidbody.DropOffCheck does it when the player drops the key there, so the game
    // treats it as placed by hand (and saves it so); the ignition is not turned (user request,
    // 2026-11-28).
    public static class InsertKey
    {
        static bool? enabled;

        public static void Seated(SeatLogic seat)
        {
            if (enabled == null) { enabled = Settings.On(ModKeys.InsertKey); }
            if (!enabled.Value) { return; }

            ObjectPickup key = FindKey();
            if (key == null) { return; }
            HoldingLogic slot = FindIgnitionSlot(key);
            if (slot == null || slot.isOccupied || key.transform.parent == slot.transform) { return; }

            // SeatLogic.Trigger has just thrown everything but the car key in slot 1 out of the
            // hands (DropAllItems), so only slot 1 can still hold it; the other slots are cleared
            // for safety. Wherever else it lies (ground, boot, shelf at home) it is taken from
            // there: the pick-up state is a trigger collider without rigidbody (ObjectPickup
            // MoveToSlot1) and DropOff takes it from there.
            var hands = Camera.main.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
            iTween.Stop(key.gameObject);
            if (hands != null)
            {
                if (hands.isHolding3 == key.gameObject) { hands.isHolding3 = null; }
                if (hands.isHolding2 == key.gameObject) { hands.isHolding2 = null; }
                if (hands.isHolding1 == key.gameObject)
                {
                    if (hands.isHolding2 != null) { hands.Holding2ToHands(); } else { hands.isHolding1 = null; }
                }
            }
            if (key.rigidbody != null) { Object.Destroy(key.rigidbody); }
            foreach (Collider c in key.GetComponents<Collider>()) { c.isTrigger = true; c.enabled = false; }

            // Same steps as DropOffCheck: the DropOff message tweens the key to the slot and
            // HoldingLogic.DropOff (called from DropOffSecure) marks the slot occupied.
            key.targetDropOff = slot.gameObject;
            if (hands != null) { hands.droppingOff = true; }
            key.SendMessage("DropOff", SendMessageOptions.DontRequireReceiver);
            slot.targetObject = key.gameObject;
            foreach (Transform t in key.GetComponentsInChildren(typeof(Transform))) { t.gameObject.layer = LayerMask.NameToLayer("Default"); }
            Messages.Show(ModKeys.InsertKey, "Inserted the key into the ignition");
        }

        // The car key is the only pick-up named "CarKey" (the check the game's inventory uses);
        // door keys lose their ObjectPickup when used.
        static ObjectPickup FindKey()
        {
            foreach (Object o in Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                var pickup = o as ObjectPickup;
                if (pickup != null && pickup.name == "CarKey" && pickup.objectID == 0) { return pickup; }
            }
            return null;
        }

        static HoldingLogic FindIgnitionSlot(ObjectPickup key)
        {
            if (key.dropOffPoints == null) { return null; }
            foreach (GameObject point in key.dropOffPoints)
            {
                var slot = point == null ? null : point.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
                if (slot != null && slot.isCarKey) { return slot; }
            }
            return null;
        }
    }
}
