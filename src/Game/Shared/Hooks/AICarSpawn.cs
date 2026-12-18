using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // The AI cars of a road piece: SpawnContinue.Start calls SpawnAICars (when the RouteGenerator
    // has AI car prefabs); the patch calls Spawn instead. Without Fix: No traffic at density Low and
    // More traffic on the German Autobahn, or where neither changes the count, the game's
    // SpawnAICars runs. Hard mode holds the density at the menu's maximum whatever the save says,
    // so while it is on the count always comes from here. Otherwise the count comes from
    // AICarSpawnRules and Place puts the cars as the game does: a random prefab on a random free traffic node, as the node's child, 2 units up,
    // facing along it. The game uses each node once, so a piece gets at most as many cars as nodes
    // (4 on the Hungarian and Turkish pieces, 8 on the German ones); the Autobahn mod puts further
    // cars on the nodes again, each 30 units further back in the node's lane.
    public static class AICarSpawn
    {
        // Spacing of cars that share a node, along the node's lane (behind the first car).
        const float Spacing = 30f;

        public static void Spawn(SpawnContinue piece)
        {
            int count = -1;
            try { count = Count(piece); }
            catch (Exception e) { Log(Level.Error, "AI traffic: " + e.Message); }
            if (count < 0) { piece.SpawnAICars(); return; }
            Place(piece, count);
        }

        // The mods' count for this piece, or -1 when the game's own count applies.
        static int Count(SpawnContinue piece)
        {
            if (piece.trafficAINodes == null || piece.trafficAINodes.Count == 0) { return -1; }
            RouteGenerator rg = piece.spawnDirector == null ? null : piece.spawnDirector.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
            if (rg == null) { return -1; }
            bool hard = BigHardMode.On && BigHardModeRules.HoldsTraffic(BigHardMode.HardLevel);
            int setting = AICarSpawnRules.Density(ES2.Exists("aiCount") ? ES2.Load<int>("aiCount") : -1, hard);
            if (QolAutobahnTraffic.On && AICarSpawnRules.Germany(rg.routeLevel, rg.drivingTowardsHome))
            {
                int min, max;
                AICarSpawnRules.AutobahnRange(setting, out min, out max);
                int n = UnityEngine.Random.Range(min, max + 1);
                Log(Level.Debug, "More traffic on the German Autobahn: " + n + " cars (density " + setting + ", " + min + "-" + max + ", " + piece.trafficAINodes.Count + " nodes) on " + piece.name);
                return n;
            }
            if (FixLowTraffic.On && setting == 1 && AICarSpawnRules.LowIsEmpty(rg.routeLevel, rg.drivingTowardsHome))
            {
                // The game's Random.Range(0, 1) as meant: none or one.
                int n = UnityEngine.Random.Range(0, 2);
                Log(Level.Debug, "Fix: No traffic at density Low: " + n + " cars on " + piece.name);
                return n;
            }
            if (hard)
            {
                // The game's SpawnAICars reads aiCount itself, so Hard+'s density is rolled here.
                int min, max;
                AICarSpawnRules.GameCount(setting, rg.routeLevel, rg.drivingTowardsHome, out min, out max);
                int n = UnityEngine.Random.Range(min, max + 1);
                Log(Level.Debug, "Hard+ traffic: " + n + " cars (density " + setting + ", " + piece.trafficAINodes.Count + " nodes) on " + piece.name);
                return n;
            }
            return -1;
        }

        static void Place(SpawnContinue piece, int count)
        {
            RouteGenerator rg = piece.spawnDirector.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
            var free = new System.Collections.Generic.List<Transform>(piece.trafficAINodes);
            var used = new System.Collections.Generic.List<Transform>();
            int round = 0;
            for (int i = 0; i < count; i++)
            {
                if (free.Count == 0)
                {
                    // Every node has a car of this round: the next round puts one more behind each.
                    if (used.Count == 0 || !QolAutobahnTraffic.On) { break; }
                    free.AddRange(used);
                    used.Clear();
                    round++;
                }
                int index = UnityEngine.Random.Range(0, free.Count);
                Transform node = free[index];
                free.RemoveAt(index);
                used.Add(node);
                GameObject prefab = rg.aiCarPrefabs[UnityEngine.Random.Range(0, rg.aiCarPrefabs.Length)];
                if (node == null || prefab == null) { continue; }
                var car = UnityEngine.Object.Instantiate(prefab, node.position, Quaternion.identity) as GameObject;
                car.transform.parent = node;
                car.transform.localPosition = new Vector3(0f, car.transform.localPosition.y + 2f, -Spacing * round);
                car.transform.localEulerAngles = Vector3.zero;
            }
            // The game takes the nodes it used out of the piece's list; the others stay.
            piece.trafficAINodes.Clear();
            piece.trafficAINodes.AddRange(free);
        }
    }
}
