using System;
using UnityEngine;

namespace NorasJalopyMods
{
    // Insert the key when getting in (docs/home-and-car.md). Postfix of SeatLogic.Trigger, which
    // the click on the driver's seat ends in. The key moves from its holder under the sun visor
    // into the ignition; the ignition is not turned (user request, 2026-11-28).
    //
    // Only from the sun visor (user, test 12, 2026-11-28: "nur von der Sonnenblende aus"). The
    // first version sent the key the DropOff message, whose 0.2 s iTween failed on every physics
    // step (NullReferenceException in iTween.ApplyMoveToTargets, about 17,500 times), so the key
    // stayed under the visor. Now the end state of ObjectPickup.DropOffSecure is set directly:
    // parent, posAdjust/rotAdjust of the ignition holder, its DropOff message, targetObject.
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

        static void Insert()
        {
            ObjectPickup key = FindKey();
            HoldingLogic ignition = IgnitionHolder();
            if (key == null || ignition == null) { return; }
            Transform parent = key.transform.parent;
            if (parent == ignition.transform || ignition.isOccupied) { return; }
            // The holder under the sun visor: a HoldingLogic in the same car as the ignition.
            HoldingLogic visor = parent == null ? null : parent.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
            if (visor == null || parent.root != ignition.transform.root) { return; }

            visor.isOccupied = false;
            if (visor.targetObject == key.gameObject) { visor.targetObject = null; }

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
