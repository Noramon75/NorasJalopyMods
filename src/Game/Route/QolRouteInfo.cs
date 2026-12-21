using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Route info: names the route that Route selected automatically chose (QolAutoRoute.ChooseRoute).
    public static class QolRouteInfo
    {
        // Route info: a white text for 6 seconds naming the route that was just
        // chosen. SpawnRouteN has set currentWeatherCondition and currentRoadCondition for it.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void ShowRouteInfo(RouteGenerator generator, MapRelay chosen)
        {
            if (!Settings.On(ModKeys.RouteInfo)) { return; }
            int stopOff = 0;
            switch (chosen.routeNumber)
            {
                case 1: stopOff = generator.route1StopOff; break;
                case 2: stopOff = generator.route2StopOff; break;
                case 3: stopOff = generator.route3StopOff; break;
            }
            MessageOverlay.AddNote(InfoStrings.Route(chosen.routeNumber, chosen.distance, StopOffs.Kind(generator, stopOff), generator.currentWeatherCondition, generator.currentRoadCondition), Time.realtimeSinceStartup);
        }
    }
}
