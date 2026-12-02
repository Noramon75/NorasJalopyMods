using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NorasJalopyMods
{
    // track <ground> <length> <angle>: a straight test track built at run time, for driving tests on
    // one ground over a long distance, level or on a slope. 10 units wide with an even middle and
    // sides that rise 1.5 units (a U), so the car stays on it, and a wall at each end; a new track
    // replaces the previous one. It stands high above the world's origin, where the coordinates are
    // small (far out they keep little precision and parts shiver), clear of the towns' buildings.
    //
    // The ground is what CarLogic sees: it casts a ray straight down from the car and takes a
    // collider on layer 14 tagged "Dirt" as dirt (dirt on the car, dust) and one on layer 17 as
    // grass; anything else is road. The solid track lies on the layer of a real road (the ground
    // under the car when the track is built, else the Default layer), so the wheels touch it
    // whatever the physics settings of layers 14 and 17; for dirt and grass a thin trigger box on
    // that layer lies just above its middle, which the ground ray hits and the wheels ignore. The
    // material is taken from the real road under the car (the car and the player left out), or a
    // dirt or grass collider's renderer of the scene; where none is found a plain colour (grey,
    // brown, green). Debug console only; nothing of it is saved.
    internal static class DevTrack
    {
        const string RootName = "NorasJalopyMods.TestTrack";
        // High above the origin: the towns are built around it, none reaches this height.
        static readonly Vector3 Origin = new Vector3(0f, 600f, 0f);
        const float Width = 10f;
        const float SideWidth = 2f;
        const float SideHeight = 1.5f;
        const float Step = 10f;
        const float WallHeight = 3f;
        const float MaxLength = 10000f;
        // Where the car starts: this far along the track from its beginning.
        const float StartAt = 15f;
        const int DirtLayer = 14;
        const int GrassLayer = 17;

        static GameObject root;
        static Material[] made = new Material[0];

        internal static string Run(string[] a)
        {
            if (a.Length != 4) { return DevHelp.Usage("track"); }
            string ground = a[1].ToLowerInvariant();
            if (ground != "asphalt" && ground != "dirt" && ground != "grass") { return "ground: asphalt, dirt, or grass"; }
            float length, angle;
            if (!float.TryParse(a[2].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out length) || length < 50f || length > MaxLength)
            {
                return "length: 50 to " + MaxLength.ToString("0", CultureInfo.InvariantCulture) + " (units, about metres)";
            }
            if (!float.TryParse(a[3].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out angle) || angle < -30f || angle > 30f)
            {
                return "angle: -30 to 30 degrees (positive uphill)";
            }
            int roadLayer;
            Material road = RoadSample(out roadLayer);
            // Dirt and grass without a material of the scene get a plain colour of their own, so the
            // grounds stay apart.
            Material used = ground == "asphalt" ? road : Sample(ground);
            Build(length, angle, roadLayer, used, ground);
            // The car to the start, and the player beside it unless seated (then he moves with the car).
            string car = DevCommands.Run("tp car track");
            RigidbodyController player = null;
            Player.Controller(ref player);
            string who = player != null && (player.driving || Player.IsSat(player.seatObj)) ? "player in the car" : DevCommands.Run("tp player track");
            return "track: " + ground + ", " + length.ToString("0", CultureInfo.InvariantCulture) + " units, " + angle.ToString("0.#", CultureInfo.InvariantCulture)
                + " degrees, road layer " + LayerMask.LayerToName(roadLayer) + (used == null ? ", plain colour" : ", material " + used.name)
                + "\n" + car + "\n" + who;
        }

        // Where the car starts (the player: beside it) and which way it faces (along the track,
        // level), or false without a track.
        internal static bool Start(bool player, out Vector3 position, out Quaternion heading)
        {
            position = Vector3.zero;
            heading = Quaternion.identity;
            if (root == null) { return false; }
            Transform t = root.transform;
            position = t.TransformPoint(new Vector3(player ? Width / 2f - 1.5f : 0f, 0f, StartAt));
            Vector3 along = t.forward;
            along.y = 0f;
            heading = Quaternion.LookRotation(along.normalized, Vector3.up);
            return true;
        }

        static void Build(float length, float angle, int roadLayer, Material material, string ground)
        {
            if (root != null) { UnityEngine.Object.Destroy(root); }
            foreach (Material m in made) { if (m != null) { UnityEngine.Object.Destroy(m); } }
            made = new Material[0];
            root = new GameObject(RootName);
            root.transform.position = Origin;
            // Uphill along +z for a positive angle.
            root.transform.rotation = Quaternion.Euler(-angle, 0f, 0f);

            var road = new GameObject("Road");
            road.layer = roadLayer;
            road.transform.parent = root.transform;
            road.transform.localPosition = Vector3.zero;
            road.transform.localRotation = Quaternion.identity;
            Mesh mesh = TrackMesh(length);
            ((MeshFilter)road.AddComponent(typeof(MeshFilter))).sharedMesh = mesh;
            var renderer = (MeshRenderer)road.AddComponent(typeof(MeshRenderer));
            renderer.sharedMaterial = material ?? Plain(ground);
            ((MeshCollider)road.AddComponent(typeof(MeshCollider))).sharedMesh = mesh;

            Wall(-StartAt / 3f, roadLayer);
            Wall(length, roadLayer);

            if (ground != "asphalt")
            {
                // The ground ray's target: a thin trigger just above the even middle.
                var marker = new GameObject(ground == "dirt" ? "Dirt" : "Grass");
                marker.layer = ground == "dirt" ? DirtLayer : GrassLayer;
                if (ground == "dirt") { marker.tag = "Dirt"; }
                marker.transform.parent = root.transform;
                marker.transform.localPosition = new Vector3(0f, 0.05f, length / 2f);
                marker.transform.localRotation = Quaternion.identity;
                var box = (BoxCollider)marker.AddComponent(typeof(BoxCollider));
                box.isTrigger = true;
                box.size = new Vector3(Width, 0.1f, length);
            }
        }

        // The cross-section: the even middle, then each side rising SideHeight over SideWidth; one
        // row of it every Step units along +z.
        static Mesh TrackMesh(float length)
        {
            float half = Width / 2f;
            float[] xs = { -half - SideWidth, -half, half, half + SideWidth };
            float[] ys = { SideHeight, 0f, 0f, SideHeight };
            int rows = Mathf.CeilToInt(length / Step) + 1;
            var vertices = new Vector3[rows * xs.Length];
            var uv = new Vector2[vertices.Length];
            for (int r = 0; r < rows; r++)
            {
                float z = Mathf.Min(r * Step, length);
                for (int i = 0; i < xs.Length; i++)
                {
                    vertices[r * xs.Length + i] = new Vector3(xs[i], ys[i], z);
                    uv[r * xs.Length + i] = new Vector2((xs[i] + half + SideWidth) / Width, z / Width);
                }
            }
            var triangles = new List<int>();
            for (int r = 0; r + 1 < rows; r++)
            {
                for (int i = 0; i + 1 < xs.Length; i++)
                {
                    int a = r * xs.Length + i, b = a + 1, c = a + xs.Length, d = c + 1;
                    // Facing up (towards +y) seen from above.
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                }
            }
            var mesh = new Mesh { name = RootName + ".Road" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Wall(float z, int layer)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.layer = layer;
            wall.transform.parent = root.transform;
            wall.transform.localRotation = Quaternion.identity;
            wall.transform.localScale = new Vector3(Width + 2f * SideWidth, WallHeight, 1f);
            wall.transform.localPosition = new Vector3(0f, WallHeight / 2f, z);
        }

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
                if (!found || h.distance < hit.distance) { hit = h; found = true; }
            }
            if (!found) { return null; }
            if (root != null && hit.collider.transform.IsChildOf(root.transform)) { return Remembered(out layer); }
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
            made = new[] { m };
            return m;
        }
    }
}
