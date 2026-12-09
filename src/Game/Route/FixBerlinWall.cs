using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Invisible wall before Berlin (key BerlinWallFix). On the leg from Dresden home
    // SpawnContinue spawns one of two roundabouts (RouteGenerator.roundaboutGer2_2 and
    // roundaboutGer2_3, prefabs Road_Hills_Roundabout_2-2 / 2-3). In both the box collider of the
    // median on the road toward Berlin starts at the roundabout's exit (prefab z -198.3 / -200.2),
    // while the rail drawn on it (Cube_727 / Cube_1171) starts at z -177.4: about 20 units of the
    // median stand there invisible, right where the exit's lanes meet, and a car leaving the
    // roundabout in the road's middle runs into them; one that passes them on the left stays on
    // the oncoming side through the tunnels (docs/game/route.md). The roundabout the scene holds
    // for the way out of Berlin is a different object.
    // The fix moves the near end of every such median box (solid, thin, running along the road
    // and reaching closer to the exit than Start) to Start, 3 units before the drawn rail, where
    // the game's own second median box in 2-2 starts. Nothing else of the roundabout changes.
    // The figures above are in the prefab's space; the fix works in the roundabout root's own
    // space, which the prefab scales by 2 and shifts by about 2.8 along z (root z 2.76 in 2-2,
    // 2.78 in 2-3), so there the median starts at -100.5 / -101.5 and the rail at -90.1.
    public static class FixBerlinWall
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BerlinWallFix);
        internal static readonly string[] Prefabs = { "Road_Hills_Roundabout_2-2", "Road_Hills_Roundabout_2-3" };
        // In the roundabout root's own space (half the prefab's units, see above): the near end
        // of the median after the fix (prefab z -180.5), and the box shapes that count as the
        // median (at most 2 wide, at least 75 long, starting on the road toward Berlin between
        // prefab z -230 and the new near end). Slack keeps a box that already starts there, such
        // as 2-2's second median box (-91.7), as it is.
        const float Start = -91.6f, MaxWidth = 2f, MinLength = 75f, RoadFrom = -116.4f, Slack = 0.5f;

        internal static bool On { get { return on.On; } }

        // Called from SceneStart.Attach (start of RouteGenerator.Start), so no patch site of its own.
        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.gameObject.GetComponent(typeof(BerlinWallWatcher)) != null) { return; }
            BerlinWallWatcher watcher = rg.gameObject.AddComponent(typeof(BerlinWallWatcher)) as BerlinWallWatcher;
            watcher.Generator = rg;
        }

        // Shortens the median boxes of one roundabout; returns how many were changed.
        internal static int Apply(Transform roundabout)
        {
            int changed = 0;
            foreach (BoxCollider box in roundabout.GetComponentsInChildren(typeof(BoxCollider), true))
            {
                if (box.isTrigger || box.GetComponent(typeof(Renderer)) != null) { continue; }
                if (Shorten(roundabout, box)) { changed++; }
            }
            return changed;
        }

        static bool Shorten(Transform root, BoxCollider box)
        {
            // The box's local axes in the roundabout's space; the one most along z is its length.
            int along = -1;
            float best = 0f;
            Vector3[] axes = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                Vector3 unit = Vector3.zero;
                unit[i] = 1f;
                // Unity 4.5 has no TransformVector: the difference of two transformed points.
                axes[i] = root.InverseTransformPoint(box.transform.TransformPoint(unit)) - root.InverseTransformPoint(box.transform.TransformPoint(Vector3.zero));
                if (Mathf.Abs(axes[i].z) > best) { best = Mathf.Abs(axes[i].z); along = i; }
            }
            if (along < 0 || best < 0.001f) { return false; }
            Vector3 centre = root.InverseTransformPoint(box.transform.TransformPoint(box.center));
            float length = box.size[along] * best;
            float width = 0f;
            for (int i = 0; i < 3; i++)
            {
                if (i != along) { width = Mathf.Max(width, Mathf.Abs(box.size[i] * axes[i].x)); }
            }
            float near = centre.z - length / 2f, far = centre.z + length / 2f;
            if (width > MaxWidth || length < MinLength || near >= Start - Slack || near < RoadFrom || far <= Start) { return false; }
            float cut = (Start - near) / best;
            Vector3 size = box.size, middle = box.center;
            size[along] -= cut;
            // The near end lies at the negative end of the axis when it points along +z.
            middle[along] += axes[along].z > 0f ? cut / 2f : -cut / 2f;
            box.size = size;
            box.center = middle;
            return true;
        }
    }

    // On the RouteGenerator object. Twice a second at route level 0 or 1 it looks for the spawned
    // roundabouts before Berlin and fixes each once.
    public class BerlinWallWatcher : MonoBehaviour
    {
        public RouteGenerator Generator;
        float next;
        int doneFor22, doneFor23;

        void Update()
        {
            if (Time.time < next) { return; }
            next = Time.time + 0.5f;
            if (!FixBerlinWall.On || Generator == null || Generator.routeLevel > 1) { return; }
            Check(FixBerlinWall.Prefabs[0], ref doneFor22);
            Check(FixBerlinWall.Prefabs[1], ref doneFor23);
        }

        static void Check(string prefab, ref int done)
        {
            GameObject clone = GameObject.Find(prefab + "(Clone)");
            if (clone == null || clone.GetInstanceID() == done) { return; }
            done = clone.GetInstanceID();
            int n;
            try { n = FixBerlinWall.Apply(clone.transform); }
            catch (Exception e) { Log(Level.Error, "Invisible wall before Berlin: " + e.Message); return; }
            Log(Level.Info, "Invisible wall before Berlin: " + clone.name + ", " + n + " median box(es) now start at the drawn rail");
        }
    }
}
