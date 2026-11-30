using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Unlimited tyre repair kit: the kit stays in the hand after a repair.
    public static class CheatTyreKitUnlimited
    {
        static bool? tyreKitUnlimited;

        // Replaces kit.Destroy() in RepairKit.TyreRepairKitRot (after the tyre is repaired). With the
        // mod on, the kit goes back into the hand like after the repair animation and input is free.
        public static void TyreKitDone(RepairKit kit)
        {
            if (tyreKitUnlimited == null) { tyreKitUnlimited = Settings.On(ModKeys.TyreKitUnlimited); }
            if (!tyreKitUnlimited.Value || (object)kit == null) { kit.Destroy(); return; }
            Log(Level.Info, "Tyre repair kit unlimited: the kit stays");
            kit.restrictAction = false;
            // RepairKit._camera is private; the player's camera holds the only DragRigidbody.
            DragRigidbody drag = Object.FindObjectOfType(typeof(DragRigidbody)) as DragRigidbody;
            if (drag != null) { drag.inputRestrictDropPress = false; }
            if (kit.position != null && kit.position.Length > 0)
            {
                iTween.MoveTo(kit.gameObject, iTween.Hash("position", kit.position[0], "islocal", true, "time", 0.3f, "easetype", "easeoutquint"));
            }
            if (kit.rotation != null && kit.rotation.Length > 0)
            {
                iTween.RotateTo(kit.gameObject, iTween.Hash("rotation", kit.rotation[0], "islocal", true, "time", 0.3f));
            }
        }
    }
}
