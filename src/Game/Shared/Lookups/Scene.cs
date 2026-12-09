using UnityEngine;

namespace NorasJalopyMods
{
    // Lookups of the game scene's tagged objects that several mods share: the player's car
    // (tag "CarLogic", the Frame object with CarLogic), the Director object with the
    // RouteGenerator, and the uncle. Nothing is cached here; a mod that keeps a result caches it
    // itself. The parameters are Unity types, so the null checks use Unity's own comparison (a
    // destroyed object counts as null).
    internal static class Scene
    {
        internal static GameObject CarObject()
        {
            return GameObject.FindWithTag("CarLogic");
        }

        internal static CarLogic LogicOf(GameObject car)
        {
            return car == null ? null : car.GetComponent(typeof(CarLogic)) as CarLogic;
        }

        // The first rigidbody from start up the parents, start included. The car's rigidbody sits
        // on FrameHolder, an ancestor of the CarLogic object.
        internal static Rigidbody Body(Transform start)
        {
            for (Transform t = start; t != null; t = t.parent)
            {
                Rigidbody rb = t.GetComponent(typeof(Rigidbody)) as Rigidbody;
                if (rb != null) { return rb; }
            }
            return null;
        }

        // The RouteGenerator on the object tagged "Director".
        internal static RouteGenerator Route()
        {
            GameObject director = GameObject.FindWithTag("Director");
            return director == null ? null : director.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
        }

        // The UncleLogic on the object tagged "Uncle".
        internal static UncleLogic Uncle()
        {
            GameObject uncle = GameObject.FindWithTag("Uncle");
            return uncle == null ? null : uncle.GetComponent(typeof(UncleLogic)) as UncleLogic;
        }

        // The start areas (Berlin's home, roots with HomeLogic): the scene's own, plus the one
        // SpawnContinue spawns when the player drives home. RouteGenerator.startingEnvironment
        // moves to the spawned one only at the next sleep there (BedLogic), so it does not show
        // a home just arrived at.
        internal static HomeLogic[] Homes()
        {
            Object[] found = Object.FindObjectsOfType(typeof(HomeLogic));
            var homes = new HomeLogic[found.Length];
            for (int i = 0; i < found.Length; i++) { homes[i] = found[i] as HomeLogic; }
            return homes;
        }

        // The start area nearest the player (else the car), the one the player is at or drives to
        // on the way home; null without any.
        internal static HomeLogic NearestHome()
        {
            GameObject who = GameObject.FindWithTag("Player") ?? CarObject();
            HomeLogic best = null;
            float bestDistance = float.MaxValue;
            foreach (HomeLogic h in Homes())
            {
                if (h == null) { continue; }
                float d = who == null ? 0f : (h.transform.position - who.transform.position).sqrMagnitude;
                if (best == null || d < bestDistance) { best = h; bestDistance = d; }
            }
            return best;
        }
    }
}
