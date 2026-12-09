using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Instruments in the camera views (GfxCameraHudInfo): while Camera views shows the car from
    // outside, copies of the car's own instruments are drawn in front of that view: speedometer,
    // fuel gauge, clock, and the digital dash when it is installed. No extra camera: the copies are
    // meshes of their own, built from the instruments' meshes and materials (no game scripts),
    // placed in front of the moved camera in ThirdPersonCamera.OnPreCull and switched off in the
    // seat view (ThirdPersonCamera.Update). They stay switched on between renders: switched on in
    // OnPreCull they were not drawn in that frame (the camera's culling did not see them).
    //
    // Every copy takes its original's local pose, active state, and materials every frame, so the
    // needles, the odometer rolls, the clock hands, and the dash's warning lights move with them.
    // The copies repeat the originals' chain of transforms from the scene's root (empty
    // transforms for the ancestors), so they compose exactly as the originals do: the car model
    // is mirrored by negative scales, which a world rotation and scale do not reproduce. A mount
    // above that chain maps the world onto the camera.
    //
    // Game 1.0 (scene data): the needles are SpeedoTEST and fuelometerTEST and the odometer rolls
    // CarLogic.odometerDials (CarControleScript.speedOMeterPointer / fuelOMeterPointer); their dial
    // faces are part of the first submesh of the big Dashboard mesh, so the speedometer and the
    // fuel gauge get rebuilt dial faces (DialShape) instead of a copy of the Dashboard. The clock
    // (Clock, whose mesh is housing, face and glass in one) gets a rebuilt face (ClockFace) under
    // copies of its hands (clockHolder). The digital dash (UpgradeHolders/DashboardDamageTracker)
    // is copied without its cable and its glass, its body (Cube_1476) rebuilt without the black housing
    // (DashFace).
    internal sealed class GfxCameraHud
    {
        internal const string Speed = "speed";
        internal const string Fuel = "fuel";
        internal const string Clock = "clock";
        internal const string Dash = "dash";
        internal static readonly string[] Names = { Speed, Fuel, Clock, Dash };

        // Per element: where its middle stands in front of the camera (camera space, world units),
        // how it is turned from the driver's view of it (degrees: roll, pitch, yaw), and a zoom
        // factor. The debug console's "hud" command sets them for trying. A class, not a struct in
        // a Dictionary: the runtime compiles generic code over value types (Dictionary<string,
        // Vector3>, List<Vector3>) only when first used, here at the first outside view, and late
        // compiled code can crash the game (docs/game/menu.md, Pre-compile game code), so the
        // HUD uses none.
        internal sealed class Tune
        {
            public Vector3 Pos, Tilt;
            public float Size;
            // The game's parts (needles, hands, symbols) moved against the own faces behind them,
            // along the screen's right and up (world units at the element's distance): where the
            // faces built anew sit a little off the originals' marks.
            public Vector2 Parts;
            public Tune(Vector3 pos, Vector3 tilt, float size, Vector2 parts = default(Vector2)) { Pos = pos; Tilt = tilt; Size = size; Parts = parts; }
        }

        internal static readonly Dictionary<string, Tune> Tunes = new Dictionary<string, Tune>
        {
            { Speed, new Tune(new Vector3(0.63f, -0.31f, 0.5f), new Vector3(-5f, 20f, 20f), 2.5f) },
            // The fuel needle's pivot sits a little left of and above the middle of its face built anew.
            { Fuel, new Tune(new Vector3(0.49f, -0.35f, 0.5f), new Vector3(-8f, 20f, 25f), 2f, new Vector2(0.002f, -0.003f)) },
            // The clock stands whole on the screen, a little below its top right corner, where
            // Weekdays draws its line.
            { Clock, new Tune(new Vector3(0.4f, 0.21f, 0.3f), new Vector3(-23f, 0f, 45f), 1.75f) },
            { Dash, new Tune(new Vector3(-0.64f, -0.32f, 0.5f), new Vector3(-1f, 25f, 0f), 1.75f) },
        };

        // The copies' size against the originals.
        internal static float Scale = 0.3f;
        // How much of the copies' depth along the camera's forward is kept (1: all of it). A tenth:
        // flat enough to read as a picture, deep enough that the odometer rolls' rows above and
        // below the window stay behind the dial face instead of flickering through it.
        internal static float Flat = 0.1f;
        // How much nearer to the camera (world units, along its forward) the copies of the game's
        // moving parts stand than the HUD's own faces behind them (dial faces, clock plate, the
        // dash's face). Pressed flat, the millimetres between a needle and its face shrink below
        // what the depth buffer tells apart, and the two flickered through each other; this gap
        // keeps every needle, hand, and symbol in front. Each pulled part is scaled towards the
        // camera, so it keeps its size and place on the screen. The odometer rolls stay:
        // the dial face hides their rows above and below the window. Debug console "hud push".
        internal static float Push = 0.002f;
        // How much of the odometer rolls' depth is kept (1: all of it), on a layer of their own.
        // The rolls lie between the needle's pivot and the plane of the face built anew; kept
        // deeper than the face (Flat), they go behind it and the odometer vanishes (at 1 it is
        // gone), so they keep the same share as the rest. Debug console "hud rolls".
        internal static float RollsFlat = 0.1f;

        // Render queue: after everything else (+1 for transparent materials). The depth around the
        // copies is left alone: the game's fog is drawn from the depth, so any depth written where
        // no copy is shows as a lighter or darker patch.
        const int CopyQueue = 3900;

        sealed class Pair
        {
            public Transform Original;
            public Transform Copy;
            public Renderer OriginalRenderer;
            public Renderer CopyRenderer;
        }

        sealed class Element
        {
            public string Name;
            // Mount holds the copies; Screen above it stands parallel to the screen and presses
            // them flat along the camera's forward.
            public Transform Screen;
            public Transform Mount;
            public readonly List<Pair> Pairs = new List<Pair>();
            // The copies of the sources pulled towards the camera (Push), with their originals.
            public readonly List<Pair> Pulled = new List<Pair>();
            // Original -> copy, for every transform of the element.
            public readonly Dictionary<Transform, Transform> Made = new Dictionary<Transform, Transform>();
            // A second layer placed like Screen and Mount but pressed flat by RollsFlat (the
            // odometer rolls), with its own chain of copies; null for the other elements.
            public Transform DeepScreen;
            public Transform DeepMount;
            public readonly Dictionary<Transform, Transform> DeepMade = new Dictionary<Transform, Transform>();
            // The middle (car space) and the driver's view of it (car space).
            public Vector3 Anchor;
            public Quaternion View;
            public bool Shown;
            // The renderers of the HUD's own meshes (not synced from an original).
            public readonly List<Renderer> Own = new List<Renderer>();
        }

        // The HUD last built, and a request to build it anew (debug console).
        internal static GfxCameraHud Current;
        internal static bool RebuildRequested;

        readonly Transform car;
        readonly List<Element> elements = new List<Element>();
        readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();

        internal Transform Car { get { return car; } }

        GfxCameraHud(Transform car) { this.car = car; }

        // The copies of the car's instruments; eye is the seat camera's position (world).
        internal static GfxCameraHud Build(Transform car, Vector3 eye)
        {
            var hud = new GfxCameraHud(car);
            try { hud.Setup(eye); Current = hud; }
            catch (System.Exception e) { Log(Level.Error, "Camera views instruments: building failed: " + e.Message); hud.Destroy(); return null; }
            return hud;
        }

        void Setup(Vector3 eye)
        {
            CarControleScript control = car.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
            CarLogic logic = car.GetComponent(typeof(CarLogic)) as CarLogic;
            Transform speedo = control != null && control.speedOMeterPointer != null ? control.speedOMeterPointer.transform : car.Find("SpeedoTEST");
            Transform fuel = control != null && control.fuelOMeterPointer != null ? control.fuelOMeterPointer.transform : car.Find("fuelometerTEST");
            Transform dashboard = car.Find("Dashboard");
            Transform clock = car.Find("Clock");
            Transform tracker = car.Find("UpgradeHolders/DashboardDamageTracker");

            Material face = dashboard != null && dashboard.renderer != null ? dashboard.renderer.sharedMaterial : null;
            if (speedo != null && face != null)
            {
                var rolls = new List<Transform>();
                if (logic != null && logic.odometerDials != null) { foreach (GameObject d in logic.odometerDials) { if (d != null) { rolls.Add(d.transform); } } }
                Element e = Add(Speed, new List<Transform> { speedo }, null, speedo.position, eye, rolls);
                Pull(e, speedo);
                AddDial(e, speedo, SpeedDial, face);
            }
            if (fuel != null && face != null)
            {
                Element e = Add(Fuel, new List<Transform> { fuel }, null, fuel.position, eye);
                Pull(e, fuel);
                AddDial(e, fuel, FuelDial, face);
            }
            if (clock != null)
            {
                Transform hands = clock.Find("clockHolder");
                Material material = clock.renderer != null ? clock.renderer.sharedMaterial : null;
                if (hands != null && material != null)
                {
                    Element e = Add(Clock, new List<Transform> { hands }, null, hands.position, eye);
                    Pull(e, hands);
                    AddMesh(e, clock, ClockFace(), material);
                }
            }
            if (tracker != null)
            {
                Transform body = tracker.Find("MeshReciever/Cube_1476");
                Element e = Add(Dash, new List<Transform> { tracker }, new[] { "cable", "Glass" }, body != null && body.renderer != null ? body.renderer.bounds.center : tracker.position, eye);
                // The symbols lie on the body's face, which is drawn anew below as an own mesh in
                // the body's copy: every copied part with a renderer but the body is pulled.
                PullRenderers(e, body);
                // The body (Cube_1476: face, grey ring, black housing in one mesh) is drawn
                // anew without its housing.
                Pair copy = body == null || body.renderer == null ? null : e.Pairs.Find(p => p.Original == body);
                if (copy != null && copy.CopyRenderer != null)
                {
                    Material material = body.renderer.sharedMaterial;
                    Object.Destroy(copy.CopyRenderer);
                    Object.Destroy(copy.Copy.GetComponent(typeof(MeshFilter)));
                    copy.CopyRenderer = null;
                    copy.OriginalRenderer = null;
                    AddMesh(e, body, DashFace(), material);
                }
            }
            Hide();
            Log(Level.Info, "Camera views instruments: " + elements.Count + " elements copied from " + car.name);
        }

        // An element: a mount with copies of the sources (and their ancestors up to the scene's
        // root); its middle and the driver's view of it from the eye, with the car's up.
        // deep: sources copied on a layer of their own (Deep), pressed flat by RollsFlat instead of
        // Flat (the odometer rolls).
        Element Add(string name, List<Transform> sources, string[] skip, Vector3 middle, Vector3 eye, List<Transform> deep = null)
        {
            var e = new Element { Name = name };
            e.Screen = new GameObject("NorasJalopyMods.Hud." + name).transform;
            e.Mount = new GameObject("Mount").transform;
            e.Mount.parent = e.Screen;
            // Listed before anything can fail, so Destroy also removes a half-built element.
            elements.Add(e);
            Dictionary<Transform, Transform> made = e.Made;
            foreach (Transform source in sources) { Copy(e, source, Chain(e, source.parent, made, e.Mount), made, skip); }
            if (deep != null && deep.Count > 0)
            {
                e.DeepScreen = new GameObject("NorasJalopyMods.Hud." + name + ".Deep").transform;
                e.DeepMount = new GameObject("Mount").transform;
                e.DeepMount.parent = e.DeepScreen;
                foreach (Transform source in deep) { Copy(e, source, Chain(e, source.parent, e.DeepMade, e.DeepMount), e.DeepMade, skip); }
            }
            e.Anchor = car.InverseTransformPoint(middle);
            Vector3 look = middle - eye;
            Quaternion view = Quaternion.LookRotation(look.sqrMagnitude > 1e-6f ? look : car.root.forward, car.root.up);
            e.View = Quaternion.Inverse(car.rotation) * view;
            return e;
        }

        // The copy of original (made by Add) is pulled towards the camera in Show.
        static void Pull(Element e, Transform original)
        {
            Pair pair = e.Pairs.Find(p => p.Original == original);
            if (pair != null) { e.Pulled.Add(pair); }
        }

        // Every copied part with a renderer except one (and what lies below it), each once: a part
        // below one already pulled moves with it. Add lists parents before their children.
        static void PullRenderers(Element e, Transform except)
        {
            foreach (Pair p in e.Pairs)
            {
                if (p.CopyRenderer == null || p.Original == except || Below(p.Original, except)) { continue; }
                if (e.Pulled.Exists(q => Below(p.Original, q.Original))) { continue; }
                e.Pulled.Add(p);
            }
        }

        static bool Below(Transform t, Transform ancestor)
        {
            if (ancestor == null) { return false; }
            for (Transform u = t.parent; u != null; u = u.parent) { if (u == ancestor) { return true; } }
            return false;
        }

        Transform Chain(Element e, Transform t, Dictionary<Transform, Transform> made, Transform root)
        {
            if (t == null) { return root; }
            Transform done;
            if (made.TryGetValue(t, out done)) { return done; }
            Transform parent = Chain(e, t.parent, made, root);
            Transform copy = new GameObject(t.name).transform;
            copy.parent = parent;
            made[t] = copy;
            e.Pairs.Add(new Pair { Original = t, Copy = copy });
            return copy;
        }

        void Copy(Element e, Transform source, Transform parent, Dictionary<Transform, Transform> made, string[] skip)
        {
            if (made.ContainsKey(source) || (skip != null && System.Array.IndexOf(skip, source.name) >= 0)) { return; }
            var go = new GameObject(source.name);
            Transform copy = go.transform;
            copy.parent = parent;
            made[source] = copy;
            var pair = new Pair { Original = source, Copy = copy };
            MeshFilter mf = source.GetComponent(typeof(MeshFilter)) as MeshFilter;
            Renderer r = source.renderer;
            if (mf != null && mf.sharedMesh != null && r is MeshRenderer)
            {
                ((MeshFilter)go.AddComponent(typeof(MeshFilter))).sharedMesh = mf.sharedMesh;
                var cr = (MeshRenderer)go.AddComponent(typeof(MeshRenderer));
                cr.castShadows = false;
                cr.receiveShadows = false;
                pair.OriginalRenderer = r;
                pair.CopyRenderer = cr;
            }
            e.Pairs.Add(pair);
            for (int i = 0; i < source.childCount; i++) { Copy(e, source.GetChild(i), copy, made, skip); }
        }

        // The dial faces of the speedometer and the fuel gauge are part of the big Dashboard mesh
        // (its first submesh), which cannot be read from the CPU or cut, so each is built anew in the
        // shape the Dashboard mesh gives it (game 1.0, measured in Frame's own space, where the
        // needles turn about the x axis): a regular ten-sided face just behind the needle's pivot,
        // textured from the Dashboard material's texture (Trabbi_Julia2) by a linear map, and a
        // ten-sided ring around it, flat in the face's plane (in the game it stands out towards the
        // driver, with chamfered corners): its inner slope in the darker, its front in the lighter
        // shade the lit ring shows in the cockpit (RingInner, RingOuter). Every triangle is there
        // twice, once for each side, since the car model is mirrored (negative scale).
        sealed class DialShape
        {
            public Vector2 Centre;          // the face's middle from the needle's pivot (Frame's y, z)
            public float FaceX, Radius;     // the face: depth (x, + towards the car's front) and radius
            public float RingIn, RingOut;   // where the ring's front begins and its outer radius
            public Vector2 FaceUv;          // texture coordinates of the face's middle
            public Vector2 UvPerUnit;       // u per unit of z, v per unit of y

            internal Mesh Build(Vector3 pivot)
            {
                var b = new MeshParts();
                for (int k = 0; k < Sides; k++)
                {
                    int n = (k + 1) % Sides;
                    b.Both(Point(pivot, FaceX, 0f, k), Point(pivot, FaceX, Radius, k), Point(pivot, FaceX, Radius, n),
                        FaceUv, FaceUvAt(Radius, k), FaceUvAt(Radius, n));
                    b.Quad(Point(pivot, FaceX, Radius, k), Point(pivot, FaceX, Radius, n), Point(pivot, FaceX, RingIn, n), Point(pivot, FaceX, RingIn, k), RingInner);
                    b.Quad(Point(pivot, FaceX, RingIn, k), Point(pivot, FaceX, RingIn, n), Point(pivot, FaceX, RingOut, n), Point(pivot, FaceX, RingOut, k), RingOuter);
                }
                return b.Finish("NorasJalopyMods.Dial");
            }

            const int Sides = 10;

            Vector3 Point(Vector3 pivot, float x, float r, int k)
            {
                float a = k * 2f * Mathf.PI / Sides;
                return pivot + new Vector3(x, Centre.x + r * Mathf.Cos(a), Centre.y + r * Mathf.Sin(a));
            }

            Vector2 FaceUvAt(float r, int k)
            {
                float a = k * 2f * Mathf.PI / Sides;
                return new Vector2(FaceUv.x + UvPerUnit.x * r * Mathf.Sin(a), FaceUv.y + UvPerUnit.y * r * Mathf.Cos(a));
            }
        }

        // The parts of a mesh of the HUD's own, in plain arrays (see Tune: no List<Vector3>).
        sealed class MeshParts
        {
            const int Max = 1024;
            readonly Vector3[] v = new Vector3[Max];
            readonly Vector2[] uv = new Vector2[Max];
            readonly Color[] tint = new Color[Max];
            int count;

            // One triangle for each side, with vertices of its own (flat normals), and the tint its
            // texture colour is multiplied with (see OwnMaterial).
            internal void Both(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Color t)
            {
                v[count] = a; v[count + 1] = b; v[count + 2] = c; v[count + 3] = a; v[count + 4] = c; v[count + 5] = b;
                uv[count] = ua; uv[count + 1] = ub; uv[count + 2] = uc; uv[count + 3] = ua; uv[count + 4] = uc; uv[count + 5] = ub;
                for (int i = 0; i < 6; i++) { tint[count + i] = t; }
                count += 6;
            }

            internal void Both(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc) { Both(a, b, c, ua, ub, uc, Color.white); }

            internal void Both(Vector3 a, Vector3 b, Vector3 c, Vector2 colour) { Both(a, b, c, colour, colour, colour, Color.white); }

            // A quad a-b-c-d in the ring's colour times the tint, both sides.
            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color t)
            {
                Both(a, b, c, RingUv, RingUv, RingUv, t);
                Both(a, c, d, RingUv, RingUv, RingUv, t);
            }

            internal Mesh Finish(string name)
            {
                var vs = new Vector3[count]; var uvs = new Vector2[count]; var cs = new Color[count]; var tris = new int[count];
                for (int i = 0; i < count; i++) { vs[i] = v[i]; uvs[i] = uv[i]; cs[i] = tint[i]; tris[i] = i; }
                var mesh = new Mesh { name = name };
                mesh.vertices = vs;
                mesh.uv = uvs;
                mesh.colors = cs;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // The clock's face, built anew without its housing and glass (the Clock mesh holds all
        // three; game 1.0, measured in Clock's own space): an eight-sided plate in the face's plain
        // dark colour (the housing's too) and eight hour marks in its light colour (both from Trabbi_Julia2), in the
        // plane the hands turn in, around the hands' pivot. The marks are flat strips here (wedges
        // in the game).
        static Mesh ClockFace()
        {
            Vector3 pivot = new Vector3(0.00007f, 0.03903f, -0.01699f);
            Vector3 n = new Vector3(0f, 1.361f, 0.442f).normalized;   // clockHolder's up: the hands' axis, towards the driver
            Vector3 across = Vector3.right, up = Vector3.Cross(n, across);
            var parts = new MeshParts();
            Vector2 plate = new Vector2(0.796f, 0.9435f), mark = new Vector2(0.556f, 0.9425f);
            // The plate reaches past the recessed face (the marks run on under the housing's lip
            // there) and is symmetric about the marks' middle, 0.0015 below the pivot: its upper
            // half mirrored. In the game the face widens towards the bottom.
            const float Mid = -0.0015f;
            float[] edge = { -0.07f, 2 * Mid - 0.062f, 0.07f, 2 * Mid - 0.062f, 0.095f, 2 * Mid - 0.03f, 0.095f, 0.03f, 0.07f, 0.062f, -0.07f, 0.062f, -0.095f, 0.03f, -0.095f, 2 * Mid - 0.03f };
            Vector3 middle = pivot + Mid * up;
            for (int k = 0; k < 8; k++)
            {
                int m = (k + 1) % 8;
                parts.Both(middle, pivot + edge[2 * k] * across + edge[2 * k + 1] * up, pivot + edge[2 * m] * across + edge[2 * m + 1] * up, plate);
            }
            // Inner and outer end of each mark. The lower diagonal ones are the upper ones mirrored
            // like the plate (in the game they sit 0.0065 further out).
            float[] marks = { -0.0004f, -0.0256f, -0.0004f, -0.0582f, -0.0468f, -0.0014f, -0.0794f, -0.0014f, 0.0461f, -0.0014f, 0.0788f, -0.0014f,
                -0.0004f, 0.0225f, -0.0004f, 0.0552f, 0.054f, 2 * Mid - 0.0273f, 0.0771f, 2 * Mid - 0.0504f, -0.0543f, 2 * Mid - 0.0273f, -0.0774f, 2 * Mid - 0.0504f,
                -0.0543f, 0.0273f, -0.0774f, 0.0504f, 0.054f, 0.0273f, 0.0771f, 0.0504f };
            const float Half = 0.00125f, Lift = 0.0015f;
            for (int k = 0; k < marks.Length; k += 4)
            {
                var from = new Vector2(marks[k], marks[k + 1]); var to = new Vector2(marks[k + 2], marks[k + 3]);
                Vector2 side = new Vector2(-(to - from).y, (to - from).x).normalized * Half;
                Vector3 lift = pivot + Lift * n;
                Vector3 a = lift + (from.x - side.x) * across + (from.y - side.y) * up, b = lift + (from.x + side.x) * across + (from.y + side.y) * up;
                Vector3 c = lift + (to.x + side.x) * across + (to.y + side.y) * up, d = lift + (to.x - side.x) * across + (to.y - side.y) * up;
                parts.Both(a, b, c, mark);
                parts.Both(a, c, d, mark);
            }
            return parts.Finish("NorasJalopyMods.ClockFace");
        }

        // The ring's plain colour in Trabbi_Julia2 (211/203/181), and the tints for its two parts:
        // with the material's colour 0.47 and Light 2 they give the shades the lit speedometer
        // ring shows in the cockpit at noon, 93/76/64 on its inner slope and 137/106/80 on its front.
        static readonly Vector2 RingUv = new Vector2(0.677f, 0.94f);
        static readonly Color RingInner = new Color(0.468f, 0.397f, 0.375f, 1f);
        static readonly Color RingOuter = new Color(0.689f, 0.554f, 0.469f, 1f);

        static readonly DialShape SpeedDial = new DialShape
        {
            Centre = new Vector2(0.00386f, -0.00333f), FaceX = 0.00277f, Radius = 0.1615f,
            RingIn = 0.1764f, RingOut = 0.2056f,
            FaceUv = new Vector2(0.75583f, 0.52287f), UvPerUnit = new Vector2(1.10481f, 1.09357f),
        };

        static readonly DialShape FuelDial = new DialShape
        {
            Centre = new Vector2(-0.00665f, -0.0013f), FaceX = 0.01806f, Radius = 0.11601f,
            RingIn = 0.1268f, RingOut = 0.1477f,
            FaceUv = new Vector2(0.14912f, 0.59899f), UvPerUnit = new Vector2(0.87125f, 0.8802f),
        };

        readonly List<Mesh> meshes = new List<Mesh>();

        // The digital dash's face and grey ring, built anew without the black housing around them
        // (game 1.0, measured in Cube_1476's own space, where y points towards the driver): a
        // round dark face and the grey ring around it, flat in the face's plane (in the game it
        // rises towards the driver; inner slope and top in the dials' two ring shades), as a regular 20-sided shape (the game's is a hand-made
        // 16-sided one). Colours from Trabbi_Julia2.
        static Mesh DashFace()
        {
            var centre = new Vector3(-0.66484f, -1.01663f, -0.41324f);
            const int Sides = 20;
            const float FaceR = 0.0462f, FaceY = 0.0065f, TopR = 0.0503f, OutR = 0.0526f;
            Vector2 face = new Vector2(0.6307f, 0.6857f);
            var parts = new MeshParts();
            Vector3 middle = centre + new Vector3(0f, FaceY, 0f);
            for (int k = 0; k < Sides; k++)
            {
                int n = (k + 1) % Sides;
                Vector3 inK = Round(centre, FaceR, FaceY, k, Sides), inN = Round(centre, FaceR, FaceY, n, Sides);
                Vector3 topK = Round(centre, TopR, FaceY, k, Sides), topN = Round(centre, TopR, FaceY, n, Sides);
                Vector3 outK = Round(centre, OutR, FaceY, k, Sides), outN = Round(centre, OutR, FaceY, n, Sides);
                parts.Both(middle, inK, inN, face);
                parts.Quad(inK, topK, topN, inN, RingInner);
                parts.Quad(topK, outK, outN, topN, RingOuter);
            }
            return parts.Finish("NorasJalopyMods.DashFace");
        }

        // Point k of a regular shape of the given sides and radius around centre, in the x-z plane at height y.
        static Vector3 Round(Vector3 centre, float r, float y, int k, int sides)
        {
            float a = k * 2f * Mathf.PI / sides;
            return centre + new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
        }

        // A rebuilt dial in the copy of the needle's parent (Frame), around the needle's pivot.
        void AddDial(Element e, Transform needle, DialShape shape, Material material)
        {
            AddMesh(e, needle.parent, shape.Build(needle.localPosition), material);
        }

        // A mesh of the HUD's own in the copy of an original transform, in that transform's space.
        void AddMesh(Element e, Transform original, Mesh mesh, Material material)
        {
            meshes.Add(mesh);
            Transform parent;
            if (!e.Made.TryGetValue(original, out parent)) { return; }
            var go = new GameObject(mesh.name);
            go.transform.parent = parent;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            ((MeshFilter)go.AddComponent(typeof(MeshFilter))).sharedMesh = mesh;
            var r = (MeshRenderer)go.AddComponent(typeof(MeshRenderer));
            r.castShadows = false;
            r.receiveShadows = false;
            r.sharedMaterial = OwnMaterial(material);
            e.Own.Add(r);
        }

        // The HUD's own copy of each material, drawn after everything else.
        // Opaque ones are drawn without the scene's lights (Unlit): the colour is the texture
        // times the material's colour times Light, the same however the car stands to the sun, as
        // under a midday sun straight onto the faces, without shade. Transparent ones keep their
        // own shader.
        Material MaterialCopy(Material original)
        {
            if (original == null) { return null; }
            Material copy;
            if (!copies.TryGetValue(original, out copy))
            {
                copy = new Material(original);
                copy.renderQueue = CopyQueue + 1 + (original.renderQueue >= 3000 ? 1 : 0);
                if (original.renderQueue < 3000 && UnlitShader() != null)
                {
                    copy.shader = unlit;
                    copy.SetColor("_Light", new Color(Light * 0.5f, Light * 0.5f, Light * 0.5f, 1f));
                }
                copies[original] = copy;
            }
            return copy;
        }

        // Brightness of the unlit copies (1: texture times colour). 2 is what the game's diffuse
        // lighting gives a face the sun shines on straight (Unity 4 lights with twice the light's
        // colour): the Trabbi material's colour 0.47 makes the grey rings (texture 211/203/181)
        // light grey and leaves the dial faces dark, as the texture has them (53/50/66, white scale
        // and numbers). Debug console "hud light".
        internal static float Light = 2f;

        static Shader unlit;
        static bool unlitFailed;

        static Shader UnlitShader()
        {
            if (unlit != null || unlitFailed) { return unlit; }
            try
            {
                var m = new Material("Shader \"Hidden/NorasJalopyMods/HudUnlit\" { Properties { _Color (\"Color\", Color) = (1,1,1,1) _MainTex (\"Texture\", 2D) = \"white\" {} _Light (\"Light\", Color) = (0.5,0.5,0.5,1) } SubShader { Pass { Lighting Off SetTexture [_MainTex] { constantColor [_Color] combine texture * constant } SetTexture [_MainTex] { constantColor [_Light] combine previous * constant DOUBLE } } } }");
                unlit = m.shader;
            }
            catch (System.Exception ex) { unlitFailed = true; Log(Level.Warn, "Camera views instruments: no unlit shader, the copies keep the game's (" + ex.Message + ")"); }
            return unlit;
        }

        // The material of the HUD's own meshes: unlit like MaterialCopy, the texture colour also
        // times the vertex colour (MeshParts' tint: the ring's two shades, white elsewhere).
        Material OwnMaterial(Material original)
        {
            Material copy;
            if (ownCopies.TryGetValue(original, out copy)) { return copy; }
            if (TintShader() == null) { copy = MaterialCopy(original); }
            else
            {
                copy = new Material(original);
                copy.renderQueue = CopyQueue + 1;
                copy.shader = tinted;
                copy.SetColor("_Light", new Color(Light * 0.5f, Light * 0.5f, Light * 0.5f, 1f));
            }
            ownCopies[original] = copy;
            return copy;
        }

        readonly Dictionary<Material, Material> ownCopies = new Dictionary<Material, Material>();
        static Shader tinted;
        static bool tintedFailed;

        static Shader TintShader()
        {
            if (tinted != null || tintedFailed) { return tinted; }
            try
            {
                var m = new Material("Shader \"Hidden/NorasJalopyMods/HudUnlitTinted\" { Properties { _Color (\"Color\", Color) = (1,1,1,1) _MainTex (\"Texture\", 2D) = \"white\" {} _Light (\"Light\", Color) = (0.5,0.5,0.5,1) } SubShader { Pass { Lighting Off BindChannels { Bind \"Vertex\", vertex Bind \"Color\", color Bind \"texcoord\", texcoord } SetTexture [_MainTex] { constantColor [_Color] combine texture * constant } SetTexture [_MainTex] { constantColor [_Light] combine previous * constant DOUBLE } SetTexture [_MainTex] { combine previous * primary } } } }");
                tinted = m.shader;
            }
            catch (System.Exception ex) { tintedFailed = true; Log(Level.Warn, "Camera views instruments: no tinted shader, the rings are one colour (" + ex.Message + ")"); }
            return tinted;
        }

        // The brightness changed (debug console): every unlit copy anew.
        internal static void ApplyLight()
        {
            if (Current == null) { return; }
            foreach (Material m in Current.copies.Values)
            {
                if (m != null && m.shader == unlit) { m.SetColor("_Light", new Color(Light * 0.5f, Light * 0.5f, Light * 0.5f, 1f)); }
            }
            foreach (Material m in Current.ownCopies.Values)
            {
                if (m != null && m.shader == tinted) { m.SetColor("_Light", new Color(Light * 0.5f, Light * 0.5f, Light * 0.5f, 1f)); }
            }
        }

        // Once per frame, after the game's scripts (ThirdPersonCamera.LateUpdate): outside, each
        // element is shown while its original is drawn, its copies with the originals' poses,
        // states and materials; in the seat view, or with the mod off, nothing is drawn. Nothing is
        // switched on or off in OnPreCull: a renderer switched on there was not drawn in that
        // frame, under the flattening scale not at all in the view behind the car, and the HUD's
        // own meshes stayed away afterwards in the other view too.
        internal void Refresh(bool outside)
        {
            if (car == null) { return; }
            foreach (Element e in elements)
            {
                bool active = false;
                foreach (Pair p in e.Pairs) { if (p.Original != null && p.OriginalRenderer != null && p.OriginalRenderer.enabled && p.Original.gameObject.activeInHierarchy) { active = true; break; } }
                e.Shown = outside && active;
                if (e.Shown) { Sync(e); }
                else { foreach (Pair p in e.Pairs) { if (p.CopyRenderer != null && p.CopyRenderer.enabled) { p.CopyRenderer.enabled = false; } } }
                foreach (Renderer r in e.Own) { if (r != null && r.enabled != e.Shown) { r.enabled = e.Shown; } }
            }
        }

        // Before the outside view renders (OnPreCull): every shown element in its place in front
        // of the camera.
        internal void Show(Camera cam)
        {
            if (car == null) { return; }
            Transform t = cam.transform;
            foreach (Element e in elements)
            {
                if (!e.Shown) { continue; }
                Tune tune = Tunes[e.Name];
                Vector3 pos = tune.Pos;
                Vector3 tilt = tune.Tilt;
                // The driver's view of the element turned parallel to the screen, like a HUD
                // element, wherever it stands on it, then the tilt (roll about the camera's forward,
                // pitch about its right, yaw about its up). Pressed flat along the camera's forward,
                // the copy shows as a picture parallel to the screen: a solid copy off the screen's
                // middle would show its sides in the perspective.
                e.Screen.position = t.position + t.rotation * pos;
                e.Screen.rotation = t.rotation;
                e.Screen.localScale = new Vector3(1f, 1f, Mathf.Max(Flat, 1e-4f));
                Quaternion turn = Quaternion.Euler(tilt.y, tilt.z, tilt.x) * Quaternion.Inverse(car.rotation * e.View);
                float k = Scale * tune.Size;
                e.Mount.localRotation = turn;
                e.Mount.localScale = Vector3.one * k;
                e.Mount.localPosition = -(turn * (car.TransformPoint(e.Anchor) * k));
                if (e.DeepScreen != null)
                {
                    e.DeepScreen.position = e.Screen.position;
                    e.DeepScreen.rotation = t.rotation;
                    e.DeepScreen.localScale = new Vector3(1f, 1f, Mathf.Max(RollsFlat, 1e-4f));
                    e.DeepMount.localRotation = turn;
                    e.DeepMount.localScale = e.Mount.localScale;
                    e.DeepMount.localPosition = e.Mount.localPosition;
                }
                // The game's parts in front of the own faces: from their synced pose, scaled towards
                // the camera by the ratio that brings them Push nearer. Moved along the line of sight
                // and shrunk by the same ratio, every point of the part stays where it was on the
                // screen (a scaling about the camera's position); only its depth changes. Worked out
                // in the parent's space, where the part's own position is small: far out on a route
                // the world coordinates are large and keep only about half a thousandth of a unit,
                // which made the parts shiver against their faces when set in world space. The
                // camera's position enters only with the factor 1 - ratio (below 1 %).
                foreach (Pair p in e.Pulled)
                {
                    if (p.Original == null) { continue; }
                    Transform parent = p.Copy.parent;
                    Vector3 local = p.Original.localPosition;
                    p.Copy.localPosition = local;
                    p.Copy.localScale = p.Original.localScale;
                    float z = Vector3.Dot(p.Copy.position - t.position, t.forward);
                    if (z <= 2f * Push || parent == null) { continue; }
                    float ratio = (z - Push) / z;
                    Vector3 eye = parent.InverseTransformPoint(t.position);
                    // The shift along the screen as a vector in the parent's space (rotation and scale,
                    // no translation, so no large numbers).
                    Vector3 shift = parent.worldToLocalMatrix.MultiplyVector(t.right * tune.Parts.x + t.up * tune.Parts.y);
                    p.Copy.localPosition = local * ratio + eye * (1f - ratio) + shift;
                    p.Copy.localScale = p.Original.localScale * ratio;
                }
            }
        }

        // Every copy takes its original's local pose, active state, and materials.
        void Sync(Element e)
        {
            foreach (Pair p in e.Pairs)
            {
                if (p.Original == null) { continue; }
                p.Copy.localPosition = p.Original.localPosition;
                p.Copy.localRotation = p.Original.localRotation;
                p.Copy.localScale = p.Original.localScale;
                bool on = p.Original.gameObject.activeSelf;
                if (p.Copy.gameObject.activeSelf != on) { p.Copy.gameObject.SetActive(on); }
                if (p.CopyRenderer == null) { continue; }
                p.CopyRenderer.enabled = p.OriginalRenderer.enabled;
                Material[] o = p.OriginalRenderer.sharedMaterials;
                Material[] c = p.CopyRenderer.sharedMaterials;
                bool changed = o.Length != c.Length;
                for (int i = 0; !changed && i < o.Length; i++) { changed = MaterialCopy(o[i]) != c[i]; }
                if (changed)
                {
                    var m = new Material[o.Length];
                    for (int i = 0; i < o.Length; i++) { m[i] = MaterialCopy(o[i]); }
                    p.CopyRenderer.sharedMaterials = m;
                    c = m;
                }
                for (int i = 0; i < o.Length && i < c.Length; i++)
                {
                    if (o[i] != null && c[i] != null && o[i].HasProperty("_Color")) { c[i].color = o[i].color; }
                }
            }
        }

        // An element's place, tilt and size, or every element's when none is named (debug console
        // "hud pos").
        internal static string Positions(string only)
        {
            var sb = new System.Text.StringBuilder();
            foreach (string n in Names)
            {
                if (only != null && n != only) { continue; }
                Tune tune = Tunes[n];
                Vector3 p = tune.Pos, r = tune.Tilt;
                if (sb.Length > 0) { sb.Append("\n"); }
                sb.Append(n).Append(": x = ").Append(F(p.x)).Append("; y = ").Append(F(p.y)).Append("; z = ").Append(F(p.z))
                  .Append(" | roll = ").Append(F(r.x)).Append("; pitch = ").Append(F(r.y)).Append("; yaw = ").Append(F(r.z))
                  .Append(" | size = ").Append(F(tune.Size)).Append(" | parts = ").Append(F(tune.Parts.x)).Append(" ").Append(F(tune.Parts.y));
            }
            return sb.ToString();
        }

        static string F(float v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }

        // Out of the seat view and every other state than an outside view.
        internal void Hide() { Refresh(false); }

        // Debug console "hud state": per element whether it is shown, its renderers, and where it stands.
        internal static string State()
        {
            if (Current == null) { return "hud: not built"; }
            var sb = new System.Text.StringBuilder("hud");
            foreach (Element e in Current.elements)
            {
                int on = 0, all = 0;
                foreach (Pair p in e.Pairs) { if (p.CopyRenderer != null) { all++; if (p.CopyRenderer.enabled && p.Copy.gameObject.activeInHierarchy) { on++; } } }
                int own = 0;
                foreach (Renderer r in e.Own) { if (r != null && r.enabled && r.gameObject.activeInHierarchy) { own++; } }
                sb.Append("\n").Append(e.Name).Append(": shown ").Append(e.Shown).Append(", copies ").Append(on).Append("/").Append(all)
                  .Append(", own ").Append(own).Append("/").Append(e.Own.Count)
                  .Append(", screen ").Append(e.Screen != null ? e.Screen.position.ToString("F2") + " active " + e.Screen.gameObject.activeInHierarchy : "-");
            }
            Camera c = Camera.main;
            if (c != null) { sb.Append("\ncamera ").Append(c.transform.position.ToString("F2")); }
            return sb.ToString();
        }

        internal void Destroy()
        {
            foreach (Element e in elements)
            {
                if (e.Screen != null) { Object.Destroy(e.Screen.gameObject); }
                if (e.DeepScreen != null) { Object.Destroy(e.DeepScreen.gameObject); }
            }
            elements.Clear();
            foreach (Material m in ownCopies.Values) { if (!copies.ContainsValue(m)) { Object.Destroy(m); } }
            ownCopies.Clear();
            foreach (Material m in copies.Values) { Object.Destroy(m); }
            copies.Clear();
            foreach (Mesh m in meshes) { Object.Destroy(m); }
            meshes.Clear();
        }
    }
}
