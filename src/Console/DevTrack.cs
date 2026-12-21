using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NorasJalopyMods
{
    // world track oval <ground> <length> <angle> [radius]: an oval test track (world track area: a flat square, Area) built at run time, for driving tests
    // on one ground over a long distance, level or on a slope, and through curves: two straights of
    // the given length joined by two half circles of the given radius (DevTrackRules, which also
    // holds the slope: the first straight climbs, the second descends, the curves are level). An even
    // road 24 units wide between two rails 1.5 units high without friction, so the car stays on it
    // and slides along a rail at its speed; a new track replaces the previous one. It
    // stands high above the world's origin, where the coordinates are small (far out they keep
    // little precision and parts shiver), clear of the towns' buildings.
    //
    // The ground is what CarLogic sees: it casts a ray straight down from the car and takes a
    // collider on layer 14 tagged "Dirt" as dirt (dirt on the car, dust) and one on layer 17 as
    // grass; anything else is road. The solid track lies on the layer of a real road (the ground
    // under the car when the track is built, else the Default layer), so the wheels touch it
    // whatever the physics settings of layers 14 and 17; for dirt and grass thin trigger boxes on
    // that layer lie just above its middle, which the ground ray hits and the wheels ignore. The
    // material is taken from the real road under the car (the car and the player left out), or a
    // dirt or grass collider's renderer of the scene; where none is found a plain colour (grey,
    // brown, green). Debug console only; nothing of it is saved.
    internal static class DevTrack
    {
        const string RootName = "NorasJalopyMods.TestTrack";
        // High above the origin: the towns are built around it, none reaches this height.
        static readonly Vector3 Origin = new Vector3(0f, 600f, 0f);
        // The road between the rails (DevTrackRules.HalfWidth on each side of the centre line).
        const float Width = 2f * DevTrackRules.HalfWidth;
        // A rail stands at each edge, this high: a vertical wall without friction (Rail), so a car
        // that drifts out slides along it at its speed instead of climbing it or being braked.
        const float RailHeight = 1.5f;
        // The road's texture repeats every this many units.
        const float Tile = 10f;
        // Where the car starts: this far along the first straight (on a shorter one at its middle).
        const float StartAt = 15f;
        const int DirtLayer = 14;
        const int GrassLayer = 17;

        static GameObject root;
        static readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();

        internal static string Run(string[] a)
        {
            string shape = a.Length > 2 ? a[1].ToLowerInvariant() : "";
            if (shape != "oval" && shape != "area") { return DevHelp.Usage("world track"); }
            string ground = a[2].ToLowerInvariant();
            if (ground != "asphalt" && ground != "dirt" && ground != "grass") { return "ground: asphalt, dirt, or grass"; }
            if (shape == "area") { return Area(ground, a); }
            if (a.Length < 5 || a.Length > 6) { return DevHelp.Usage("world track"); }
            float length, angle, radius = DevTrackRules.DefaultRadius;
            if (!Number(a[3], out length)) { length = float.NaN; }
            if (!Number(a[4], out angle)) { angle = float.NaN; }
            if (a.Length == 6 && !Number(a[5], out radius)) { radius = float.NaN; }
            string problem = DevTrackRules.Check(length, angle, radius);
            if (problem != null) { return problem; }
            int roadLayer;
            Material road = RoadSample(out roadLayer);
            // Dirt and grass without a material of the scene get a plain colour of their own, so the
            // grounds stay apart.
            Material used = ground == "asphalt" ? road : Sample(ground);
            int points = Build(length, angle, radius, roadLayer, used, ground);
            // The car to the start, and the player beside it unless seated (then he moves with the car).
            string car = DevCommands.Run("tp car track");
            RigidbodyController player = null;
            Player.Controller(ref player);
            string who = player != null && (player.driving || Player.IsSat(player.seatObj)) ? "player in the car" : DevCommands.Run("tp player track");
            return "track: " + ground + ", oval of two straights of " + Num(length) + " and curves of radius " + Num(radius) + " units, lap " + Num(DevTrackRules.Lap(length, radius))
                + ", " + angle.ToString("0.#", CultureInfo.InvariantCulture) + " degrees (rise " + Num(DevTrackRules.Rise(length, angle)) + "), " + points + " points"
                + ", road layer " + LayerMask.LayerToName(roadLayer) + (used == null ? ", plain colour" : ", material " + used.name)
                + "\n" + car + "\n" + who;
        }

        // track area <ground> [size]: a flat square of size units (default 500) with a rail along its
        // edge, for driving tests that need room (steering hard at speed); the car starts 20 units
        // inside the near edge, facing across.
        static string Area(string ground, string[] a)
        {
            if (a.Length > 4) { return DevHelp.Usage("world track"); }
            float size = DefaultArea;
            if (a.Length == 4 && (!Number(a[3], out size) || size < 50f || size > MaxArea)) { return "size: 50 to " + Num(MaxArea) + " units"; }
            int roadLayer;
            Material road = RoadSample(out roadLayer);
            Material used = ground == "asphalt" ? road : Sample(ground);
            BuildArea(size, roadLayer, used, ground);
            string car = DevCommands.Run("tp car track");
            RigidbodyController player = null;
            Player.Controller(ref player);
            string who = player != null && (player.driving || Player.IsSat(player.seatObj)) ? "player in the car" : DevCommands.Run("tp player track");
            return "track: " + ground + ", flat area of " + Num(size) + " x " + Num(size) + " units, road layer " + LayerMask.LayerToName(roadLayer)
                + (used == null ? ", plain colour" : ", material " + used.name) + "\n" + car + "\n" + who;
        }

        const float DefaultArea = 500f;
        const float MaxArea = 2000f;

        static bool Number(string text, out float value)
        {
            return float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        static string Num(float v) { return v.ToString("0", CultureInfo.InvariantCulture); }

        // Where the car starts (the player: beside it) and which way it faces (along the track,
        // level), or false without a track.
        internal static bool Start(bool player, out Vector3 position, out Quaternion heading)
        {
            position = Vector3.zero;
            heading = Quaternion.identity;
            if (root == null) { return false; }
            DevTrackRules.Point p = start;
            Vector3 right = new Vector3(p.Dz, 0f, -p.Dx);
            position = root.transform.TransformPoint(new Vector3(p.X, p.Y, p.Z) + right * (player ? 3f : 0f));
            heading = Quaternion.LookRotation(root.transform.TransformDirection(new Vector3(p.Dx, 0f, p.Dz)), Vector3.up);
            return true;
        }

        static DevTrackRules.Point start;

        // Returns the number of points of the centre line.
        // A new, empty track root; the previous track and what was made for it are destroyed.
        static void NewRoot()
        {
            if (root != null) { UnityEngine.Object.Destroy(root); }
            foreach (UnityEngine.Object m in made) { if (m != null) { UnityEngine.Object.Destroy(m); } }
            made.Clear();
            root = new GameObject(RootName);
            root.transform.position = Origin;
            root.transform.rotation = Quaternion.identity;
        }

        static void BuildArea(float size, int roadLayer, Material material, string ground)
        {
            NewRoot();
            float half = size / 2f;
            start = new DevTrackRules.Point { X = 0f, Y = 0f, Z = -half + 20f, Dx = 0f, Dz = 1f };
            int n = Mathf.CeilToInt(size / Tile);
            var vertices = new Vector3[(n + 1) * (n + 1)];
            var uv = new Vector2[vertices.Length];
            for (int r = 0; r <= n; r++)
            {
                for (int i = 0; i <= n; i++)
                {
                    float x = -half + size * i / n, z = -half + size * r / n;
                    vertices[r * (n + 1) + i] = new Vector3(x, 0f, z);
                    uv[r * (n + 1) + i] = new Vector2(x / Tile, z / Tile);
                }
            }
            var area = new GameObject("Road");
            area.layer = roadLayer;
            area.transform.parent = root.transform;
            area.transform.localPosition = Vector3.zero;
            area.transform.localRotation = Quaternion.identity;
            Mesh mesh = Strip(vertices, uv, n + 1, n + 1, false, ".Area");
            ((MeshFilter)area.AddComponent(typeof(MeshFilter))).sharedMesh = mesh;
            ((MeshRenderer)area.AddComponent(typeof(MeshRenderer))).sharedMaterial = material ?? Plain(ground);
            ((MeshCollider)area.AddComponent(typeof(MeshCollider))).sharedMesh = mesh;
            // The edge, counter-clockwise; one rail on it.
            var edge = new List<DevTrackRules.Point>
            {
                new DevTrackRules.Point { X = half, Z = -half },
                new DevTrackRules.Point { X = half, Z = half },
                new DevTrackRules.Point { X = -half, Z = half },
                new DevTrackRules.Point { X = -half, Z = -half },
            };
            Rail(edge, 0f, roadLayer);
            if (ground != "asphalt")
            {
                var marker = new GameObject(ground == "dirt" ? "Dirt" : "Grass");
                marker.layer = ground == "dirt" ? DirtLayer : GrassLayer;
                if (ground == "dirt") { marker.tag = "Dirt"; }
                marker.transform.parent = root.transform;
                marker.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                marker.transform.localRotation = Quaternion.identity;
                var box = (BoxCollider)marker.AddComponent(typeof(BoxCollider));
                box.isTrigger = true;
                box.size = new Vector3(size, 0.1f, size);
            }
        }

        static int Build(float length, float angle, float radius, int roadLayer, Material material, string ground)
        {
            NewRoot();
            List<DevTrackRules.Point> path = DevTrackRules.Path(length, angle, radius);
            float startAt = Mathf.Min(StartAt, length / 2f);
            start = path[0];
            foreach (DevTrackRules.Point p in path) { if (p.S <= startAt) { start = p; } }

            var road = new GameObject("Road");
            road.layer = roadLayer;
            road.transform.parent = root.transform;
            road.transform.localPosition = Vector3.zero;
            road.transform.localRotation = Quaternion.identity;
            Mesh mesh = TrackMesh(path, DevTrackRules.Lap(length, radius));
            ((MeshFilter)road.AddComponent(typeof(MeshFilter))).sharedMesh = mesh;
            var renderer = (MeshRenderer)road.AddComponent(typeof(MeshRenderer));
            renderer.sharedMaterial = material ?? Plain(ground);
            ((MeshCollider)road.AddComponent(typeof(MeshCollider))).sharedMesh = mesh;
            Rails(path, roadLayer);

            if (ground != "asphalt") { Markers(path, ground); }
            return path.Count;
        }

        // The even road across the centre line at every point, from its left edge to its right one
        // (the point's right is horizontal, outwards in the curves). The first row is repeated at the
        // end with the lap as its distance, so the texture runs on across the seam.
        static Mesh TrackMesh(List<DevTrackRules.Point> path, float lap)
        {
            float half = Width / 2f;
            // Columns every Tile units, so the road is not one long thin quad per row.
            int columns = Mathf.CeilToInt(Width / Tile);
            var xs = new float[columns + 1];
            for (int i = 0; i <= columns; i++) { xs[i] = -half + Width * i / columns; }
            int rows = path.Count + 1;
            var vertices = new Vector3[rows * xs.Length];
            var uv = new Vector2[vertices.Length];
            for (int r = 0; r < rows; r++)
            {
                DevTrackRules.Point p = path[r % path.Count];
                float v = (r == path.Count ? lap : p.S) / Tile;
                for (int i = 0; i < xs.Length; i++)
                {
                    vertices[r * xs.Length + i] = new Vector3(p.X + p.Dz * xs[i], p.Y, p.Z - p.Dx * xs[i]);
                    uv[r * xs.Length + i] = new Vector2((xs[i] + half) / Tile, v);
                }
            }
            return Strip(vertices, uv, rows, xs.Length, false, ".Road");
        }

        // A rail along each edge: a vertical wall RailHeight high, its faces towards the road and away
        // from it, with a physic material without friction or bounce (combined by the minimum, so the
        // car's own material does not add any).
        static void Rails(List<DevTrackRules.Point> path, int layer)
        {
            Rail(path, -Width / 2f, layer);
            Rail(path, Width / 2f, layer);
        }

        // A rail RailHeight high along the closed path, side units to the right of it (the point's
        // right is horizontal): a vertical wall with both faces, and a physic material without friction
        // or bounce (combined by the minimum, so the car's own material does not add any).
        static void Rail(List<DevTrackRules.Point> path, float side, int layer)
        {
            var physic = new PhysicMaterial(RootName + ".Rail")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicMaterialCombine.Minimum,
                bounceCombine = PhysicMaterialCombine.Minimum,
            };
            made.Add(physic);
            var paint = new Material(Shader.Find("Diffuse")) { color = new Color(0.85f, 0.85f, 0.85f) };
            made.Add(paint);
            int rows = path.Count + 1;
            var vertices = new Vector3[rows * 2];
            var uv = new Vector2[vertices.Length];
            for (int r = 0; r < rows; r++)
            {
                DevTrackRules.Point p = path[r % path.Count];
                var foot = new Vector3(p.X + p.Dz * side, p.Y, p.Z - p.Dx * side);
                vertices[r * 2] = foot;
                vertices[r * 2 + 1] = foot + Vector3.up * RailHeight;
                uv[r * 2] = new Vector2(0f, r);
                uv[r * 2 + 1] = new Vector2(1f, r);
            }
            var rail = new GameObject("Rail");
            rail.layer = layer;
            rail.transform.parent = root.transform;
            rail.transform.localPosition = Vector3.zero;
            rail.transform.localRotation = Quaternion.identity;
            Mesh mesh = Strip(vertices, uv, rows, 2, true, ".Rail");
            ((MeshFilter)rail.AddComponent(typeof(MeshFilter))).sharedMesh = mesh;
            ((MeshRenderer)rail.AddComponent(typeof(MeshRenderer))).sharedMaterial = paint;
            var collider = (MeshCollider)rail.AddComponent(typeof(MeshCollider));
            collider.sharedMesh = mesh;
            collider.sharedMaterial = physic;
        }

        // Triangles between rows of columns (rows along the way, columns to the right or upwards),
        // facing up (or towards the road's middle on the right edge); both sides when twoSided.
        static Mesh Strip(Vector3[] vertices, Vector2[] uv, int rows, int columns, bool twoSided, string name)
        {
            var triangles = new List<int>();
            for (int r = 0; r + 1 < rows; r++)
            {
                for (int i = 0; i + 1 < columns; i++)
                {
                    int a = r * columns + i, b = a + 1, c = a + columns, d = c + 1;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                    if (twoSided)
                    {
                        triangles.Add(a); triangles.Add(b); triangles.Add(c);
                        triangles.Add(b); triangles.Add(d); triangles.Add(c);
                    }
                }
            }
            var mesh = new Mesh { name = RootName + name };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            made.Add(mesh);
            return mesh;
        }

        // The ground ray's targets for dirt and grass: thin trigger boxes just above the even middle,
        // one per run of points in the same direction (one for a straight's even part, one per
        // segment in the curves and the slope's transitions).
        static void Markers(List<DevTrackRules.Point> path, string ground)
        {
            var parent = new GameObject(ground == "dirt" ? "Dirt" : "Grass");
            parent.transform.parent = root.transform;
            parent.transform.localPosition = Vector3.zero;
            parent.transform.localRotation = Quaternion.identity;
            int count = path.Count;
            int from = 0;
            while (from < count)
            {
                Vector3 a = At(path[from]);
                Vector3 dir = (At(path[(from + 1) % count]) - a).normalized;
                int to = from + 1;
                while (to < count && Vector3.Dot((At(path[(to + 1) % count]) - At(path[to])).normalized, dir) > 0.99999f) { to++; }
                Vector3 b = At(path[to % count]);
                var marker = new GameObject("Marker");
                marker.layer = ground == "dirt" ? DirtLayer : GrassLayer;
                if (ground == "dirt") { marker.tag = "Dirt"; }
                marker.transform.parent = parent.transform;
                Quaternion along = Quaternion.LookRotation(b - a, Vector3.up);
                marker.transform.localRotation = along;
                marker.transform.localPosition = (a + b) / 2f + along * Vector3.up * 0.05f;
                var box = (BoxCollider)marker.AddComponent(typeof(BoxCollider));
                box.isTrigger = true;
                // A little longer than the run, so that neighbouring boxes overlap in the curves.
                box.size = new Vector3(Width, 0.1f, Vector3.Distance(a, b) + 0.5f);
                from = to;
            }
        }

        static Vector3 At(DevTrackRules.Point p) { return new Vector3(p.X, p.Y, p.Z); }

        // The ground under the car (or the player): its layer and material, the reference for the
        // road. Default layer and no material when nothing is found.
        static Material RoadSample(out int layer)
        {
            layer = 0;
            Vector3 from = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            GameObject car = Scene.CarObject();
            if (car != null) { from = car.transform.position + Vector3.up * 2f; }
            // The nearest hit below that is neither the car nor the player (the ray starts above the car).
            RaycastHit hit = default(RaycastHit);
            bool found = false;
            Transform carRoot = car != null ? car.transform.root : null;
            Transform playerRoot = Camera.main != null ? Camera.main.transform.root : null;
            foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 20f))
            {
                Transform hr = h.collider.transform.root;
                if (h.collider.isTrigger || hr == carRoot || hr == playerRoot) { continue; }
                // On the track itself: the road of the first build (Remembered) below.
                if (root != null && h.collider.transform.IsChildOf(root.transform)) { continue; }
                if (!found || h.distance < hit.distance) { hit = h; found = true; }
            }
            if (!found) { return root != null ? Remembered(out layer) : null; }
            layer = hit.collider.gameObject.layer;
            Renderer r = hit.collider.renderer;
            rememberedLayer = layer;
            remembered = r != null ? r.sharedMaterial : null;
            return remembered;
        }

        // Built again while the car stands on the track: the road of the first build.
        static int rememberedLayer;
        static Material remembered;

        static Material Remembered(out int layer)
        {
            layer = rememberedLayer;
            return remembered;
        }

        // A material of the scene's dirt (a collider tagged "Dirt") or grass (a collider on layer 17).
        static Material Sample(string ground)
        {
            foreach (Collider c in UnityEngine.Object.FindObjectsOfType(typeof(Collider)))
            {
                if (root != null && c.transform.IsChildOf(root.transform)) { continue; }
                bool match = ground == "dirt" ? c.tag == "Dirt" : c.gameObject.layer == GrassLayer;
                if (!match) { continue; }
                Renderer r = c.renderer ?? c.GetComponentInChildren(typeof(Renderer)) as Renderer;
                if (r != null && r.sharedMaterial != null) { return r.sharedMaterial; }
            }
            return null;
        }

        static Material Plain(string ground)
        {
            var m = new Material(Shader.Find("Diffuse"));
            m.color = ground == "dirt" ? new Color(0.45f, 0.33f, 0.2f) : ground == "grass" ? new Color(0.3f, 0.5f, 0.2f) : new Color(0.3f, 0.3f, 0.3f);
            made.Add(m);
            return m;
        }
    }
}
