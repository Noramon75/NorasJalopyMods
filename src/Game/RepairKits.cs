using UnityEngine;

namespace NorasJalopyMods
{
    // Repair kit unlimited, Tyre repair kit unlimited, Tyre repair kit: no early blow-out.
    // RepairKit is one script for the repair kit, the tyre repair kit (isTyreRepairKit), and the
    // garage tool rack. The repair kit has a budget of 3.0 condition units (spannerDamageLvl, up to
    // 1.0 per use); the tyre repair kit is destroyed after one use.
    public static class RepairKits
    {
        static bool? kitUnlimited;
        static bool? tyreKitUnlimited;
        static bool? noBlowOut;

        // Replaces "spannerDamageLvl + used" in RepairKit.SpannerRot: the used budget stays.
        public static float Use(float spent, float used)
        {
            if (kitUnlimited == null) { kitUnlimited = Settings.On(ModKeys.RepairKitUnlimited); }
            if (!kitUnlimited.Value) { return spent + used; }
            Messages.Show(ModKeys.RepairKitUnlimited, "Repair kit unlimited: the kit is not used up");
            return spent;
        }

        // Replaces kit.Destroy() in RepairKit.TyreRepairKitRot (after the tyre is repaired). With the
        // mod on, the kit goes back into the hand like after the repair animation and input is free.
        public static void TyreKitDone(RepairKit kit)
        {
            if (tyreKitUnlimited == null) { tyreKitUnlimited = Settings.On(ModKeys.TyreKitUnlimited); }
            if (!tyreKitUnlimited.Value || (object)kit == null) { kit.Destroy(); return; }
            Messages.Show(ModKeys.TyreKitUnlimited, "Tyre repair kit unlimited: the kit stays");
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

        // Replaces Random.Range(0, 0.5) for tyrePopCondition in EngineComponent.TyreRepairKitActions:
        // a repaired tyre then blows out only when fully worn, like a new one.
        public static float PopCondition(float min, float max)
        {
            if (noBlowOut == null) { noBlowOut = Settings.On(ModKeys.TyreKitNoBlowOut); }
            if (!noBlowOut.Value) { return Random.Range(min, max); }
            Messages.Show(ModKeys.TyreKitNoBlowOut, "Tyre repair kit: no early blow-out for this tyre");
            return 0f;
        }
    }
}
