using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Tyre repair kit always repairs: also loose tyres, by a third of a new tyre
    // (with the hooks RepairKitSites.TyreLimit and TyreRepaired).
    public static class CheatTyreKitAlwaysRepairs
    {
        static readonly ModSwitch alwaysRepairs = new ModSwitch(ModKeys.TyreKitAlwaysRepairs);

        internal static bool AlwaysRepairs
        {
            get
            {
                return alwaysRepairs.On;
            }
        }

        // ObjectPickup.isInEngine of the tyre in RepairKit.Action: the tyre repair kit works only on
        // mounted tyres (1); with the mod every tyre counts as mounted.
        public static int InEngine(int inEngine)
        {
            if (!AlwaysRepairs || inEngine == 1) { return inEngine; }
            Log(Level.Info, "Tyre repair kit always repairs: works on a loose tyre");
            return 1;
        }

        // Replaces Random.Range(0, 0.5) for tyrePopCondition in EngineComponent.TyreRepairKitActions:
        // a repaired tyre then blows out only when fully worn, like a new one.
        public static float PopCondition(float min, float max)
        {
            if (!AlwaysRepairs) { return Random.Range(min, max); }
            Log(Level.Info, "Tyre repair kit always repairs: no early blow-out for this tyre");
            return 0f;
        }
    }
}
