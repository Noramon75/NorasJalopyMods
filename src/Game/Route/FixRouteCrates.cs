using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Crate pick-up after a route change (key RouteCratesFix). Every item the player throws
    // and every crate the road spawns is entered in RouteGenerator.cratesToBeCleanedUp, and the
    // item remembers its place in ObjectPickup.isInGarbageCollection; picking it up removes that
    // index and renumbers the later ones (UpdateGarbageCollection). RouteGenerator.DeleteRoute,
    // which runs at every night, removes the entries of far items with RemoveAt(k) in a forward
    // loop: it skips the entry behind each removed one and does not renumber, so the items that
    // stay keep indices of the old list. Picking one up then removes another item's entry or, past
    // the end of the shorter list, throws and the pick-up stops (docs/game/route.md). With the fix
    // the list is cleaned and every item gets its current index after DeleteRoute.
    public static class FixRouteCrates
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.RouteCratesFix);

        // Postfix of RouteGenerator.DeleteRoute.
        public static void AfterDelete(RouteGenerator route)
        {
            if (!on.On || route == null || route.cratesToBeCleanedUp == null) { return; }
            List<GameObject> list = route.cratesToBeCleanedUp;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] == null) { list.RemoveAt(i); }
            }
            for (int i = 0; i < list.Count; i++)
            {
                ObjectPickup item = list[i].GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (item != null) { item.isInGarbageCollection = i; }
            }
        }
    }
}
