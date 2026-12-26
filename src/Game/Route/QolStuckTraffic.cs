using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // AI cars removed when stuck (key StuckTraffic), docs/game/route.md#ai-cars-removed-when-stuck. The game
    // removes an AI car only when SmartAICar.Speed is exactly 0 for over 10 s (SmartAICar.Engine,
    // removalTimer); a car that keeps pushing against a wall or rocks in a jam stays for good.
    // A component on the RouteGenerator checks the route's AI cars (RouteGenerator.aiDrivers, the
    // objects tagged "AICar" the route generation collects) once a second and destroys a car that
    // has been below QolStuckTrafficRules.StuckSpeed for QolStuckTrafficRules.RemoveAfter seconds,
    // as the game's own removal destroys it, and takes it out of aiDrivers: WindowLogic.WindowClosed
    // calls every entry without a null check. No patch site of its own: it starts with the scene.
    public static class QolStuckTraffic
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.StuckTraffic);

        internal static bool On { get { return on.On; } }

        internal static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.GetComponent(typeof(StuckTrafficWatch)) != null) { return; }
            var watch = (StuckTrafficWatch)rg.gameObject.AddComponent(typeof(StuckTrafficWatch));
            watch.route = rg;
        }
    }

    public class StuckTrafficWatch : MonoBehaviour
    {
        const float Step = 1f;

        internal RouteGenerator route;
        readonly Dictionary<int, float> stuck = new Dictionary<int, float>();
        readonly List<int> seen = new List<int>();
        readonly List<int> gone = new List<int>();
        readonly List<GameObject> removed = new List<GameObject>();
        float next;

        void Update()
        {
            if (Time.time < next) { return; }
            next = Time.time + Step;
            if (!QolStuckTraffic.On || route == null || route.aiDrivers == null) { stuck.Clear(); return; }
            seen.Clear();
            removed.Clear();
            foreach (GameObject driver in route.aiDrivers)
            {
                if (driver == null) { continue; }
                SmartAICar car = Car(driver);
                if (car == null) { continue; }
                int id = car.GetInstanceID();
                seen.Add(id);
                float time;
                stuck.TryGetValue(id, out time);
                time = QolStuckTrafficRules.Next(time, car.Speed, Step);
                if (!QolStuckTrafficRules.Removes(time)) { stuck[id] = time; continue; }
                Log(Level.Debug, "AI cars removed when stuck: " + car.name + " at " + Position(car.transform.position) + " (below " + QolStuckTrafficRules.StuckSpeed.ToString("0") + " km/h for " + time.ToString("0") + " s)");
                stuck.Remove(id);
                seen.Remove(id);
                removed.Add(driver);
                Object.Destroy(car.gameObject);
            }
            if (removed.Count > 0) { route.aiDrivers = System.Array.FindAll(route.aiDrivers, driver => !removed.Contains(driver)); }
            // Cars removed meanwhile (by the game, with their piece) are forgotten.
            gone.Clear();
            foreach (int id in stuck.Keys) { if (!seen.Contains(id)) { gone.Add(id); } }
            foreach (int id in gone) { stuck.Remove(id); }
        }

        // The driver script on the tagged object, or on one of its parents.
        static SmartAICar Car(GameObject driver)
        {
            var car = driver.GetComponent(typeof(SmartAICar)) as SmartAICar;
            if (car != null) { return car; }
            Transform t = driver.transform.parent;
            while (t != null && car == null) { car = t.GetComponent(typeof(SmartAICar)) as SmartAICar; t = t.parent; }
            return car;
        }

        static string Position(Vector3 p)
        {
            return p.x.ToString("0") + " " + p.y.ToString("0") + " " + p.z.ToString("0");
        }
    }
}
