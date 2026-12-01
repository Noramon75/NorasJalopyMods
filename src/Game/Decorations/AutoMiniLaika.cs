using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Mini Laika (docs/game/decorations.md): a miniature of the standard Laika hangs on a string
    // from the rear-view mirror whenever the mod assembly runs; it has no switch of its own. It is
    // built at runtime from the game's own meshes and the Snap ITC font, so no model or image
    // ships with the mods. The sticker on both doors reads "Powered By" / "Nora's Mods", plus
    // "Cheater Edition" while the app reports an active cheat (CheatsActive in mods.ini).
    public static class AutoMiniLaika
    {
        const string GameScene = "Scn2_CheckpointBravo";
        public const string ObjectName = "NorasJalopyMods.MiniLaika";

        // Called from SceneStart.Attach (start of RouteGenerator.Start), so no patch site of its own.
        public static void Attach(RouteGenerator rg)
        {
            try
            {
                if (rg == null || Application.loadedLevelName != GameScene) { return; }
                if (rg.GetComponent(typeof(MiniLaikaBuilder)) != null) { return; }
                // Reset leaves the patched DLL installed with every mod off; nothing shows then.
                if (!Settings.On(ModKeys.AnyModActive)) { Report(Level.Info, "not shown, no mod is on"); return; }
                rg.gameObject.AddComponent(typeof(MiniLaikaBuilder));
            }
            catch (Exception e) { Log(Level.Error, "mini laika: attach failed: " + e.Message); }
        }

        // A line of the Mini Laika at the given level (ModLog).
        internal static void Report(Level level, string text)
        {
            Log(level, "Mini Laika: " + text);
        }
    }

    // On the RouteGenerator object: builds the Mini Laika once the car exists. The car's parts are
    // loaded by the game's start coroutines, so the first try waits a few seconds and failed tries
    // repeat for about a minute.
    public class MiniLaikaBuilder : MonoBehaviour
    {
        const float FirstTry = 3f;
        const float Interval = 2f;
        const int MaxTries = 30;
        float next;
        int tries;

        void Start() { next = Time.time + FirstTry; }

        void Update()
        {
            if (Time.time < next) { return; }
            next = Time.time + Interval;
            tries++;
            bool done;
            try { done = MiniLaikaModel.TryBuild(tries >= MaxTries); }
            catch (Exception e) { Log(Level.Error, "mini laika: build failed: " + e); done = true; }
            if (done || tries >= MaxTries) { Destroy(this); }
        }
    }

    static class MiniLaikaModel
    {
        // Sizes in game units (about 2.5 per metre): the miniature is about 10 cm long and hangs on
        // a string of about 5 cm.
        const float ModelLength = 0.25f;
        const float StringLength = 0.12f;
        const float StringThickness = 0.004f;

        // Sticker on the doors, as fractions of the car's length (front to back) and height: the
        // oval spans about from wheel arch to wheel arch, below the windows, its centre slightly
        // ahead of the car's middle (where the wheel base is centred).
        const float OvalWidth = 0.44f;
        const float OvalHeight = 0.40f;   // from just above the sills to just below the windows
        const float OvalCentreAhead = 0.04f;
        const float OvalCentreUp = 0.42f;
        const float RimWidth = 0.09f;
        // Gaps in game units: sticker group outside the doors, cream oval in front of the rim, print
        // in front of the group. The depth buffer gets coarser with the square of the distance; gaps
        // under 0.2 mm let door, rim, and oval fight (z-fighting) when seen from a few units away.
        // These stay under 3 mm on the 10 cm miniature.
        const float StickerGap = 0.003f;
        const float OvalGap = 0.0015f;
        const float PrintGap = 0.004f;
        // "Nora's Mods" takes at most this share of the oval's width and height, so the lines above
        // and below keep room; they are as large as fits there, at most as large as the main line.
        const float MainWidthShare = 0.66f;
        const float MainHeightShare = 0.30f;
        const float LineGap = 0.08f;
        const int FontSize = 64;

        // Default colours of game 1.0 (scene materials Trabbi_CustomPaint*): body, roof. The windows
        // are transparent in the game (TestMat_Glass_Diamond, Alpha-Glossy); at this size that
        // reads as an empty frame, so they are an opaque dark grey-blue.
        static readonly Color BodyColor = new Color(0.404f, 0.427f, 0.365f);
        static readonly Color RoofColor = new Color(0.588f, 0.588f, 0.523f);
        static readonly Color GlassColor = new Color(0.17f, 0.22f, 0.26f);
        static readonly Color GlassSpec = new Color(0.73f, 0.76f, 0.794f);
        static readonly Color StringColor = new Color(0.88f, 0.86f, 0.80f);
        static readonly Color CreamColor = new Color(240f / 255f, 228f / 255f, 178f / 255f);
        static readonly Color RimColor = new Color(120f / 255f, 116f / 255f, 104f / 255f);
        static readonly Color BlackText = new Color(0f, 0f, 0f);
        static readonly Color BlueText = new Color(60f / 255f, 70f / 255f, 200f / 255f);
        static readonly Color RedText = new Color(215f / 255f, 30f / 255f, 35f / 255f);

        // Parts of the car object that are not part of the standard Laika's look: dirt and damage
        // overlays, rain, the uncle, engine bay parts, installed extras (roof rack, bull bar, mud
        // guards, side packs, tool rack, lights), item containers and slots, papers, jacks, the
        // shadow projector. Loose items (ObjectPickup, the tyres too; see AddRoadTyres) and inactive objects are left out as well.
        static readonly string[] SkipNames =
        {
            "Dirt", "Damage", "damage", "rainwater", "RainWater", "DashboardDamageTracker", "UpgradeHolders",
            "EngineHolders", "FoodBasketContainer", "SuitcaseContainer", "SuitcaseHolder", "SleepingBagContainer",
            "FuelLid_DropOff", "Wheel_Colliders", "UncleCarTransform", "ToolRackHolder", "Wallet", "WalletLoc",
            "PassportLoc", "Boot_Slots", "backseatJunk", "CarJack", "CarShadow",
        };

        struct Part
        {
            public Mesh Mesh;
            public Material[] Materials;
            public Matrix4x4 Pose;  // in car space (see CarSpace)
            public bool Roof;
            public bool Door;
            public bool Keep;   // own materials as they are (the road tyre's rubber and compound)
            public int Lamp;    // 0 none, 1 front left, 2 front right, 3 rear (see MiniLaikaLamps)
        }

        // True when built or when there is nothing to retry for; false to try again later.
        public static bool TryBuild(bool last)
        {
            if (GameObject.Find(AutoMiniLaika.ObjectName) != null) { return true; }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { if (last) { Log(Level.Warn, "mini laika: no car found"); } return false; }
            Transform mirror = FindMirror(car.transform);
            if (mirror == null) { if (last) { Log(Level.Warn, "mini laika: no rear-view mirror found"); } return false; }

            // The miniature is the standard Laika of the part table, whatever the player's car
            // looks like; the car only gives the mirror it hangs from and its motion.
            List<Part> parts = StandardParts();
            if (parts.Count == 0) { if (last) { Log(Level.Warn, "mini laika: no car parts found"); } return false; }

            Build(car, car.transform, mirror, parts);
            return true;
        }

        // The parts of AutoMiniLaikaParts with their meshes and materials, found by name among the
        // loaded assets (the meshes by name and vertex count, as several share a name). A part whose
        // mesh is not loaded is left out; a missing material falls back as an unknown one does.
        static List<Part> StandardParts()
        {
            var meshes = new Dictionary<string, List<Mesh>>();
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Mesh)))
            {
                Mesh mesh = (Mesh)o;
                string key = mesh.name + "/" + mesh.vertexCount;
                List<Mesh> list;
                if (!meshes.TryGetValue(key, out list)) { list = new List<Mesh>(); meshes[key] = list; }
                list.Add(mesh);
            }
            var materials = new Dictionary<string, Material>();
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Material)))
            {
                Material m = (Material)o;
                if (!materials.ContainsKey(m.name)) { materials[m.name] = m; }
            }
            var parts = new List<Part>();
            var missing = new List<string>();
            foreach (AutoMiniLaikaParts.Spec spec in AutoMiniLaikaParts.All)
            {
                // Of the meshes with the part's name and vertex count, the one whose bounds have the
                // part's size (several models share mesh names such as Cube_1169).
                List<Mesh> candidates;
                Mesh mesh = null;
                if (meshes.TryGetValue(spec.Mesh + "/" + spec.Vertices, out candidates))
                {
                    float best = float.MaxValue;
                    foreach (Mesh c in candidates)
                    {
                        float d = (c.bounds.size - spec.Size).sqrMagnitude;
                        if (d < best) { best = d; mesh = c; }
                    }
                    if (best > spec.Size.sqrMagnitude * 1e-4f + 1e-8f) { mesh = null; }
                }
                if (mesh == null) { missing.Add(spec.Mesh); continue; }
                var mats = new Material[spec.Materials.Length];
                for (int i = 0; i < mats.Length; i++) { Material m; materials.TryGetValue(spec.Materials[i], out m); mats[i] = m; }
                parts.Add(new Part { Mesh = mesh, Materials = mats, Pose = spec.Pose, Roof = spec.Roof, Door = spec.Door, Keep = spec.Keep, Lamp = spec.Lamp });
            }
            if (missing.Count > 0) { AutoMiniLaika.Report(Level.Debug, missing.Count + " parts not loaded: " + string.Join(", ", missing.ToArray())); }
            return parts;
        }

        // Debug console (minilaika dump): the parts of the player's car as the Mini Laika collects
        // them, written as C# lines (mesh name, vertex count, material names, flags, car-space pose)
        // plus the car's up and front axes, to take the standard Laika's parts as a fixed table.
        internal static string DumpParts(string path)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { return "no car"; }
            Transform frame = car.transform;
            Transform root = frame.parent != null && frame.parent.parent != null ? frame.parent.parent : frame;
            List<Part> parts = new List<Part>();
            Matrix4x4 toCar = CarSpace(frame);
            Collect(root, toCar, car, parts, false, false);
            CollectRightDoor(car, root, toCar, parts);
            AddRoadTyres(root, toCar, parts);
            Transform mirror = FindMirror(frame);
            Bounds frameBounds = BoundsOf(parts, Quaternion.identity, false);
            Vector3 upLocal = MainAxis(frame.InverseTransformDirection(Vector3.up));
            Vector3 frontPoint = toCar.MultiplyPoint3x4(car.lHLight != null ? car.lHLight.transform.position : (mirror != null ? mirror.position : frame.position));
            Vector3 toFront = frontPoint - frameBounds.center;
            toFront -= Vector3.Dot(toFront, upLocal) * upLocal;
            Vector3 frontLocal = MainAxis(toFront);
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("// up " + V(upLocal, ci) + ", front " + V(frontLocal, ci) + ", " + parts.Count + " parts");
            foreach (Part p in parts)
            {
                var mats = new System.Text.StringBuilder();
                foreach (Material m in p.Materials) { mats.Append(mats.Length == 0 ? "" : ", ").Append('"').Append(m == null ? "" : m.name.Replace(" (Instance)", "")).Append('"'); }
                Matrix4x4 m4 = p.Pose;
                Vector3 size = p.Mesh.bounds.size;
                sb.Append("P(\"").Append(p.Mesh.name).Append("\", ").Append(p.Mesh.vertexCount).Append(", ").Append(size.x.ToString("R", ci)).Append("f, ").Append(size.y.ToString("R", ci)).Append("f, ").Append(size.z.ToString("R", ci)).Append("f, new[] { ").Append(mats).Append(" }, ")
                  .Append(p.Roof ? "true" : "false").Append(", ").Append(p.Door ? "true" : "false").Append(", ").Append(p.Keep ? "true" : "false").Append(", ").Append(p.Lamp);
                for (int r = 0; r < 3; r++) { for (int c = 0; c < 4; c++) { sb.Append(", ").Append(m4[r, c].ToString("R", ci)).Append('f'); } }
                sb.AppendLine("),");
            }
            System.IO.File.WriteAllText(path, sb.ToString());
            return parts.Count + " parts written to " + path;
        }

        static string V(Vector3 v, System.Globalization.CultureInfo ci) => "(" + v.x.ToString("0.###", ci) + ", " + v.y.ToString("0.###", ci) + ", " + v.z.ToString("0.###", ci) + ")";

        // MirrorLogic moves every flap of the car; it sits on a child of the rotating mesh object,
        // which for the rear-view mirror is "RV_Mirror_001".
        static Transform FindMirror(Transform frame)
        {
            foreach (Component c in frame.GetComponentsInChildren(typeof(MirrorLogic), true))
            {
                Transform p = c.transform.parent;
                if (p != null && p.name.StartsWith("RV_Mirror", StringComparison.Ordinal)) { return p; }
            }
            return frame.Find("RV_Mirror_001");
        }

        // Frame's position and rotation without its scale. Frame is scaled by -0.635 on all three
        // axes in the scene (a mirroring), so its own local space holds the car point-mirrored;
        // poses taken in this unscaled space keep the car as it looks, and the rotation-only axes
        // (InverseTransformDirection) match them.
        static Matrix4x4 CarSpace(Transform frame)
        {
            return Matrix4x4.TRS(frame.position, frame.rotation, Vector3.one).inverse;
        }

        // The miniature always has four road tyres, whatever the player has fitted: the tyres are
        // items (ObjectPickup; the start tyres are named "Wheel", fitted ones keep their item name)
        // sitting under the four *_Suspension objects, so they are left out like other items and
        // replaced by a copy of a road tyre (Road_Tyre_1..3 differ only in data): its rim mesh
        // RL_Wheel_041 with the children Rubber, Compound (the tread) and TyreIron_Bolt (the wheel
        // nut), without its Dirt overlay. Its place on each wheel comes from a tyre fitted on the
        // same side, else from where a fitted tyre sits (FittedTyre).
        static readonly string[] RoadTyreNames = { "Road_Tyre_1", "Road_Tyre_2", "Road_Tyre_3" };
        static readonly string[] TyreSkip = { "Dirt", "DamageSprite", "Sprite" };

        static void AddRoadTyres(Transform root, Matrix4x4 toCar, List<Part> parts)
        {
            Transform template = FindRoadTyre();
            if (template == null) { Log(Level.Warn, "mini laika: no road tyre found"); return; }
            // The tyre's renderers relative to its root.
            List<Part> pieces = new List<Part>();
            foreach (Component c in template.GetComponentsInChildren(typeof(MeshFilter), true))
            {
                MeshFilter mf = (MeshFilter)c;
                if (mf.sharedMesh == null || Array.IndexOf(TyreSkip, mf.name) >= 0) { continue; }
                MeshRenderer mr = mf.GetComponent(typeof(MeshRenderer)) as MeshRenderer;
                if (mr == null) { continue; }
                pieces.Add(new Part { Mesh = mf.sharedMesh, Materials = mr.sharedMaterials, Pose = template.worldToLocalMatrix * mf.transform.localToWorldMatrix, Keep = true });
            }
            List<Transform> suspensions = new List<Transform>();
            Dictionary<char, Matrix4x4> relativeBySide = new Dictionary<char, Matrix4x4>();
            foreach (Transform susp in root)
            {
                if (!susp.name.EndsWith("_Suspension", StringComparison.Ordinal)) { continue; }
                suspensions.Add(susp);
                foreach (Transform child in susp)
                {
                    if (child.GetComponent(typeof(ObjectPickup)) == null || child.GetComponent(typeof(MeshFilter)) == null) { continue; }
                    // The fitted tyre's root in suspension space; the template's pieces are given in
                    // the same root space (both are the same tyre model).
                    Matrix4x4 rel = susp.worldToLocalMatrix * child.localToWorldMatrix;
                    if (!relativeBySide.ContainsKey(Side(susp.name))) { relativeBySide[Side(susp.name)] = rel; }
                    break;
                }
            }
            foreach (Transform susp in suspensions)
            {
                Matrix4x4 rel;
                if (!relativeBySide.TryGetValue(Side(susp.name), out rel))
                {
                    rel = FittedTyre(Side(susp.name));
                    AutoMiniLaika.Report(Level.Debug, "no tyre fitted on the " + Side(susp.name) + " side, standard place on " + susp.name);
                }
                Matrix4x4 at = toCar * susp.localToWorldMatrix * rel;
                foreach (Part piece in pieces)
                {
                    parts.Add(new Part { Mesh = piece.Mesh, Materials = piece.Materials, Pose = at * piece.Pose, Keep = true });
                }
            }
            AutoMiniLaika.Report(Level.Debug, suspensions.Count + " road tyres from " + template.name + " (" + pieces.Count + " pieces each)");
        }

        // Where a fitted tyre sits on its suspension in game 1.0 (measured on the player's car): at
        // the suspension's origin (within 3 cm), scaled down to the car's size, the right-hand tyres
        // turned half round so their face points outwards. Used for a side without a fitted tyre,
        // as at the start of a new game before the tutorial fits them; without the scale the copies
        // were six times too large and turned wrong.
        static readonly Vector3 TyreScale = new Vector3(0.1606f, 0.1606f, 0.1405f);

        static Matrix4x4 FittedTyre(char side)
        {
            Quaternion turn = side == 'R' ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            return Matrix4x4.TRS(Vector3.zero, turn, TyreScale);
        }

        // A road tyre object (scene instance or prefab); all three hardnesses share the meshes.
        static Transform FindRoadTyre()
        {
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(GameObject)))
            {
                GameObject go = (GameObject)o;
                if (Array.IndexOf(RoadTyreNames, go.name) >= 0 && go.GetComponent(typeof(MeshFilter)) != null) { return go.transform; }
            }
            return null;
        }

        // "L" or "R" from FrontL_Suspension and the like.
        static char Side(string name)
        {
            int i = name.IndexOf("_Suspension", StringComparison.Ordinal);
            return i > 0 ? name[i - 1] : '?';
        }

        static bool Skip(string name)
        {
            if (name.StartsWith("Laika_Driver", StringComparison.Ordinal)) { return true; }
            return Array.IndexOf(SkipNames, name) >= 0;
        }

        // includeInactive: for the loose right door, whose door script child stays inactive until
        // the door is fitted.
        static void Collect(Transform t, Matrix4x4 toFrame, CarLogic car, List<Part> parts, bool includeInactive, bool isRoot)
        {
            GameObject go = t.gameObject;
            if (Skip(go.name) || (!includeInactive && !go.activeSelf)) { return; }
            if (!isRoot && go.GetComponent(typeof(ObjectPickup)) != null) { return; }
            MeshFilter mf = go.GetComponent(typeof(MeshFilter)) as MeshFilter;
            MeshRenderer mr = go.GetComponent(typeof(MeshRenderer)) as MeshRenderer;
            if (mf != null && mr != null && mf.sharedMesh != null && (mr.enabled || includeInactive))
            {
                parts.Add(new Part
                {
                    Mesh = mf.sharedMesh,
                    Materials = mr.sharedMaterials,
                    Pose = toFrame * t.localToWorldMatrix,
                    Roof = car.roof == go,
                    Door = IsDoor(car, go),
                    Lamp = go == car.frontLHeadlight ? 1 : go == car.frontRHeadlight ? 2 : go == car.rearLHeadlight || go == car.rearRHeadlight ? 3 : 0,
                });
            }
            foreach (Transform child in t) { Collect(child, toFrame, car, parts, includeInactive, false); }
        }

        // The door scripts sit on a child of the painted door mesh.
        static bool IsDoor(CarLogic car, GameObject go)
        {
            return (car.leftDoor != null && car.leftDoor.transform.parent == go.transform)
                || (car.rightDoor != null && car.rightDoor.transform.parent == go.transform);
        }

        // The right door ("R_Door") is a loose item until the player fits it; then the game moves
        // it under Frame/DoorHolder (CarLogic.rightDoorHolder) with a zero local pose. The standard
        // Laika has it, so an unfitted door is cloned at the pose it gets when fitted.
        static void CollectRightDoor(CarLogic car, Transform root, Matrix4x4 toCar, List<Part> parts)
        {
            if (car.rightDoor == null || car.rightDoorHolder == null) { return; }
            Transform door = car.rightDoor.transform.parent;
            if (door == null || IsUnder(door, root)) { return; }
            Matrix4x4 fitted = toCar * car.rightDoorHolder.transform.localToWorldMatrix
                * Matrix4x4.Scale(door.localScale) * door.worldToLocalMatrix;
            Collect(door, fitted, car, parts, true, true);
        }

        static bool IsUnder(Transform t, Transform root)
        {
            for (Transform p = t; p != null; p = p.parent) { if (p == root) { return true; } }
            return false;
        }

        static void Build(CarLogic car, Transform frame, Transform mirror, List<Part> parts)
        {
            List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
            int layer = mirror.gameObject.layer;

            // The car's own axes in car space, measured with the part table (DumpParts: up is the
            // axis nearest to world up, the front the horizontal axis towards a headlight).
            Quaternion basis = Quaternion.LookRotation(AutoMiniLaikaParts.Front, AutoMiniLaikaParts.Up);
            Quaternion toBasis = Quaternion.Inverse(basis);

            // Bounds in the car's axes: x = right, y = up, z = front.
            Bounds car3 = BoundsOf(parts, toBasis, false);
            float length = Mathf.Max(car3.size.z, 0.01f);
            float height = Mathf.Max(car3.size.y, 0.01f);
            float scale = ModelLength / length;

            // The Mini Laika's own space: y up, x along the miniature from back to front (the
            // car's right as seen from the driver's seat), so the driver sees its right side.
            Quaternion modelRot = Quaternion.LookRotation(Vector3.right, Vector3.up);
            Vector3 top = new Vector3(car3.center.x, car3.max.y, car3.center.z);
            Vector3 bodyPos = new Vector3(0f, -StringLength, 0f) - modelRot * (top * scale);

            GameObject rootObject = new GameObject(AutoMiniLaika.ObjectName);
            rootObject.layer = layer;
            GameObject body = Child(rootObject.transform, "Model", layer);
            body.transform.localPosition = bodyPos;
            body.transform.localRotation = modelRot * toBasis;
            body.transform.localScale = Vector3.one * scale;

            Materials mats = new Materials(parts, owned);
            List<Renderer> lampRenderers = new List<Renderer>();
            List<int> lampKinds = new List<int>();
            foreach (Part part in parts)
            {
                GameObject go = Child(body.transform, part.Mesh.name, layer);
                SetPose(go.transform, part.Pose);
                MeshFilter mf = go.AddComponent(typeof(MeshFilter)) as MeshFilter;
                mf.sharedMesh = part.Mesh;
                MeshRenderer mr = go.AddComponent(typeof(MeshRenderer)) as MeshRenderer;
                Material[] m = new Material[part.Materials.Length];
                for (int i = 0; i < m.Length; i++) { m[i] = part.Keep ? part.Materials[i] : mats.Map(part.Materials[i], part.Roof); }
                mr.sharedMaterials = m;
                mr.castShadows = false;
                mr.receiveShadows = false;
                if (part.Lamp != 0) { lampRenderers.Add(mr); lampKinds.Add(part.Lamp); }
            }
            AutoMiniLaika.Report(Level.Debug, parts.Count + " parts cloned, scale " + scale.ToString("0.0000") + ", length " + length.ToString("0.00") + " units");
            AutoMiniLaika.Report(Level.Debug, "body shader " + mats.ShaderName + (mats.Replaced > 0 ? ", " + mats.Replaced + " other materials replaced" : ""));

            // String from the mirror down to the roof.
            GameObject str = Child(rootObject.transform, "String", layer);
            // The anchor is the lowest point of the tilted mirror's bounds; the string reaches up from
            // there to the bounds' centre, into the mirror, so no gap shows above it.
            // Only a third of that: the part above the pivot swings with the string and poked out
            // through the mirror's glass at the full height.
            float lift = MirrorLift(mirror) * 0.35f;
            str.transform.localPosition = new Vector3(0f, (lift - StringLength) / 2f, 0f);
            AddMesh(str, Box(new Vector3(StringThickness, StringLength + lift, StringThickness)), mats.Opaque(StringColor, Color.black, 0.05f), owned);

            // Sticker: in the Mini Laika's space a car-basis point q maps to (q.z, q.y, -q.x) * scale
            // + bodyPos. The driver's side (car right) faces -z.
            Bounds doors = BoundsOf(parts, toBasis, true);
            if (doors.size == Vector3.zero) { doors = car3; }
            float cx = (car3.center.z + OvalCentreAhead * length - top.z) * scale;
            float cy = -StringLength + (car3.min.y + OvalCentreUp * height - top.y) * scale;
            float a = OvalWidth * length * scale / 2f;
            float b = OvalHeight * height * scale / 2f;
            float rightSide = -(doors.max.x - top.x) * scale;
            float leftSide = -(doors.min.x - top.x) * scale;
            Sticker sticker = new Sticker(a, b, mats, owned);
            sticker.Place(rootObject.transform, new Vector3(cx, cy, rightSide - StickerGap), Quaternion.identity, layer);
            sticker.Place(rootObject.transform, new Vector3(cx, cy, leftSide + StickerGap), Quaternion.Euler(0f, 180f, 0f), layer);

            MiniLaikaSwing swing = rootObject.AddComponent(typeof(MiniLaikaSwing)) as MiniLaikaSwing;
            swing.Owned = owned;
            swing.Car = frame;
            swing.Basis = basis;
            swing.Mirror = mirror;
            swing.Anchor = MirrorBottom(mirror);
            if (lampRenderers.Count > 0)
            {
                MiniLaikaLamps lamps = rootObject.AddComponent(typeof(MiniLaikaLamps)) as MiniLaikaLamps;
                lamps.Init(car, lampRenderers, lampKinds);
            }
            // The car's rigidbody (on an ancestor of Frame); only read, never changed.
            swing.Body = Scene.Body(frame);
            swing.Place();
        }

        // The point below the mirror's middle, in the mirror's local space (taken in its start
        // position, so it moves along when the mirror is adjusted).
        static float MirrorLift(Transform mirror)
        {
            Renderer r = mirror.renderer;
            return r == null ? 0f : Mathf.Max(0f, r.bounds.center.y - r.bounds.min.y);
        }

        static Vector3 MirrorBottom(Transform mirror)
        {
            Renderer r = mirror.renderer;
            if (r == null) { return Vector3.zero; }
            Bounds b = r.bounds;
            return mirror.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        }

        static GameObject Child(Transform parent, string name, int layer)
        {
            GameObject go = new GameObject(name);
            go.layer = layer;
            go.transform.parent = parent;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go;
        }

        internal static void AddMesh(GameObject go, Mesh mesh, Material material, List<UnityEngine.Object> owned)
        {
            owned.Add(mesh);
            MeshFilter mf = go.AddComponent(typeof(MeshFilter)) as MeshFilter;
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent(typeof(MeshRenderer)) as MeshRenderer;
            mr.sharedMaterial = material;
            mr.castShadows = false;
            mr.receiveShadows = false;
        }

        // Pose of a part from its matrix; a mirrored matrix gets a negative x scale.
        static void SetPose(Transform t, Matrix4x4 m)
        {
            Vector3 c0 = m.GetColumn(0), c1 = m.GetColumn(1), c2 = m.GetColumn(2);
            float sx = c0.magnitude, sy = c1.magnitude, sz = c2.magnitude;
            if (Vector3.Dot(Vector3.Cross(c0, c1), c2) < 0f) { sx = -sx; }
            t.localPosition = m.GetColumn(3);
            if (sy > 1e-6f && sz > 1e-6f) { t.localRotation = Quaternion.LookRotation(c2 / sz, c1 / sy); }
            t.localScale = new Vector3(sx, sy, sz);
        }

        static Vector3 MainAxis(Vector3 v)
        {
            float x = Mathf.Abs(v.x), y = Mathf.Abs(v.y), z = Mathf.Abs(v.z);
            if (x >= y && x >= z) { return new Vector3(Mathf.Sign(v.x), 0f, 0f); }
            if (y >= z) { return new Vector3(0f, Mathf.Sign(v.y), 0f); }
            return new Vector3(0f, 0f, Mathf.Sign(v.z));
        }

        // Bounds of the parts' meshes in car space rotated by rot (doorsOnly: the door panels).
        static Bounds BoundsOf(List<Part> parts, Quaternion rot, bool doorsOnly)
        {
            bool found = false;
            Bounds result = new Bounds();
            Matrix4x4 r = Matrix4x4.TRS(Vector3.zero, rot, Vector3.one);
            foreach (Part part in parts)
            {
                if (doorsOnly && !part.Door) { continue; }
                Bounds mb = part.Mesh.bounds;
                Matrix4x4 m = r * part.Pose;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!found) { result = new Bounds(p, Vector3.zero); found = true; }
                    else { result.Encapsulate(p); }
                }
            }
            return result;
        }

        // A box centred on the origin, faces wound clockwise as seen from outside (Unity's front).
        static Mesh Box(Vector3 size)
        {
            Vector3 h = size / 2f;
            Vector3[] normals = { Vector3.back, Vector3.forward, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
            // For each face n: u x v = -n, so the corners -u-v, -u+v, +u+v, +u-v run clockwise.
            Vector3[] us = { Vector3.right, Vector3.up, Vector3.forward, Vector3.up, Vector3.right, Vector3.forward };
            Vector3[] vs = { Vector3.up, Vector3.right, Vector3.up, Vector3.forward, Vector3.forward, Vector3.right };
            Vector3[] verts = new Vector3[24];
            Vector3[] norms = new Vector3[24];
            int[] tris = new int[36];
            for (int f = 0; f < 6; f++)
            {
                Vector3 c = Vector3.Scale(normals[f], h), u = Vector3.Scale(us[f], h), v = Vector3.Scale(vs[f], h);
                verts[f * 4] = c - u - v; verts[f * 4 + 1] = c - u + v; verts[f * 4 + 2] = c + u + v; verts[f * 4 + 3] = c + u - v;
                for (int i = 0; i < 4; i++) { norms[f * 4 + i] = normals[f]; }
                int[] t = { 0, 1, 2, 0, 2, 3 };
                for (int i = 0; i < 6; i++) { tris[f * 6 + i] = f * 4 + t[i]; }
            }
            Mesh mesh = new Mesh();
            mesh.name = "MiniLaikaString";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // A flat ellipse in the plane z = 0 facing -z.
        internal static Mesh Ellipse(float a, float b, int segments)
        {
            Vector3[] verts = new Vector3[segments + 1];
            Vector3[] norms = new Vector3[segments + 1];
            int[] tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                float t = 2f * Mathf.PI * i / segments;
                verts[i + 1] = new Vector3(a * Mathf.Cos(t), b * Mathf.Sin(t), 0f);
            }
            for (int i = 0; i <= segments; i++) { norms[i] = Vector3.back; }
            for (int i = 0; i < segments; i++)
            {
                // Centre, the next corner (counter-clockwise), this corner: clockwise from -z.
                tris[i * 3] = 0;
                tris[i * 3 + 1] = 1 + (i + 1) % segments;
                tris[i * 3 + 2] = 1 + i;
            }
            Mesh mesh = new Mesh();
            mesh.name = "MiniLaikaOval";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // The miniature's own materials: the standard Laika, whatever the player's car looks like
        // (paint, decals, and a glow while the cursor is on a part change the car's materials).
        sealed class Materials
        {
            readonly List<UnityEngine.Object> owned;
            readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
            readonly Shader opaque;
            readonly Material body;
            readonly Material roof;
            readonly Material glass;
            Material trabbi;
            public readonly string ShaderName;
            public int Replaced;

            public Materials(List<Part> parts, List<UnityEngine.Object> owned)
            {
                this.owned = owned;
                // "Specular" is the game's Normal-Glossy, the shader of the paint materials; found by
                // name, else taken from a paint material of the car.
                opaque = Shader.Find("Specular");
                foreach (Part part in parts)
                {
                    foreach (Material m in part.Materials)
                    {
                        if (m == null) { continue; }
                        if (opaque == null && m.name.StartsWith("Trabbi_CustomPaint", StringComparison.Ordinal)) { opaque = m.shader; }
                        if (trabbi == null && (m.name == "Trabbi" || m.name == "Trabbi (Instance)")) { trabbi = Copy(m); }
                    }
                }
                if (opaque == null)
                {
                    foreach (Part part in parts)
                    {
                        foreach (Material m in part.Materials) { if (opaque == null && m != null) { opaque = m.shader; } }
                    }
                }
                ShaderName = opaque != null ? opaque.name : "none";
                body = Opaque(BodyColor, Color.black, 0.049f);
                roof = Opaque(RoofColor, Color.black, 0.049f);
                glass = Opaque(GlassColor, GlassSpec, 0.133f);
            }

            public Material Opaque(Color color, Color spec, float shininess)
            {
                Material m = new Material(opaque);
                m.color = color;
                if (m.HasProperty("_SpecColor")) { m.SetColor("_SpecColor", spec); }
                if (m.HasProperty("_Shininess")) { m.SetFloat("_Shininess", shininess); }
                owned.Add(m);
                return m;
            }

            public Material Map(Material m, bool isRoof)
            {
                string name = m != null ? m.name : "";
                // Paint and decal materials of the body, doors, and interior: the default colours;
                // the right door, red-brown in the scene data, gets the body colour too.
                if (name.StartsWith("Trabbi_Custom", StringComparison.Ordinal))
                {
                    return isRoof || name.StartsWith("Trabbi_CustomPaintRoof", StringComparison.Ordinal) ? roof : body;
                }
                if (name.StartsWith("TestMat_Glass", StringComparison.Ordinal)) { return glass; }
                // Unpainted parts (the texture atlas "Trabbi", the licence plate, the lamp lenses).
                if (name.StartsWith("Trabbi", StringComparison.Ordinal) || name.StartsWith("GlassFogged", StringComparison.Ordinal)) { return Copy(m); }
                // Anything else is a temporary material, such as the glow while the cursor is on
                // the part.
                Replaced++;
                return trabbi ?? body;
            }

            // A copy, so the game's changes to the car's material (the mirror's glow pulses
            // _RimPower on its own material) do not reach the miniature.
            Material Copy(Material m)
            {
                Material copy;
                if (copies.TryGetValue(m, out copy)) { return copy; }
                copy = new Material(m);
                // Scene value of the material Trabbi.
                if (copy.HasProperty("_RimPower")) { copy.SetFloat("_RimPower", 1.02f); }
                copies[m] = copy;
                owned.Add(copy);
                return copy;
            }
        }

        // The oval sticker with its three lines; placed once per side.
        sealed class Sticker
        {
            readonly float a, b;
            readonly List<UnityEngine.Object> owned;
            readonly Mesh rimMesh, creamMesh;
            readonly Material rimMat, creamMat, textMat;
            readonly Font font;
            readonly bool cheats;
            // Text sizes: characterSize and the offset that centres each line's glyphs.
            readonly float[] sizes = new float[3];
            readonly Vector3[] offsets = new Vector3[3];
            static readonly string[] Lines = { "Powered By", "Nora's Mods", "Cheater Edition" };
            static readonly Color[] Colors = { BlueText, BlackText, RedText };

            public Sticker(float a, float b, Materials mats, List<UnityEngine.Object> owned)
            {
                this.a = a;
                this.b = b;
                this.owned = owned;
                rimMesh = Ellipse(a, b, 48);
                float rim = RimWidth * b;
                creamMesh = Ellipse(a - rim, b - rim, 48);
                owned.Add(rimMesh);
                owned.Add(creamMesh);
                rimMat = mats.Opaque(RimColor, Color.black, 0.1f);
                creamMat = mats.Opaque(CreamColor, Color.black, 0.1f);
                font = FindFont();
                textMat = TextMaterial(font);
                cheats = Settings.On(ModKeys.CheatsActive);
                AutoMiniLaika.Report(Level.Debug, "cheat line " + (cheats ? "on" : "off"));
                Layout(a - rim, b - rim);
            }

            static Font FindFont()
            {
                foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Font)))
                {
                    if (o.name == "SNAP IT") { AutoMiniLaika.Report(Level.Debug, "font SNAP IT (Snap ITC)"); return (Font)o; }
                }
                // resources.assets lists it as "fonts/snap it".
                Font f = Resources.Load("fonts/snap it", typeof(Font)) as Font;
                if (f != null) { AutoMiniLaika.Report(Level.Debug, "font SNAP IT loaded from resources"); return f; }
                Log(Level.Warn, "mini laika: font SNAP IT not found, using Arial");
                AutoMiniLaika.Report(Level.Warn, "font SNAP IT not found, Arial");
                return Resources.GetBuiltinResource(typeof(Font), "Arial.ttf") as Font;
            }

            // A TextMesh with the font's own material uses the GUI/Text shader, which ignores the
            // depth buffer: the print of the far side would show through the car. "Unlit/Text"
            // (NGUI's text shader, in the game's resources.assets) tests depth (no ZTest, so
            // LEqual), writes no depth, blends by the font texture's alpha (Alpha8 works), and takes
            // the colour from the vertex colours, which TextMesh.color sets per line. It is unlit,
            // so the print does not darken at night.
            static Material TextMaterial(Font font)
            {
                Shader s = Shader.Find("Unlit/Text");
                if (s == null || font == null)
                {
                    Log(Level.Warn, "mini laika: shader Unlit/Text not found, the print uses the font's own material");
                    AutoMiniLaika.Report(Level.Warn, "text shader Unlit/Text not found, font material");
                    return font != null ? font.material : null;
                }
                Material m = new Material(s);
                m.mainTexture = font.material.mainTexture;
                // Drawn after the opaque car parts.
                m.renderQueue = 3000;
                AutoMiniLaika.Report(Level.Debug, "text shader Unlit/Text");
                return m;
            }

            // Size of a line at characterSize 1, measured on a TextMesh at the origin.
            Bounds Measure(string text)
            {
                GameObject go = NewText(text, Color.white, 1f);
                Bounds bounds = go.renderer.bounds;
                UnityEngine.Object.DestroyImmediate(go);
                if (bounds.size.x <= 0f || bounds.size.y <= 0f)
                {
                    // About FontSize / 10 units per line at characterSize 1, glyphs about half as wide.
                    bounds = new Bounds(Vector3.zero, new Vector3(text.Length * FontSize * 0.05f, FontSize * 0.08f, 0f));
                }
                return bounds;
            }

            GameObject NewText(string text, Color color, float characterSize)
            {
                GameObject go = new GameObject("Print");
                go.AddComponent(typeof(MeshRenderer));
                TextMesh tm = go.AddComponent(typeof(TextMesh)) as TextMesh;
                tm.font = font;
                tm.fontSize = FontSize;
                tm.characterSize = characterSize;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = color;
                tm.text = text;
                if (textMat != null) { go.renderer.sharedMaterial = textMat; }
                go.renderer.castShadows = false;
                go.renderer.receiveShadows = false;
                return go;
            }

            // "Nora's Mods" centred, as large as its share of the oval allows; "Powered By" above and
            // "Cheater Edition" below at one common size, the largest for which both fit between it
            // and the oval's edge (computed for both, so the size does not depend on the cheat line).
            void Layout(float ia, float ib)
            {
                Bounds top = Measure(Lines[0]), main = Measure(Lines[1]), bottom = Measure(Lines[2]);
                float ea = ia * 0.92f, eb = ib * 0.92f;
                float f = Mathf.Min(MainWidthShare * 2f * ia / Mathf.Max(main.size.x, 1e-6f), MainHeightShare * 2f * ib / Mathf.Max(main.size.y, 1e-6f));
                while (f > 1e-5f && !Inside(main.size.x * f / 2f, main.size.y * f / 2f, ea, eb)) { f *= 0.97f; }
                float mainHalf = main.size.y * f / 2f, gap = LineGap * main.size.y * f;
                float lo = 0f, hi = f;
                for (int i = 0; i < 30; i++)
                {
                    float k = (lo + hi) / 2f;
                    bool fits = Inside(top.size.x * k / 2f, mainHalf + gap + top.size.y * k, ea, eb)
                        && Inside(bottom.size.x * k / 2f, mainHalf + gap + bottom.size.y * k, ea, eb);
                    if (fits) { lo = k; } else { hi = k; }
                }
                float small = lo;
                sizes[0] = small; sizes[1] = f; sizes[2] = small;
                offsets[0] = new Vector3(0f, mainHalf + gap + top.size.y * small / 2f, 0f) - top.center * small;
                offsets[1] = -main.center * f;
                offsets[2] = new Vector3(0f, -(mainHalf + gap + bottom.size.y * small / 2f), 0f) - bottom.center * small;
                AutoMiniLaika.Report(Level.Debug, "sticker text: main " + f.ToString("0.000") + ", lines above/below " + small.ToString("0.000") + " (" + (small / Mathf.Max(f, 1e-6f) * 100f).ToString("0") + " %)");
            }

            static bool Inside(float x, float y, float ea, float eb)
            {
                return (x * x) / (ea * ea) + (y * y) / (eb * eb) <= 1f;
            }

            // The sticker group faces -z in its own space (rotation 180 degrees about y for the
            // other side): rim, cream oval slightly in front of it, the print in front of both.
            public void Place(Transform parent, Vector3 position, Quaternion rotation, int layer)
            {
                GameObject group = Child(parent, "Sticker", layer);
                group.transform.localPosition = position;
                group.transform.localRotation = rotation;
                GameObject rim = Child(group.transform, "Rim", layer);
                AddShared(rim, rimMesh, rimMat);
                GameObject cream = Child(group.transform, "Oval", layer);
                cream.transform.localPosition = new Vector3(0f, 0f, -OvalGap);
                AddShared(cream, creamMesh, creamMat);
                if (font == null) { return; }
                for (int i = 0; i < 3; i++)
                {
                    if (i == 2 && !cheats) { continue; }
                    GameObject go = NewText(Lines[i], Colors[i], sizes[i]);
                    go.layer = layer;
                    go.transform.parent = group.transform;
                    go.transform.localPosition = offsets[i] + new Vector3(0f, 0f, -PrintGap);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                }
            }

            static void AddShared(GameObject go, Mesh mesh, Material material)
            {
                MeshFilter mf = go.AddComponent(typeof(MeshFilter)) as MeshFilter;
                mf.sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent(typeof(MeshRenderer)) as MeshRenderer;
                mr.sharedMaterial = material;
                mr.castShadows = false;
                mr.receiveShadows = false;
            }
        }
    }

    // On the Mini Laika (a scene root object, not a child of the car): follows the mirror and swings
    // as a damped spherical pendulum around the string's top. The pendulum is driven by the
    // acceleration of that point (read from the car's rigidbody, which is never changed), so
    // braking, accelerating, and turning make it swing. Not parented to the mirror, so the car's
    // hierarchy, mass, and colliders stay as they are and the mirror's own scale does not distort
    // it; it takes the mirror's pose every frame after the game's Update (iTween moves the mirror
    // there), so it moves along when the mirror is adjusted.
    public class MiniLaikaSwing : MonoBehaviour
    {
        // Natural frequency (rad/s, about one swing per 0.9 s), damping (1/s), angle limit, and
        // accelerations above which the pivot is taken as teleported (a loaded save, the car reset).
        const float Omega = 7f;
        const float Damping = 0.9f;
        const float MaxAngle = 40f;
        const float MaxAccel = 40f;
        const float ResetAccel = 400f;

        public Transform Mirror;
        public Vector3 Anchor;
        public Transform Car;
        public Quaternion Basis;
        public Rigidbody Body;
        public List<UnityEngine.Object> Owned;

        Vector3 dir = Vector3.down;
        Vector3 vel;
        Vector3 lastV, lastPos;
        bool haveV;

        void FixedUpdate()
        {
            if (Mirror == null) { return; }
            float dt = Time.fixedDeltaTime;
            if (dt <= 0f) { return; }
            Vector3 p = Mirror.TransformPoint(Anchor);
            Vector3 v = Body != null ? Body.GetPointVelocity(p) : (haveV ? (p - lastPos) / dt : Vector3.zero);
            Vector3 a = haveV ? (v - lastV) / dt : Vector3.zero;
            lastPos = p;
            lastV = v;
            haveV = true;
            if (a.magnitude > ResetAccel) { dir = Vector3.down; vel = Vector3.zero; return; }
            if (a.magnitude > MaxAccel) { a = a.normalized * MaxAccel; }

            Vector3 g = Physics.gravity;
            Vector3 down = g.sqrMagnitude > 1e-6f ? g.normalized : Vector3.down;
            float len = Mathf.Max(0.01f, g.magnitude / (Omega * Omega));
            // In the pivot's frame the bob feels gravity minus the pivot's acceleration; only the
            // part across the string moves it.
            vel += (g - a) * dt;
            vel -= Vector3.Dot(vel, dir) * dir;
            vel *= Mathf.Exp(-Damping * dt);
            dir = (dir * len + vel * dt).normalized;
            float angle = Vector3.Angle(down, dir);
            if (angle > MaxAngle)
            {
                dir = Vector3.Slerp(down, dir, MaxAngle / angle).normalized;
                vel *= 0.5f;
            }
        }

        void LateUpdate()
        {
            if (Mirror == null || Car == null) { Destroy(gameObject); return; }
            Place();
        }

        // Position at the string's top; turned with the car about the vertical, hanging along the
        // pendulum's direction.
        public void Place()
        {
            transform.position = Mirror.TransformPoint(Anchor);
            Quaternion basis = Car.rotation * Basis;
            Quaternion upright = Quaternion.FromToRotation(basis * Vector3.up, Vector3.up) * basis;
            transform.rotation = Quaternion.FromToRotation(Vector3.down, dir) * upright;
        }

        void OnDestroy()
        {
            if (Owned == null) { return; }
            foreach (UnityEngine.Object o in Owned) { if (o != null) { Destroy(o); } }
        }
    }

    // The miniature's head and rear lamps follow the game's clock (DNC_DayNight.timeInHours): on
    // from 18:00 (the game's Sunset transition, when it gets dark) until 8:00 (the Day transition;
    // at 7:00, Sunrise, it is still dark), otherwise off. Only the lamp meshes change, with the
    // car's own on and off materials
    // (CarLogic: frontHeadlightMatOn, frontHeadlightMatOff on the left and frontHeadlightMatOff2 on
    // the right front lamp, rearHeadlightMatOn and rearHeadlightMatOff); no light sources.
    public class MiniLaikaLamps : MonoBehaviour
    {
        const float LightsOn = 18f;
        const float LightsOff = 8f;
        const float CheckInterval = 2f;

        CarLogic car;
        List<Renderer> renderers;
        List<int> kinds;
        DNC_DayNight clock;
        float nextCheck;
        int state = -1;

        public void Init(CarLogic carLogic, List<Renderer> lampRenderers, List<int> lampKinds)
        {
            car = carLogic;
            renderers = lampRenderers;
            kinds = lampKinds;
        }

        void Update()
        {
            if (Time.time < nextCheck || car == null) { return; }
            nextCheck = Time.time + CheckInterval;
            try
            {
                if (clock == null) { clock = FindObjectOfType(typeof(DNC_DayNight)) as DNC_DayNight; }
                if (clock == null) { return; }
                float h = clock.timeInHours;
                int on = h >= LightsOn || h < LightsOff ? 1 : 0;
                if (on == state) { return; }
                state = on;
                for (int i = 0; i < renderers.Count; i++)
                {
                    if (renderers[i] == null) { continue; }
                    Material m = kinds[i] == 3 ? (on == 1 ? car.rearHeadlightMatOn : car.rearHeadlightMatOff)
                        : on == 1 ? car.frontHeadlightMatOn : kinds[i] == 1 ? car.frontHeadlightMatOff : car.frontHeadlightMatOff2;
                    if (m != null) { renderers[i].sharedMaterial = m; }
                }
                AutoMiniLaika.Report(Level.Info, "lamps " + (on == 1 ? "on" : "off") + " at " + h.ToString("0.0") + " h (" + renderers.Count + " lamps)");
            }
            catch (System.Exception e) { Log(Level.Error, "mini laika: lamps: " + e.Message); nextCheck = Time.time + 30f; }
        }
    }
}
