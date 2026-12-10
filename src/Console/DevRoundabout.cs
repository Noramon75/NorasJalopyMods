using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: "world roundabout 2-2|2-3" builds the roundabout the game spawns on the way
    // home before Berlin (RouteGenerator.roundaboutGer2_2 / roundaboutGer2_3, chosen by SpawnContinue
    // at route level 1 homebound) high above the world's origin, paints its invisible solid box
    // colliders (ColliderPaint) and puts the car on the ring before the exit toward Berlin, facing
    // the exit, as near the road's middle as the median's boxes allow, so their head can be driven
    // into.
    // "world roundabout remove" takes it away again. The prefab's own scripts run as in the game
    // (Roundabout only toggles two AI trigger boxes every 5 s).
    //
    // Prefab space (game 1.0): the ring's centre at z -297, the exit toward Berlin at z -197 with
    // the road on toward +z, the road surface at y 4.8 (2-2) and 0.1 (2-3), the road's middle at
    // x 1.3 (2-2) and 8.3 (2-3).
    internal static class DevRoundabout
    {
        // High above the origin like the test track (DevTrack, y 600), clear of it.
        static readonly Vector3 Origin = new Vector3(0f, 900f, 0f);
        const float StartZ = -240f;

        static GameObject root;
        static Vector3 startLocal;

        internal static string Run(string[] a)
        {
            if (a.Length != 2) { return DevHelp.Usage("world roundabout"); }
            string which = a[1].ToLowerInvariant();
            if (which == "remove")
            {
                if (root == null) { return "no test roundabout"; }
                Remove();
                return "test roundabout removed";
            }
            RouteGenerator rg = Scene.Route();
            if (rg == null) { return "no RouteGenerator"; }
            GameObject prefab;
            float surface, middle;
            if (which == "2-2" || which == "2") { prefab = rg.roundaboutGer2_2; surface = 4.8f; middle = 1.3f; }
            else if (which == "2-3" || which == "3") { prefab = rg.roundaboutGer2_3; surface = 0.1f; middle = 8.3f; }
            else { return DevHelp.Usage("world roundabout"); }
            if (prefab == null) { return "the RouteGenerator has no roundabout " + which; }
            Remove();
            // A scene root named as the game's clone, so car near lists it as on the road.
            root = UnityEngine.Object.Instantiate(prefab, Origin, Quaternion.identity) as GameObject;
            // With Fix: Invisible wall before Berlin on, its change comes first, so the paint shows
            // the median as the fix leaves it (its watcher would otherwise change it half a second later).
            int fixedBoxes = FixBerlinWall.On ? FixBerlinWall.Apply(root.transform) : -1;
            int painted = ColliderPaint.Paint(root.transform, null, 0f);
            float x = ClearX(middle, surface);
            startLocal = new Vector3(x, surface + 1.5f, StartZ);
            string car = DevCommands.Run("tp car roundabout");
            RigidbodyController player = null;
            Player.Controller(ref player);
            string who = player != null && (player.driving || Player.IsSat(player.seatObj)) ? "player in the car" : DevCommands.Run("tp player roundabout");
            return "test roundabout " + prefab.name + " at " + Origin.ToString("F0") + ", " + painted + " invisible solid box collider(s) painted red, " + (fixedBoxes < 0 ? "Fix: Invisible wall before Berlin off" : "Fix: Invisible wall before Berlin shortened " + fixedBoxes + " median box(es)") + "; the car on the ring "
                + Num(-197f - StartZ) + " units before the exit toward Berlin, " + (x == middle ? "in the road's middle" : "beside the median's boxes") + " (x " + Num(x) + ", road middle " + Num(middle) + "), facing the exit\n" + car + "\n" + who;
        }

        // The start's x nearest the road's middle where the car's footprint (with room around it)
        // touches none of the roundabout's invisible solid boxes: a car put inside or against the
        // median's box is thrown out by the physics, often onto its roof. Steps of 0.25 in root
        // space (scale 2) up to 6 to either side; the middle when no spot is clear.
        static float ClearX(float middle, float surface)
        {
            var boxes = new List<Bounds>();
            foreach (Component c in root.GetComponentsInChildren(typeof(BoxCollider)))
            {
                BoxCollider b = (BoxCollider)c;
                if (b.isTrigger || !b.enabled) { continue; }
                Vector3 size = b.bounds.size;
                if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) > 500f) { continue; }
                boxes.Add(b.bounds);
            }
            for (int step = 0; step <= 24; step++)
            {
                for (int side = 1; side >= -1; side -= 2)
                {
                    if (step == 0 && side < 0) { continue; }
                    float x = middle + side * step * 0.25f;
                    // The root is not rotated: the car's footprint in world space with a metre or
                    // more of room on every side, 6 wide and 10 long, from the road surface up to
                    // 4 above it.
                    Vector3 c = root.transform.TransformPoint(new Vector3(x, surface, StartZ));
                    Bounds car = new Bounds(c + Vector3.up * 2f, new Vector3(6f, 4f, 10f));
                    bool clear = true;
                    foreach (Bounds b in boxes) { if (b.Intersects(car)) { clear = false; break; } }
                    if (clear) { return x; }
                }
            }
            return middle;
        }

        // Where the car starts (the player: beside it) and its heading (+z of the roundabout), or
        // false without a test roundabout.
        internal static bool Start(bool player, out Vector3 position, out Quaternion heading)
        {
            position = Vector3.zero;
            heading = Quaternion.identity;
            if (root == null) { return false; }
            position = root.transform.TransformPoint(startLocal + (player ? new Vector3(4f, 0f, 0f) : Vector3.zero));
            heading = Quaternion.LookRotation(root.transform.forward, Vector3.up);
            return true;
        }

        static void Remove()
        {
            if (root == null) { return; }
            ColliderPaint.Clear();
            UnityEngine.Object.Destroy(root);
            root = null;
        }

        static string Num(float v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }
    }

    // Debug console: translucent red boxes over solid box colliders that draw nothing themselves
    // (no enabled renderer on their object), so walls that stop the car without being seen show.
    // A paint box is a child of its collider's object with the collider's centre and size and no
    // collider of its own (removed at once, so it never touches the car).
    internal static class ColliderPaint
    {
        const string PaintName = "NorasJalopyMods.ColliderPaint";
        // Boxes larger than this on a side are ground or AI areas, not walls.
        const float LargestSide = 500f;
        static readonly List<GameObject> painted = new List<GameObject>();
        static Material material;

        // Paints the invisible solid box colliders below under (or, with under null, within radius
        // of at); returns how many were painted. Already painted ones are left as they are.
        internal static int Paint(Transform under, Vector3? at, float radius)
        {
            var colliders = new List<BoxCollider>();
            if (under != null)
            {
                foreach (BoxCollider c in under.GetComponentsInChildren(typeof(BoxCollider), true)) { colliders.Add(c); }
            }
            else if (at.HasValue)
            {
                foreach (Collider c in Physics.OverlapSphere(at.Value, radius))
                {
                    BoxCollider box = c as BoxCollider;
                    if (box != null) { colliders.Add(box); }
                }
            }
            int count = 0;
            foreach (BoxCollider c in colliders)
            {
                if (c == null || c.isTrigger || !c.enabled || c.attachedRigidbody != null) { continue; }
                if (c.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal) && under == null) { continue; }
                Renderer r = c.GetComponent(typeof(Renderer)) as Renderer;
                if (r != null && r.enabled) { continue; }
                Vector3 size = c.bounds.size;
                if (size.x > LargestSide || size.y > LargestSide || size.z > LargestSide) { continue; }
                if (c.transform.Find(PaintName) != null) { continue; }
                GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(box.GetComponent(typeof(Collider)));
                box.name = PaintName;
                box.transform.parent = c.transform;
                box.transform.localPosition = c.center;
                box.transform.localRotation = Quaternion.identity;
                box.transform.localScale = c.size;
                Renderer paint = box.GetComponent(typeof(Renderer)) as Renderer;
                paint.sharedMaterial = Material();
                paint.castShadows = false;
                paint.receiveShadows = false;
                painted.Add(box);
                count++;
            }
            return count;
        }

        internal static int Clear()
        {
            int count = 0;
            foreach (GameObject box in painted)
            {
                if (box == null) { continue; }
                UnityEngine.Object.Destroy(box);
                count++;
            }
            painted.Clear();
            return count;
        }

        static Material Material()
        {
            if (material == null) { material = new Material(Shader.Find("Transparent/Diffuse")) { color = new Color(1f, 0.1f, 0.1f, 0.45f) }; }
            return material;
        }
    }
}
