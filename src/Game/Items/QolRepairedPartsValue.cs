using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Repaired parts gain value.
    public static class QolRepairedPartsValue
    {
        static bool? partValue;

        // Replaces part.ReEnableFunctionality() after a repair with the repair kit or the tool rack.
        // The game sets the sell value from the condition (ObjectPickup.SetPriceTag) but not after
        // these repairs, so a repaired part kept its old value.
        public static void Repaired(EngineComponent part)
        {
            part.ReEnableFunctionality();
            if (partValue == null) { partValue = Settings.On(ModKeys.RepairedPartsValue); }
            if (!partValue.Value) { return; }
            ObjectPickup pickup = part.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (pickup == null) { return; }
            pickup.SetPriceTag();
            Log(Level.Info, "Repaired parts gain value: new sell value " + pickup.sellValue);
        }
    }
}
