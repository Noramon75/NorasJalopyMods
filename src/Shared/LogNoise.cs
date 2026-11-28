namespace NorasJalopyMods
{
    // Lines the game logs over and over that carry no information, left out of the mods' log files
    // (docs/architecture.md). The uncle's path search (A* Pathfinding, AIFollow) repeats about twice
    // a second and fails wherever there is no navigation mesh, which is everywhere on the road:
    // about 3,500 warnings in 30 minutes (user, 2026-11-28). Unity's output_log.txt keeps them.
    // The handler passes the bare message; the log type ("Error: ") is added only when writing.
    // Engine-free so the app-side tests can check it.
    internal static class LogNoise
    {
        static readonly string[] Prefixes =
        {
            "Couldn't find a close node to the start point",
            "Couldn't find a close node to the end point",
            "Couldn't find close nodes to the start point or the end point",
            // A mesh of the game that is not readable for collisions; repeats while driving
            // (user, test 9, 2026-11-28: hide it too).
            "CollisionMeshData couldn't be created because the mesh has been marked as non-accessible",
        };

        public static bool IsNoise(string message)
        {
            if (message == null) { return false; }
            foreach (string p in Prefixes)
            {
                if (message.StartsWith(p, System.StringComparison.Ordinal)) { return true; }
            }
            return false;
        }
    }
}
