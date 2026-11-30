using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // What the stop-off of a route is, for World info and Route info. SpawnContinue.SpawnStopOff
    // spawns stopOffObjectsK[routeNStopOff], with the array by route level and direction: on the
    // way out level 0..5 uses arrays 1..6 (stopOffObjects, stopOffObjects2, ...), on the way home
    // level 1..6 uses arrays 1..6, any other level the first. The index alone does not tell the
    // kind (the arrays are not all in the same order), so the prefab is identified by its scripts:
    // ScrapYard for the scrapyard, RefuelLogic, PetrolStationDistanceCheck, or Store for a petrol
    // station (the scrapyard is checked first).
    internal static class StopOffs
    {
        static readonly Dictionary<int, int> kinds = new Dictionary<int, int>();

        // InfoStrings.PetrolStation, InfoStrings.Scrapyard, or InfoStrings.UnknownStop.
        internal static int Kind(RouteGenerator g, int stopOff)
        {
            GameObject[] objects = Objects(g);
            if (objects == null || stopOff < 0 || stopOff >= objects.Length || objects[stopOff] == null) { return InfoStrings.UnknownStop; }
            GameObject prefab = objects[stopOff];
            int kind;
            if (kinds.TryGetValue(prefab.GetInstanceID(), out kind)) { return kind; }
            kind = Has(prefab, typeof(ScrapYard)) ? InfoStrings.Scrapyard
                : Has(prefab, typeof(RefuelLogic)) || Has(prefab, typeof(PetrolStationDistanceCheck)) || Has(prefab, typeof(Store)) ? InfoStrings.PetrolStation
                : InfoStrings.UnknownStop;
            kinds[prefab.GetInstanceID()] = kind;
            Log(Level.Info, "stop-off " + prefab.name + " (index " + stopOff + "): " + InfoStrings.StopOff(4, kind));
            return kind;
        }

        static GameObject[] Objects(RouteGenerator g)
        {
            int k = g.drivingTowardsHome ? g.routeLevel : g.routeLevel + 1;
            switch (k)
            {
                case 2: return g.stopOffObjects2;
                case 3: return g.stopOffObjects3;
                case 4: return g.stopOffObjects4;
                case 5: return g.stopOffObjects5;
                case 6: return g.stopOffObjects6;
                default: return g.stopOffObjects;
            }
        }

        static bool Has(GameObject go, System.Type type)
        {
            return go.GetComponentsInChildren(type, true).Length > 0;
        }
    }
}
