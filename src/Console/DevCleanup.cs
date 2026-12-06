namespace NorasJalopyMods
{
    // The console command "route cleanup": the items the route generator cleans up when the route is
    // deleted, as pick-up sees them (docs/dev-console.md).
    internal static class DevCleanup
    {
        internal static string Run()
        {
            RouteGenerator route = UnityEngine.Object.FindObjectOfType(typeof(RouteGenerator)) as RouteGenerator;
            if (route == null || route.cratesToBeCleanedUp == null) { return "no route generator"; }
            int n = route.cratesToBeCleanedUp.Count;
            var names = new string[n];
            var kept = new int[n];
            for (int i = 0; i < n; i++)
            {
                UnityEngine.GameObject entry = route.cratesToBeCleanedUp[i];
                ObjectPickup item = entry == null ? null : entry.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                names[i] = entry == null ? "destroyed" : entry.name;
                kept[i] = item == null ? DevCleanupRules.NoItem : item.isInGarbageCollection;
            }
            return DevCleanupRules.Describe(names, kept);
        }
    }
}
