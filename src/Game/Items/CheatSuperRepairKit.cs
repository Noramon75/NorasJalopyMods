using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Repair kit restores fully. RepairKit is one script for the repair kit, the tyre repair kit
    // (isTyreRepairKit), and the garage tool rack. The repair kit has a budget of 3.0 condition units (spannerDamageLvl, up to
    // 1.0 per use); the tyre repair kit is destroyed after one use.
    public static class CheatSuperRepairKit
    {
        static readonly ModSwitch super = new ModSwitch(ModKeys.SuperRepairKit);

        internal static bool Super
        {
            get
            {
                return super.On;
            }
        }

        // The per-use cap 1.0 in RepairKit.SpannerRot ("if (missing > 1) missing = 1"): with
        // Repair kit restores fully there is no cap, so the part is repaired up to its durability.
        public static float RepairCap(float cap)
        {
            if (!Super) { return cap; }
            Log(Level.Info, "Repair kit restores fully: full repair");
            return float.PositiveInfinity;
        }

        // The tool rack's spanner (RepairKit.ToolRackSpannerRot) repairs +1 per use up to
        // durability * spannerDamageLvl (0.33 in the scene, a third). With Repair kit restores fully the
        // limit is the durability and one use repairs fully (the step goes through RepairCap).
        public static float RackLevel(float level)
        {
            if (!Super) { return level; }
            Log(Level.Info, "Repair kit restores fully: the tool rack repairs fully");
            return 1f;
        }
    }
}
