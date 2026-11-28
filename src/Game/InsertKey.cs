using System;
using UnityEngine;

namespace NorasJalopyMods
{
    // Insert the key when getting in (docs/home-and-car.md). Postfix of SeatLogic.Trigger, which
    // the click on the driver's seat ends in. The key the player holds (seated, a held item shows
    // at the top of the view, "under the sun visor") moves into the ignition; the ignition is not
    // turned (user request, 2026-11-28).
    //
    // Test 12 (2026-11-28): sending the key the DropOff message made its 0.2 s iTween fail on every
    // physics step (NullReferenceException in iTween.ApplyMoveToTargets), so it stayed in the
    // hand. The end state of ObjectPickup.DropOffSecure is set directly instead: parent, posAdjust
    // and rotAdjust of the ignition holder, the holder's targetObject and DropOff message.
    // The key comes from the hand or from the sun visor (MirrorLogic's "CarKey Holder").
    public static class InsertKey
    {
        static bool? enabled;

        public static void Seated(SeatLogic seat)
        {
            if (enabled == null) { enabled = Settings.On(ModKeys.InsertKey); }
            if (!enabled.Value) { return; }
            try { Insert(); }
            catch (Exception e) { Settings.Log("insert key: " + e.Message); }
        }

        // The key of the Extra key bindings action InsertKey (user, 2026-11-28) goes the same way.
        public enum Result { Inserted, AlreadyIn, NoKey }

        public static Result Insert()
        {
            ObjectPickup key = FindKey();
            HoldingLogic ignition = IgnitionHolder();
            if (key == null || ignition == null) { return Result.NoKey; }
            if (key.transform.parent == ignition.transform || ignition.isOccupied) { return Result.AlreadyIn; }
            // The key in the hand (DropAllItems, just started by SeatLogic.Trigger, keeps a car key
            // in hand slot 1 and throws everything else out) or under the sun visor.
            var hands = Camera.main == null ? null : Camera.main.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
            if (hands == null) { return Result.NoKey; }
            GameObject held = key.gameObject;
            if (hands.isHolding1 == held) { if (hands.isHolding2 != null) { hands.Holding2ToHands(); } else { hands.isHolding1 = null; } }
            else if (hands.isHolding2 == held) { hands.isHolding2 = null; }
            else if (hands.isHolding3 == held) { hands.isHolding3 = null; }
            else if (FromVisor(key)) { }
            else
            {
                if (Messages.Enabled) { Settings.Log("insert key: the key is not in the hand (under " + (key.transform.parent == null ? "nothing" : key.transform.parent.name) + ")"); }
                return Result.NoKey;
            }

            iTween.Stop(key.gameObject);
            foreach (Transform t in key.GetComponentsInChildren(typeof(Transform))) { t.gameObject.layer = LayerMask.NameToLayer("Default"); }
            key.targetDropOff = ignition.gameObject;
            key.transform.parent = ignition.transform;
            key.transform.localPosition = ignition.posAdjust;
            key.transform.localEulerAngles = ignition.rotAdjust;
            ignition.targetObject = key.gameObject;
            ignition.SendMessage("DropOff", SendMessageOptions.DontRequireReceiver);
            key.SendMessage("AllowFunctionality", SendMessageOptions.DontRequireReceiver);
            Messages.Show(ModKeys.InsertKey, "Inserted the key into the ignition");
            return Result.Inserted;
        }

        // The sun visor (L_Sunguard, MirrorLogic) holds the key in a child "CarKey Holder" and keeps
        // it in MirrorLogic.keyHolder; picking the key up clears that reference (ObjectPickup), which
        // is all the game does to free it (test 14, 2026-11-28: the key hung under the visor).
        static bool FromVisor(ObjectPickup key)
        {
            Transform holder = key.transform.parent;
            if (holder == null || holder.parent == null) { return false; }
            var visor = holder.parent.GetComponent(typeof(MirrorLogic)) as MirrorLogic;
            if (visor == null) { return false; }
            visor.keyHolder = null;
            return true;
        }

        // The car key is the only pick-up named "CarKey" (the check the game's inventory uses).
        static ObjectPickup FindKey()
        {
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ObjectPickup)))
            {
                var pickup = o as ObjectPickup;
                if (pickup != null && pickup.name == "CarKey" && pickup.objectID == 0) { return pickup; }
            }
            return null;
        }

        // The key's place in the ignition: IgnitionLogic tests transform.parent.GetChild(1) for the
        // key (docs/extra-buttons.md), the drop-off point the key is parented to.
        static HoldingLogic IgnitionHolder()
        {
            var ignition = UnityEngine.Object.FindObjectOfType(typeof(IgnitionLogic)) as IgnitionLogic;
            if (ignition == null || ignition.transform.parent == null || ignition.transform.parent.childCount < 2) { return null; }
            return ignition.transform.parent.GetChild(1).GetComponent(typeof(HoldingLogic)) as HoldingLogic;
        }
    }
}
