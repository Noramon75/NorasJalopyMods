using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // Prefix of ObjectPickup.BorderRemoveFromInventory, the coroutine starter every search of
    // BorderLogic calls for a good it takes: Hard mode records a stolen item's shop price, and the
    // item is marked as leaving so Fix: Border search checks every slot size does not count it again.
    // The coroutine frees the slot at once and destroys the item two frames later.
    public static class BorderItemRemove
    {
        // Instance ID -> frame of the removal.
        static readonly Dictionary<int, int> leaving = new Dictionary<int, int>();

        // How long an item counts as leaving: longer than the coroutine's two frames.
        const int LeavingFrames = 10;

        public static void Before(ObjectPickup item)
        {
            if (item == null) { return; }
            int now = Time.frameCount;
            if (leaving.Count > 64)
            {
                var old = new List<int>();
                foreach (KeyValuePair<int, int> e in leaving) { if (now - e.Value > LeavingFrames) { old.Add(e.Key); } }
                foreach (int id in old) { leaving.Remove(id); }
            }
            leaving[item.GetInstanceID()] = now;
            BigHardMode.BeforeBorderRemove(item);
        }

        // A search started removing the item in the last few frames.
        internal static bool Leaving(ObjectPickup item)
        {
            int frame;
            return item != null && leaving.TryGetValue(item.GetInstanceID(), out frame) && Time.frameCount - frame <= LeavingFrames;
        }
    }
}
