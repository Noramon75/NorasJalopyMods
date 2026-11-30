using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Close map after route selection (Quality of Life > Car): after the player chooses a route in
    // the open travel book, the book closes as with the close key (HelperPickUpKeys.CloseMap, the body of
    // MapLogic.Update's closing branch). It never opens the book.
    //
    // A click on a route runs MapRelay.LockMap (routeGenerated, mapIsLocked, selectedRoute on the
    // clicked relay); MapRelay.Update then draws the red circle and, once it is complete, sets
    // loadRouteGo and starts the SpawnRoute coroutine, which spawns the route 0.1 s later. Both run
    // only while the relay object (a route text of the open page) is active, and the closing
    // branch switches the route texts off, so the book closes only a moment after loadRouteGo.
    // A route chosen automatically (Automatic route selection) sets loadRouteGo itself and spawns
    // at once; the gate choice closes an open book on its own, and a route seen with the book
    // closed is never acted on, so reopening the book later leaves it open.
    public class QolCloseMapAfterRoute : MonoBehaviour
    {
        // After loadRouteGo: the spawn's 0.1 s wait plus time to see the choice.
        const float Delay = 1f;

        RouteGenerator generator;
        MapLogic map;
        bool handled;
        float closeAt = -1f;

        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || !Settings.On(ModKeys.CloseMapAfterRoute) || rg.GetComponent(typeof(QolCloseMapAfterRoute)) != null) { return; }
            QolCloseMapAfterRoute c = rg.gameObject.AddComponent(typeof(QolCloseMapAfterRoute)) as QolCloseMapAfterRoute;
            c.generator = rg;
        }

        void Update()
        {
            try { Tick(); }
            catch (System.Exception e) { Log(Level.Error, "close map: " + e.Message); enabled = false; }
        }

        void Tick()
        {
            if (generator == null) { return; }
            // A new day (BedLogic.DeleteRoute) or a load clears the choice.
            if (!generator.routeGenerated) { handled = false; closeAt = -1f; return; }
            if (handled) { return; }
            if (map == null) { map = generator.mapObject == null ? null : generator.mapObject.GetComponent(typeof(MapLogic)) as MapLogic; }
            if (map == null) { return; }
            if (closeAt < 0f)
            {
                if (!Spawning()) { return; }
                // Chosen with the book closed (automatically): nothing to close, now or later.
                if (!map.isBookOpen) { handled = true; return; }
                closeAt = Time.time + Delay;
                return;
            }
            if (Time.time < closeAt) { return; }
            handled = true;
            if (!map.isBookOpen) { return; }
            mainMenu menu = FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (menu == null) { return; }
            HelperPickUpKeys.CloseMap(map, menu);
            Log(Level.Info, "Close map after route selection: travel book closed");
        }

        // The chosen relay has started its route (or an automatic choice has set the flag).
        bool Spawning()
        {
            if (map.routeText1 == null) { return false; }
            foreach (GameObject text in map.routeText1)
            {
                MapRelay relay = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                if (relay != null && relay.loadRouteGo) { return true; }
            }
            return false;
        }
    }
}
