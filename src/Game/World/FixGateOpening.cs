using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Gate stops opening when hit (key GateOpeningFix). The gates (shop, town, home) carry the
    // script ShopGate, whose OnCollisionEnter calls iTween.Stop on the gate for every hit by anything
    // but the player; the gate then stays where it is, also while it was opening, and blocks the way
    // (docs/game/world.md). With the fix the hit stops only a shop gate that is closing
    // (FixGateOpeningRules.Stops); every gate that is opening runs to its end.
    public static class FixGateOpening
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.GateOpeningFix);

        // Prefix of ShopGate.OnCollisionEnter(Collision): true skips the method.
        public static bool Keep(ShopGate gate, Collision col)
        {
            if (!on.On || gate == null) { return false; }
            bool shopGate = false, closing = false;
            foreach (Object o in Object.FindObjectsOfType(typeof(Store)))
            {
                Store store = (Store)o;
                if (store.gateObj != gate.gameObject) { continue; }
                shopGate = true;
                closing = store.gateClosed;
                break;
            }
            return !FixGateOpeningRules.Stops(shopGate, closing);
        }
    }
}
