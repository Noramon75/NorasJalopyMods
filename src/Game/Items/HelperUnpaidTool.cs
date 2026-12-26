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
            Note();
            return new object[0].GetEnumerator();
        }

        static float lastNote = -1f;

        // Shows "Pay for it first." on screen, at most once in HelperUnpaidToolRules.NoteGap
        // seconds.
        internal static void Note()
        {
            float now = Time.realtimeSinceStartup;
            if (!HelperUnpaidToolRules.ShowsNote(now, lastNote)) { return; }
            lastNote = now;
            MessageOverlay.AddNote(HelperUnpaidToolRules.Note, now);
        }
    }
}
