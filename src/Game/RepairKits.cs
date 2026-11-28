using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Repair kit unlimited, Super repair kit, Tyre repair kit unlimited, Tyre repair kit always repairs.
    // RepairKit is one script for the repair kit, the tyre repair kit (isTyreRepairKit), and the
    // garage tool rack. The repair kit has a budget of 3.0 condition units (spannerDamageLvl, up to
    // 1.0 per use); the tyre repair kit is destroyed after one use.
    public static class RepairKits
    {
        static bool? kitUnlimited;
        static bool? tyreKitUnlimited;
        static bool? alwaysRepairs;
        static bool? super;

        static bool Super
        {
            get
            {
                if (super == null) { super = Settings.On(ModKeys.SuperRepairKit); }
                return super.Value;
            }
        }

        // Replaces "spannerDamageLvl + used" in RepairKit.SpannerRot: the used budget stays. With
        // Super repair kit a full repair costs the budget of a normal use (at most 1.0), so the kit
        // still lasts three repairs.
        public static float Use(float spent, float used)
        {
            if (kitUnlimited == null) { kitUnlimited = Settings.On(ModKeys.RepairKitUnlimited); }
            if (!kitUnlimited.Value) { return spent + (Super ? Mathf.Min(used, 1f) : used); }
            Messages.Show(ModKeys.RepairKitUnlimited, "Repair kit unlimited: the kit is not used up");
            return spent;
        }

        // The per-use cap 1.0 in RepairKit.SpannerRot ("if (missing > 1) missing = 1"): with Super
        // repair kit there is no cap, so the part is repaired up to its durability.
        public static float RepairCap(float cap)
        {
            if (!Super) { return cap; }
            Messages.Show(ModKeys.SuperRepairKit, "Super repair kit: full repair");
            return float.PositiveInfinity;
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

        // Start of RepairKit.Action(target), diagnostics only (mod messages on): what the kit was
        // used on and the values the game checks there. DragRigidbody calls Action only for a
        // "Pickup" with an EngineComponent whose condition is below its durability.
        public static void Inspect(RepairKit kit, GameObject target)
        {
            if (!Messages.Enabled) { return; }
            Describe(kit, target);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Describe(RepairKit kit, GameObject target)
        {
            if (kit == null || target == null) { return; }
            EngineComponent part = target.GetComponent(typeof(EngineComponent)) as EngineComponent;
            ObjectPickup pickup = target.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            string text = (kit.isTyreRepairKit ? "Tyre repair kit" : "Repair kit") + " on " + target.name;
            if (part != null) { text += ": condition " + part.condition + " of " + part.durability + (part.roadGrip > 0f || part.wetGrip > 0f || part.offRoadGrip > 0f ? ", tyre" : ""); }
            if (pickup != null) { text += pickup.isInEngine ? ", mounted" : ", loose"; }
            ObjectPickup own = kit.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (own != null && !own.isPurchased) { text += ", kit not paid"; }
            if (kit.restrictAction) { text += ", kit busy"; }
            Messages.Show("RepairKits.Inspect", text);
        }

        static bool AlwaysRepairs
        {
            get
            {
                if (alwaysRepairs == null) { alwaysRepairs = Settings.On(ModKeys.TyreKitAlwaysRepairs); }
                return alwaysRepairs.Value;
            }
        }

        // The tool rack's spanner (RepairKit.ToolRackSpannerRot) repairs +1 per use up to
        // durability * spannerDamageLvl (0.33 in the scene, a third). With Super repair kit the
        // limit is the durability and one use repairs fully (the step goes through RepairCap).
        public static float RackLevel(float level)
        {
            if (!Super) { return level; }
            Messages.Show(ModKeys.SuperRepairKit + ".Rack", "Super repair kit: the tool rack repairs fully");
            return 1f;
        }

        // RepairKit.Action refuses a tyre whose condition is 1.0 or more ("condition >= 1.0"); with
        // Tyre repair kit always repairs or Super repair kit every tyre below its durability
        // qualifies (DragRigidbody checks that before).
        public static float TyreLimit(float limit)
        {
            return AlwaysRepairs || Super ? float.PositiveInfinity : limit;
        }

        // EngineComponent.TyreRepairKitActions sets "condition = 1.0". With Super repair kit the tyre
        // is repaired fully (user, 2026-11-28); with Tyre repair kit always repairs it gains 1.0
        // (a third of a new tyre), up to its durability.
        public static float TyreRepaired(float repaired, EngineComponent tyre)
        {
            if (tyre == null || (!AlwaysRepairs && !Super)) { return repaired; }
            float condition = Super ? tyre.durability : Mathf.Min(tyre.condition + 1f, tyre.durability);
            string mod = Super ? "Super repair kit" : "Tyre repair kit always repairs";
            Messages.Show(ModKeys.TyreKitAlwaysRepairs + ".Repaired", mod + ": tyre condition " + tyre.condition.ToString("0.00") + " -> " + condition.ToString("0.00") + " of " + tyre.durability);
            return condition;
        }

        // ObjectPickup.isInEngine of the tyre in RepairKit.Action: the tyre repair kit works only on
        // mounted tyres (1); with the mod every tyre counts as mounted.
        public static int InEngine(int inEngine)
        {
            if (!AlwaysRepairs || inEngine == 1) { return inEngine; }
            Messages.Show(ModKeys.TyreKitAlwaysRepairs + ".Loose", "Tyre repair kit always repairs: works on a loose tyre");
            return 1;
        }

        // Replaces Random.Range(0, 0.5) for tyrePopCondition in EngineComponent.TyreRepairKitActions:
        // a repaired tyre then blows out only when fully worn, like a new one.
        public static float PopCondition(float min, float max)
        {
            if (!AlwaysRepairs) { return Random.Range(min, max); }
            Messages.Show(ModKeys.TyreKitAlwaysRepairs, "Tyre repair kit always repairs: no early blow-out for this tyre");
            return 0f;
        }
    }
}
