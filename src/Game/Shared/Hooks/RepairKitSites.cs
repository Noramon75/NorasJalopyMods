using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Hooks in RepairKit and EngineComponent that serve several repair mods (Unlimited repair kit,
    // Super repair kit, Tyre repair kit always repairs) or none (Inspect, diagnostics). RepairKit is
    // one script for the repair kit, the tyre repair kit (isTyreRepairKit), and the garage tool
    // rack (Items/CheatSuperRepairKit).
    public static class RepairKitSites
    {
        // Replaces "spannerDamageLvl + used" in RepairKit.SpannerRot: the used budget stays. With
        // Super repair kit a full repair costs the budget of a normal use (at most 1.0), so the kit
        // still lasts three repairs.
        public static float Use(float spent, float used)
        {
            if (CheatRepairKitUnlimited.kitUnlimited == null) { CheatRepairKitUnlimited.kitUnlimited = Settings.On(ModKeys.RepairKitUnlimited); }
            if (!CheatRepairKitUnlimited.kitUnlimited.Value) { return spent + (CheatSuperRepairKit.Super ? Mathf.Min(used, 1f) : used); }
            Log(Level.Info, "Repair kit unlimited: the kit is not used up");
            return spent;
        }

        // Start of RepairKit.Action(target), diagnostics only (mod messages on): what the kit was
        // used on and the values the game checks there. DragRigidbody calls Action only for a
        // "Pickup" with an EngineComponent whose condition is below its durability.
        public static void Inspect(RepairKit kit, GameObject target)
        {
            if (!ModLog.On(Level.Debug)) { return; }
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
            Log(Level.Debug, text);
        }

        // RepairKit.Action refuses a tyre whose condition is 1.0 or more ("condition >= 1.0"); with
        // Tyre repair kit always repairs or Super repair kit every tyre below its durability
        // qualifies (DragRigidbody checks that before).
        public static float TyreLimit(float limit)
        {
            return CheatTyreKitAlwaysRepairs.AlwaysRepairs || CheatSuperRepairKit.Super ? float.PositiveInfinity : limit;
        }

        // EngineComponent.TyreRepairKitActions sets "condition = 1.0". With Super repair kit the tyre
        // is repaired fully; with Tyre repair kit always repairs it gains 1.0
        // (a third of a new tyre), up to its durability.
        public static float TyreRepaired(float repaired, EngineComponent tyre)
        {
            if (tyre == null || (!CheatTyreKitAlwaysRepairs.AlwaysRepairs && !CheatSuperRepairKit.Super)) { return repaired; }
            float condition = CheatSuperRepairKit.Super ? tyre.durability : Mathf.Min(tyre.condition + 1f, tyre.durability);
            string mod = CheatSuperRepairKit.Super ? "Super repair kit" : "Tyre repair kit always repairs";
            Log(Level.Info, mod + ": tyre condition " + tyre.condition.ToString("0.00") + " -> " + condition.ToString("0.00") + " of " + tyre.durability);
            return condition;
        }
    }
}
