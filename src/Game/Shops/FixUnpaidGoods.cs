using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Shop gate after paying or returning goods (key UnpaidGoodsFix). A shop (Store) lists the
    // goods a customer has taken from the shelves and not paid for in unPaidCatalogue and keeps its
    // gate shut while any of them is unpaid (Store.GateCheck). When one is put on the counter to be
    // paid (Shop.Trigger, Shop.BulkTransaction) or returned to its shelf (ObjectPickup.ReturnToShelf)
    // the game removes the list's first entry, not that good: with two goods taken, paying or
    // returning the second one drops the first from the list instead. The list then keeps the
    // second good, paid or back on its shelf, and no longer the first one the player still carries
    // (docs/game/shops.md); the gate opens for goods not paid for, or stays shut. With the fix the
    // entry of that good is removed.
    public static class FixUnpaidGoods
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UnpaidGoodsFix);

        // Replaces the call List<GameObject>.RemoveAt(0) on unPaidCatalogue: the list, the index
        // the game passes (0), and the good (a GameObject at the counter, the ObjectPickup itself
        // when it returns to its shelf).
        public static void Remove(List<GameObject> list, int index, Object good)
        {
            if (!on.On || good == null)
            {
                list.RemoveAt(index);
                return;
            }
            GameObject target = good as GameObject;
            if (target == null && good is Component) { target = ((Component)good).gameObject; }
            int at = list.IndexOf(target);
            if (at >= 0) { list.RemoveAt(at); }
        }
    }
}
