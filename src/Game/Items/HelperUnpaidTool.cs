using System.Collections;
using UnityEngine;

namespace NorasJalopyMods
{
    // The hook body Unpaid crowbar unusable and Unpaid jack unusable share: the prefix of a
    // parameterless coroutine starter that returns an empty enumerator for an unpaid item.
    internal static class HelperUnpaidTool
    {
        // Null lets the original run; an empty enumerator refuses (the starter returns it instead of
        // the coroutine, so the item changes nothing).
        internal static IEnumerator Refuse(bool on, MonoBehaviour item)
        {
            if (!on || item == null) { return null; }
            var pickup = (ObjectPickup)item.GetComponent(typeof(ObjectPickup));
            if (!HelperUnpaidToolRules.Refuses(on, pickup != null, pickup != null && pickup.isPurchased)) { return null; }
            return new object[0].GetEnumerator();
        }
    }
}
