using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace NorasJalopyMods
{
    // "car near show follow [radius]": every solid collider that can stop the car, painted
    // translucent around the car while it drives, for finding misplaced walls (a fence the car
    // drives through, a wall where nothing is drawn). Repainted every second: colliders that come
    // within radius (default 60) are painted, paint farther than 1.5 radius is removed.
    //   red   a collider whose object draws nothing (an invisible wall)
    //   blue  a collider of a drawn object (fences, walls, buildings, kerbs)
    // A box collider is painted as its box, a mesh collider as its own mesh, others by their bounds.
    // Left out: triggers, colliders on a rigidbody (AI cars, loose items), the car, the player, the
    // mods' objects, ground (the dirt and grass layers 14 and 17, meshes whose surface faces mostly
    // up, flat colliders wider than GroundWidth), and anything larger than LargestSide.
    // "car near note <text>" writes the car's place with the text to wall-notes.txt.
    internal static class DevColliders
    {
        const string PaintName = "NorasJalopyMods.ColliderView";
        const float FollowDefault = 60f, FollowMax = 150f;
        const float LargestSide = 500f;
        // A collider at most this high for its width is ground when it is wider than GroundWidth.
        const float GroundFlat = 0.1f, GroundWidth = 20f;
        // A mesh whose triangle area faces up (normal y above 0.7) by more than this share is ground.
        const float GroundUpShare = 0.6f;

        sealed class Paint
        {
            internal Collider Collider;
            internal GameObject Box;
        }

        static readonly Dictionary<int, Paint> painted = new Dictionary<int, Paint>();
        // Per mesh (instance id): whether it is ground.
        static readonly Dictionary<int, bool> groundMesh = new Dictionary<int, bool>();
        static Material red, blue;
        // The running follow loop ends when this no longer matches its own number.
        static int generation;
        static float followRadius;

        internal static string Follow(string arg)
        {
            float radius = FollowDefault;
            if (arg != null && (!float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out radius) || radius <= 0f || radius > FollowMax))
            {
                return "car near show follow [radius]: radius above 0 and at most " + FollowMax.ToString("0", CultureInfo.InvariantCulture);
            }
            if (DevConsole.Instance == null) { return "no console object"; }
            followRadius = radius;
            // A new loop each time (the old one ends), also after a console restarted with a scene.
            DevConsole.Instance.StartCoroutine(Run(++generation));
            return "colliders within " + radius.ToString("0", CultureInfo.InvariantCulture) + " of the car painted while it moves: red invisible, blue drawn (car near hide stops; car near note <text> keeps the place)";
        }

        // Stops following and removes the paint; how many paint objects were removed.
        internal static int Clear()
        {
            generation++;
            int count = 0;
            foreach (Paint p in painted.Values)
            {
                if (p.Box == null) { continue; }
                UnityEngine.Object.Destroy(p.Box);
                count++;
            }
            painted.Clear();
            return count;
        }

        static IEnumerator Run(int mine)
        {
            while (mine == generation)
            {
                try { Repaint(); }
                catch (Exception e) { DevConsole.Instance.Report("car near show follow: " + e.GetType().Name + " " + e.Message); }
                float next = Time.realtimeSinceStartup + 1f;
                while (Time.realtimeSinceStartup < next) { yield return null; }
            }
        }

        static void Repaint()
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            Rigidbody body = car == null ? null : Scene.Body(car.transform);
            if (body == null) { return; }
            Vector3 at = body.worldCenterOfMass;
            Transform carRoot = body.transform.root;
            RigidbodyController player = null;
            Player.Controller(ref player);
            Transform playerRoot = player == null ? null : player.transform.root;

            // Paint whose collider is gone (a new scene, a segment removed) or far away.
            var drop = new List<int>();
            float far = followRadius * 1.5f;
            foreach (KeyValuePair<int, Paint> p in painted)
            {
                if (p.Value.Collider == null || p.Value.Box == null || (p.Value.Collider.ClosestPointOnBounds(at) - at).magnitude > far)
                {
                    if (p.Value.Box != null) { UnityEngine.Object.Destroy(p.Value.Box); }
                    drop.Add(p.Key);
                }
            }
            foreach (int id in drop) { painted.Remove(id); }

            foreach (Collider c in Physics.OverlapSphere(at, followRadius))
            {
                if (c == null || painted.ContainsKey(c.GetInstanceID())) { continue; }
                if (c.isTrigger || !c.enabled || c.attachedRigidbody != null) { continue; }
                Transform root = c.transform.root;
                if (root == carRoot || root == playerRoot || root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                if (IsGround(c)) { continue; }
                Vector3 size = c.bounds.size;
                if (size.x > LargestSide || size.y > LargestSide || size.z > LargestSide) { continue; }
                Renderer r = c.GetComponent(typeof(Renderer)) as Renderer;
                bool drawn = r != null && r.enabled;
                GameObject box = Make(c, drawn ? Blue() : Red());
                if (box != null) { painted[c.GetInstanceID()] = new Paint { Collider = c, Box = box }; }
            }
        }

        static bool IsGround(Collider c)
        {
            int layer = c.gameObject.layer;
            if (layer == 14 || layer == 17) { return true; }
            Vector3 size = c.bounds.size;
            float wide = Mathf.Max(size.x, size.z);
            if (wide > GroundWidth && size.y < wide * GroundFlat) { return true; }
            MeshCollider mesh = c as MeshCollider;
            if (mesh == null || mesh.sharedMesh == null) { return false; }
            int id = mesh.sharedMesh.GetInstanceID();
            bool ground;
            if (!groundMesh.TryGetValue(id, out ground))
            {
                ground = FacesUp(mesh.sharedMesh, mesh.transform);
                groundMesh[id] = ground;
            }
            return ground;
        }

        // Whether most of the mesh's surface faces up, in the world (its object's rotation and scale).
        static bool FacesUp(Mesh mesh, Transform t)
        {
            Vector3[] v;
            int[] tri;
            try { v = mesh.vertices; tri = mesh.triangles; }
            catch (Exception) { return false; }
            // A mesh not readable from scripts gives empty arrays (and a log line).
            if (v == null || tri == null || v.Length == 0 || tri.Length < 3) { return false; }
            float up = 0f, all = 0f;
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                Vector3 a = t.TransformPoint(v[tri[i]]), b = t.TransformPoint(v[tri[i + 1]]), d = t.TransformPoint(v[tri[i + 2]]);
                Vector3 n = Vector3.Cross(b - a, d - a);
                float area = n.magnitude;
                if (area <= 0f) { continue; }
                all += area;
                if (Mathf.Abs(n.y) / area > 0.7f) { up += area; }
            }
            return all > 0f && up / all > GroundUpShare;
        }

        // The paint object: a box collider's box and a mesh collider's mesh as children of the
        // collider's object (so they share its place, rotation, and scale), any other collider as a
        // box over its world bounds. Paint has no collider, so it never touches the car.
        static GameObject Make(Collider c, Material material)
        {
            GameObject box;
            BoxCollider boxCollider = c as BoxCollider;
            MeshCollider meshCollider = c as MeshCollider;
            if (boxCollider != null)
            {
                box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(box.GetComponent(typeof(Collider)));
                box.transform.parent = c.transform;
                box.transform.localPosition = boxCollider.center;
                box.transform.localRotation = Quaternion.identity;
                box.transform.localScale = boxCollider.size;
            }
            else if (meshCollider != null && meshCollider.sharedMesh != null)
            {
                box = new GameObject();
                box.AddComponent<MeshFilter>().sharedMesh = meshCollider.sharedMesh;
                box.AddComponent<MeshRenderer>();
                box.transform.parent = c.transform;
                box.transform.localPosition = Vector3.zero;
                box.transform.localRotation = Quaternion.identity;
                box.transform.localScale = Vector3.one;
            }
            else
            {
                box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(box.GetComponent(typeof(Collider)));
                box.transform.position = c.bounds.center;
                box.transform.localScale = c.bounds.size;
            }
            box.name = PaintName;
            Renderer paint = box.GetComponent(typeof(Renderer)) as Renderer;
            paint.sharedMaterial = material;
            paint.castShadows = false;
            paint.receiveShadows = false;
            return box;
        }

        static Material Red()
        {
            if (red == null) { red = new Material(Shader.Find("Transparent/Diffuse")) { color = new Color(1f, 0.1f, 0.1f, 0.45f) }; }
            return red;
        }

        static Material Blue()
        {
            if (blue == null) { blue = new Material(Shader.Find("Transparent/Diffuse")) { color = new Color(0.1f, 0.5f, 1f, 0.35f) }; }
            return blue;
        }

        // "car near note <text>": the car's place and heading, the town, and the text, one line in
        // wall-notes.txt of the debug folder (kept across game starts) and in the console.
        internal static string Note(string text)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            Rigidbody body = car == null ? null : Scene.Body(car.transform);
            if (body == null) { return "no car"; }
            RouteGenerator g = Scene.Route();
            string where = g == null ? "" : ", town " + g.routeLevel + " " + InfoStrings.Town(g.routeLevel) + (g.drivingTowardsHome ? " (home)" : " (out)");
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " car at " + DevCommands.At(body.position)
                + ", heading " + body.rotation.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture) + where + ": " + text;
            File.AppendAllText(SettingsFolder.File("wall-notes.txt"), line + Environment.NewLine);
            return "noted in wall-notes.txt: " + line;
        }
    }
}
