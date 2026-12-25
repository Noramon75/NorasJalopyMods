using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Story vignettes (docs/game/decorations.md#story-vignettes): on the windscreen, at the bottom of
    // the passenger's side, one vignette per difficulty on which the uncle's story was finished, with
    // its count. No switch. The story ends in the night in Istanbul (UncleLogic.uncleGoneForever); on
    // the wake-up BedLogic.Trigger saves uncleStoryCompleted and then the game (mainMenu.SaveData),
    // and repeats both on every later one, so only the first save with the entry counts.
    public static class AutoStoryVignettes
    {
        const string GameScene = "Scn2_CheckpointBravo";
        const string FinishedKey = "uncleStoryCompleted";
        internal const string ObjectName = "NorasJalopyMods.StoryVignette";

        // Whether the save already held the finished story: set at every start of the game scene.
        static bool finished = true;

        // The save holds the finished story, in the game scene (Restart story).
        internal static bool StoryFinished { get { return finished; } }

        // Called from MenuStart before anything can delete the entry (Hard mode's reset, a new game):
        // a story finished without a count becomes the first one on Normal.
        public static void KeepFinished()
        {
            if (!AutoStoryVignettesRules.CountsAsNormal(Finished(), Counts())) { return; }
            ES2.Save(1, AutoStoryVignettesRules.Keys[0]);
            Log(Level.Info, "story vignettes: the finished story counts for Normal");
        }

        // Called from SceneStart.Attach.
        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || Application.loadedLevelName != GameScene) { return; }
            finished = Finished();
            Show(rg);
        }

        // Postfix of mainMenu.SaveData.
        public static void Saved(mainMenu menu)
        {
            if (finished || !Finished()) { return; }
            finished = true;
            int i = AutoStoryVignettesRules.IndexOf(BigHardMode.HardLevel);
            int count = Counts()[i] + 1;
            ES2.Save(count, AutoStoryVignettesRules.Keys[i]);
            Log(Level.Info, "story vignettes: story finished on " + AutoStoryVignettesRules.Signs[i] + ", " + count);
            Show(Scene.Route());
        }

        static void Show(RouteGenerator rg)
        {
            if (rg != null && rg.GetComponent(typeof(StoryVignetteBuilder)) == null) { rg.gameObject.AddComponent(typeof(StoryVignetteBuilder)); }
        }

        static bool Finished() { return ES2.Exists(FinishedKey) && ES2.Load<bool>(FinishedKey); }

        internal static int[] Counts()
        {
            var counts = new int[AutoStoryVignettesRules.Keys.Length];
            for (int i = 0; i < counts.Length; i++)
            {
                string key = AutoStoryVignettesRules.Keys[i];
                counts[i] = ES2.Exists(key) ? ES2.Load<int>(key) : 0;
            }
            return counts;
        }
    }

    // On the RouteGenerator object: puts the vignettes on once the car exists, then goes.
    public class StoryVignetteBuilder : MonoBehaviour
    {
        const float Interval = 2f;
        const int MaxTries = 30;
        float next;
        int tries;

        void Start() { next = Time.time + 1f; }

        void Update()
        {
            if (Time.time < next) { return; }
            next = Time.time + Interval;
            tries++;
            bool done;
            try { done = StoryVignettes.TryBuild(); }
            catch (Exception e) { Log(Level.Error, "story vignettes: build failed: " + e); done = true; }
            if (!done && tries >= MaxTries) { Log(Level.Warn, "story vignettes: no windscreen found"); }
            if (done || tries >= MaxTries) { Destroy(this); }
        }
    }

    // Each vignette is a mesh of its own that follows the glass, found by casting onto the
    // windscreen's collider from the front. It lies just inside the glass, so dirt, cracks, and the
    // wipers lie over it. The print faces outwards; the inside shows a plain white back.
    static class StoryVignettes
    {
        // The windscreen's own (mesh) space, from the scene data of game 1.0: one game unit to the
        // car's front, up, and to the driver's side (the print's right, seen from the front). The
        // collider is the convex hull of the glass, which lies within 0.001 units of it here.
        static readonly Vector3 Front = new Vector3(1.3782f, -0.0105f, 0.0565f);
        static readonly Vector3 Up = new Vector3(0f, 1.356f, 0.2528f);
        static readonly Vector3 Side = new Vector3(-0.0575f, -0.2526f, 1.3548f);
        // The lower corner towards the A-pillar and the height (the glass leans, so it is less than
        // the length along it) of N at the bottom, H, and H+ at the top; 0.02 units lie between
        // them, 0.09 between them and the pillar.
        static readonly Vector3[] Corners =
        {
            new Vector3(0.1943f, -0.0730f, -2.0393f), new Vector3(0.1926f, 0.1662f, -1.9526f), new Vector3(0.1903f, 0.4029f, -1.8524f),
        };
        static readonly float[] Heights = { 0.162f, 0.162f, 0.154f };
        const float Width = 0.19f;         // about 7.5 cm
        const float CornerRadius = 0.11f;  // share of the side
        const float CastFrom = 1f;         // game units before the glass
        const float PrintGap = 0.008f;     // behind the hull
        const float BackGap = 0.009f;
        const int Rings = 6;
        const int CornerSteps = 6;
        const int SideSteps = 6;

        // True when done, also with nothing to show; false to try again later.
        internal static bool TryBuild()
        {
            int[] counts = AutoStoryVignettes.Counts();
            if (counts[0] <= 0 && counts[1] <= 0 && counts[2] <= 0) { return true; }
            GameObject car = Scene.CarObject();
            Transform glass = car == null ? null : car.transform.Find("WindScreen");
            Collider collider = glass == null ? null : glass.collider;
            if (collider == null || !collider.enabled) { return false; }
            byte[] sheet = Sheet();
            if (sheet == null) { return true; }
            for (int i = 0; i < counts.Length; i++)
            {
                string name = AutoStoryVignettes.ObjectName + AutoStoryVignettesRules.Signs[i];
                Transform old = glass.Find(name);
                if (old != null) { UnityEngine.Object.Destroy(old.gameObject); }
                if (counts[i] > 0) { Build(glass, collider, name, i, counts[i], sheet); }
            }
            return true;
        }

        static void Build(Transform glass, Collider collider, string name, int index, int count, byte[] sheet)
        {
            List<Vector2> outline = Outline();
            Vector3[] print = Points(glass, collider, outline, index, PrintGap), back = Points(glass, collider, outline, index, BackGap);
            if (print == null || back == null) { Log(Level.Warn, "story vignettes: " + name + " does not fit on the glass"); return; }

            var owned = new List<UnityEngine.Object>();
            GameObject root = new GameObject(name);
            // The layer of the car's body: the glass has one of its own.
            root.layer = glass.parent.gameObject.layer;
            root.transform.parent = glass;
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            Shader shader = Shader.Find("Specular");
            Texture2D picture = Picture(sheet, index, count);
            owned.Add(picture);
            Vector2[] uv = Coordinates(outline);
            AddFace(root, "Print", print, uv, outline.Count, true, Paper(shader, picture, owned), owned);
            AddFace(root, "Back", back, uv, outline.Count, false, Paper(shader, null, owned), owned);
            BootStickerOwner owner = root.AddComponent(typeof(BootStickerOwner)) as BootStickerOwner;
            owner.Owned = owned;
            Log(Level.Debug, "story vignettes: " + AutoStoryVignettesRules.Signs[index] + " " + count);
        }

        // The square's edge with round corners, from (0, 0) at the corner to (1, 1).
        static List<Vector2> Outline()
        {
            var edge = new List<Vector2>();
            const float Near = CornerRadius, Far = 1f - CornerRadius;
            // Counter-clockwise from the lower right corner; after each corner the side that follows.
            Vector2[] middles = { new Vector2(Far, Near), new Vector2(Far, Far), new Vector2(Near, Far), new Vector2(Near, Near) };
            Vector2[] sides = { new Vector2(0f, 1f), new Vector2(-1f, 0f), new Vector2(0f, -1f), new Vector2(1f, 0f) };
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= CornerSteps; s++)
                {
                    float a = (c * 90f - 90f + 90f * s / CornerSteps) * Mathf.Deg2Rad;
                    edge.Add(middles[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * CornerRadius);
                }
                Vector2 from = edge[edge.Count - 1];
                for (int s = 1; s < SideSteps; s++) { edge.Add(from + sides[c] * (Far - Near) * s / SideSteps); }
            }
            return edge;
        }

        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        // The middle, then rings from the inside to the edge.
        static Vector2[] Coordinates(List<Vector2> outline)
        {
            var uv = new Vector2[1 + Rings * outline.Count];
            uv[0] = Middle;
            for (int r = 0; r < Rings; r++)
            {
                for (int k = 0; k < outline.Count; k++) { uv[1 + r * outline.Count + k] = Vector2.Lerp(Middle, outline[k], (r + 1f) / Rings); }
            }
            return uv;
        }

        // The points on the glass in its own space, or null when one misses it.
        static Vector3[] Points(Transform glass, Collider collider, List<Vector2> outline, int index, float gap)
        {
            Vector2[] flat = Coordinates(outline);
            var points = new Vector3[flat.Length];
            for (int i = 0; i < flat.Length; i++)
            {
                Vector3 from = Corners[index] + Side * (flat[i].x * Width) + Up * (flat[i].y * Heights[index]) + Front * CastFrom;
                Vector3 origin = glass.TransformPoint(from), ahead = glass.TransformPoint(from - Front) - origin;
                RaycastHit hit;
                if (!collider.Raycast(new Ray(origin, ahead.normalized), out hit, ahead.magnitude * CastFrom * 3f)) { return null; }
                points[i] = glass.InverseTransformPoint(hit.point) - Front * gap;
            }
            return points;
        }

        static void AddFace(GameObject root, string name, Vector3[] points, Vector2[] uv, int edge, bool outwards, Material material, List<UnityEngine.Object> owned)
        {
            var triangles = new List<int>();
            for (int k = 0; k < edge; k++)
            {
                int n = (k + 1) % edge;
                Add(triangles, 0, 1 + k, 1 + n);
                for (int r = 1; r < Rings; r++)
                {
                    int inner = 1 + (r - 1) * edge, outer = 1 + r * edge;
                    Add(triangles, inner + k, outer + k, outer + n);
                    Add(triangles, inner + k, outer + n, inner + n);
                }
            }
            // Unity draws the side a triangle's cross product (b - a) x (c - a) points to, in the
            // mesh's own space whatever the transform's scale.
            Vector3 facing = Vector3.Cross(points[triangles[1]] - points[triangles[0]], points[triangles[2]] - points[triangles[0]]);
            if (Vector3.Dot(facing, Front) > 0f != outwards)
            {
                for (int i = 0; i < triangles.Count; i += 3) { int t = triangles[i + 1]; triangles[i + 1] = triangles[i + 2]; triangles[i + 2] = t; }
            }
            Mesh mesh = new Mesh();
            mesh.name = "StoryVignette" + name;
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            owned.Add(mesh);
            GameObject go = new GameObject(name);
            go.layer = root.layer;
            go.transform.parent = root.transform;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            (go.AddComponent(typeof(MeshFilter)) as MeshFilter).sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent(typeof(MeshRenderer)) as MeshRenderer;
            renderer.sharedMaterial = material;
            renderer.castShadows = false;
        }

        static void Add(List<int> triangles, int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }

        // Lit like the car, without a gloss; white without a picture.
        static Material Paper(Shader shader, Texture2D picture, List<UnityEngine.Object> owned)
        {
            Material m = new Material(shader);
            m.color = Color.white;
            m.SetColor("_SpecColor", Color.black);
            m.SetFloat("_Shininess", 0.1f);
            if (picture != null) { m.mainTexture = picture; }
            owned.Add(m);
            return m;
        }

        static Texture2D Picture(byte[] sheet, int index, int count)
        {
            const int Size = AutoStoryVignettesRules.Size;
            byte[] rgb = AutoStoryVignettesRules.Draw(sheet, AutoStoryVignettesRules.Signs[index], count);
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int at = ((Size - 1 - y) * Size + x) * 3;   // a texture's rows start at the bottom
                    pixels[y * Size + x] = new Color32(rgb[at], rgb[at + 1], rgb[at + 2], 255);
                }
            }
            Texture2D t = new Texture2D(Size, Size, TextureFormat.RGB24, true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.anisoLevel = 4;
            t.SetPixels32(pixels);
            t.Apply(true);
            return t;
        }

        // The glyph sheet as one byte per pixel, rows from the top; null when it cannot be read.
        static byte[] Sheet()
        {
            const int W = AutoStoryVignettesRules.SheetWidth, H = AutoStoryVignettesRules.SheetHeight;
            byte[] png;
            using (Stream s = typeof(StoryVignettes).Assembly.GetManifestResourceStream("StoryVignetteGlyphs.png"))
            {
                if (s == null) { Log(Level.Error, "story vignettes: glyph sheet missing"); return null; }
                png = new byte[s.Length];
                int read = 0, n;
                while (read < png.Length && (n = s.Read(png, read, png.Length - read)) > 0) { read += n; }
            }
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                if (!t.LoadImage(png) || t.width != W || t.height != H) { Log(Level.Error, "story vignettes: glyph sheet not readable"); return null; }
                Color32[] pixels = t.GetPixels32();
                var sheet = new byte[W * H];
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++) { sheet[y * W + x] = pixels[(H - 1 - y) * W + x].r; }
                }
                return sheet;
            }
            finally { UnityEngine.Object.Destroy(t); }
        }
    }
}
