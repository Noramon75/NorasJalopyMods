using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Boot sticker (docs/game/decorations.md): a cream oval with a grey rim on the boot lid of the
    // player's car reads "Powered By" / "Nora's Mods", plus "Cheater Edition" while the app reports
    // an active cheat (CheatsActive in mods.ini), or "Hard Mode" / "Hard+ Mode" while Hard mode is
    // on and no cheat is (AutoBootStickerRules.BottomLine). It is shown while at least one mod is on
    // (AnyModActive); it has no switch of its own. Built at runtime from the game's Snap ITC font,
    // so no image ships with the mods.
    public static class AutoBootSticker
    {
        const string GameScene = "Scn2_CheckpointBravo";
        public const string ObjectName = "NorasJalopyMods.BootSticker";

        // Called from SceneStart.Attach (start of RouteGenerator.Start), so no patch site of its own.
        public static void Attach(RouteGenerator rg)
        {
            try
            {
                if (rg == null || Application.loadedLevelName != GameScene) { return; }
                if (rg.GetComponent(typeof(BootStickerBuilder)) != null) { return; }
                // Reset leaves the patched DLL installed with every mod off; no sticker then.
                if (!Settings.On(ModKeys.AnyModActive)) { Report(Level.Info, "not shown, no mod is on"); return; }
                rg.gameObject.AddComponent(typeof(BootStickerBuilder));
            }
            catch (Exception e) { Log(Level.Error, "boot sticker: attach failed: " + e.Message); }
        }

        internal static void Report(Level level, string text)
        {
            Log(level, "Boot sticker: " + text);
        }
    }

    // On the RouteGenerator object: builds the sticker once the car exists (tries as the Mini Laika).
    public class BootStickerBuilder : MonoBehaviour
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
            try { done = BootSticker.TryBuild(tries >= MaxTries); }
            catch (Exception e) { Log(Level.Error, "boot sticker: build failed: " + e); done = true; }
            if (done || tries >= MaxTries) { Destroy(this); }
        }
    }

    // The sticker sits on the lid's rear face, right of the lock (seen from behind), and follows
    // its curve: the rim and the cream oval are grids whose points are cast from behind the car
    // onto the lid, and every letter is a TextMesh of its own, set on the surface at its centre and
    // turned to the surface there. All of it stands a few millimetres off the lid, so neither the
    // paint nor a decal of the Laika shop (the same mesh drawn a second time) fights with it in the
    // depth buffer.
    static class BootSticker
    {
        // The lid's axes in its own (mesh) space, from the scene data of game 1.0 (the parent of
        //         // CarLogic.bootLid, mesh "Boot"): the car's up, front, and right. The lid's transform
        // mirrors (it sits below Frame, which is scaled by -0.635), so positions are worked out in
        // this space and placed through the transform, never through its rotation alone.
        static readonly Vector3 LidUp = new Vector3(0f, 1f, 0f);
        static readonly Vector3 LidFront = new Vector3(0.99913f, 0f, -0.0417f);
        static readonly Vector3 LidRight = new Vector3(0.0417f, 0f, 0.99913f);
        // Height and side of the oval's centre in lid space (its x is where the casts start): the
        // rear face runs from the edge at y -0.30, where the lid bends down from its top, to the
        // lower edge at -0.72, and from z -2.53 to 2.53 (the lock in the middle); towards the
        // sides it wraps round to the front.
        static readonly Vector3 LidCentre = new Vector3(0f, -0.575f, 1.8f);
        const float CastDistance = 3f;   // lid units behind LidCentre the casts start from
        const float NormalSpread = 0.03f;   // game units between the casts averaged for a normal

        // Size in game units (about 2.5 per metre): about 17 cm wide and 6 cm high, below the bend.
        const float HalfWidth = 0.21f;
        const float HalfDepth = 0.075f;
        const float RimWidth = 0.09f;   // share of HalfDepth
        // Distances off the lid in game units: rim, cream oval, print. The grid's straight edges
        // cut through the lid's curve and across its mesh's edges, so the gaps are larger than
        // that.
        const float RimGap = 0.006f;
        const float OvalGap = 0.008f;
        const float PrintGap = 0.011f;
        const int Rings = 16;
        const int Segments = 96;

        // "Nora's Mods" takes at most this share of the oval's width and height, so the lines above
        // and below keep room; they are as large as fits there, at most as large as the main line.
        const float MainWidthShare = 0.66f;
        const float MainHeightShare = 0.30f;
        const float LineGap = 0.08f;
        const int FontSize = 64;
        // A TextMesh's size in game units per font pixel at characterSize 1.
        const float PixelSize = 0.1f;

        static readonly Color CreamColor = new Color(240f / 255f, 228f / 255f, 178f / 255f);
        static readonly Color RimColor = new Color(120f / 255f, 116f / 255f, 104f / 255f);
        static readonly Color BlackText = new Color(0f, 0f, 0f);
        static readonly Color BlueText = new Color(60f / 255f, 70f / 255f, 200f / 255f);
        static readonly Color RedText = new Color(215f / 255f, 30f / 255f, 35f / 255f);
        static readonly string[] Lines = { "Powered By", "Nora's Mods", "Cheater Edition" };
        static readonly Color[] Colors = { BlueText, BlackText, RedText };

        // True when built or when there is nothing to retry for; false to try again later.
        public static bool TryBuild(bool last)
        {
            if (GameObject.Find(AutoBootSticker.ObjectName) != null) { return true; }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { if (last) { Log(Level.Warn, "boot sticker: no car found"); } return false; }
            // CarLogic.bootLid is the lid's click object, with a mesh collider of the lid's own mesh;
            // its parent carries the rendered mesh and the paint (the game saves the boot's colour
            // from bootLid.transform.parent's renderer). The mesh itself cannot be read at run time
            // (imported without read access), so the sticker casts onto the collider.
            GameObject click = car.bootLid;
            GameObject lid = click != null && click.transform.parent != null ? click.transform.parent.gameObject : null;
            MeshCollider collider = click != null ? click.GetComponent(typeof(MeshCollider)) as MeshCollider : null;
            if (lid == null || collider == null) { if (last) { Log(Level.Warn, "boot sticker: no boot lid found"); } return false; }
            var surface = new Surface(lid.transform, collider);
            Build(lid.transform, surface);
            return true;
        }

        static void Build(Transform lid, Surface surface)
        {
            int layer = lid.gameObject.layer;
            // Lid units per game unit, and whether the lid's transform mirrors.
            float units = 1f / (lid.TransformPoint(LidUp) - lid.TransformPoint(Vector3.zero)).magnitude;
            Vector3 ex = lid.TransformPoint(Vector3.right) - lid.position;
            Vector3 ey = lid.TransformPoint(Vector3.up) - lid.position;
            Vector3 ez = lid.TransformPoint(Vector3.forward) - lid.position;
            bool mirrored = Vector3.Dot(Vector3.Cross(ex, ey), ez) < 0f;

            // The sticker's root undoes the mirroring, so the print reads the right way round; as a
            // child of the lid it moves along when the boot opens.
            GameObject root = new GameObject(AutoBootSticker.ObjectName);
            root.layer = layer;
            root.transform.parent = lid;
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * (mirrored ? -1f : 1f);

            var placer = new Placer(lid, root.transform, surface, units);
            if (!placer.Covers(HalfWidth, HalfDepth))
            {
                UnityEngine.Object.Destroy(root);
                Log(Level.Warn, "boot sticker: the oval does not fit on the boot lid");
                return;
            }
            var owned = new List<UnityEngine.Object>();
            Shader shader = Shader.Find("Specular") ?? (lid.renderer != null && lid.renderer.sharedMaterial != null ? lid.renderer.sharedMaterial.shader : null);
            float rim = RimWidth * HalfDepth;
            AddDisc(root, "Rim", placer.Disc(HalfWidth, HalfDepth, RimGap, Rings, Segments), Opaque(shader, RimColor, owned), owned, layer);
            AddDisc(root, "Oval", placer.Disc(HalfWidth - rim, HalfDepth - rim, OvalGap, Rings, Segments), Opaque(shader, CreamColor, owned), owned, layer);

            Font font = FindFont();
            if (font != null)
            {
                Material textMat = TextMaterial(font, owned);
                bool cheats = Settings.On(ModKeys.CheatsActive);
                string bottom = AutoBootStickerRules.BottomLine(cheats, BigHardMode.HardLevel);
                AutoBootSticker.Report(Level.Debug, "bottom line " + (bottom ?? "none"));
                var print = new Print(font, textMat);
                print.Layout(HalfWidth - rim, HalfDepth - rim, bottom ?? Lines[2]);
                for (int i = 0; i < Lines.Length; i++)
                {
                    if (i == 2 && bottom == null) { continue; }
                    print.Place(i, i == 2 ? bottom : Lines[i], Colors[i], placer, root.transform, layer);
                }
            }
            root.AddComponent(typeof(BootStickerOwner));
            ((BootStickerOwner)root.GetComponent(typeof(BootStickerOwner))).Owned = owned;
            AutoBootSticker.Report(Level.Debug, "built on " + lid.name + (mirrored ? " (mirrored)" : "") + ", " + units.ToString("0.000") + " lid units per unit");
        }

        static Material Opaque(Shader shader, Color color, List<UnityEngine.Object> owned)
        {
            Material m = new Material(shader);
            m.color = color;
            if (m.HasProperty("_SpecColor")) { m.SetColor("_SpecColor", Color.black); }
            if (m.HasProperty("_Shininess")) { m.SetFloat("_Shininess", 0.1f); }
            owned.Add(m);
            return m;
        }

        static void AddDisc(GameObject root, string name, Mesh mesh, Material material, List<UnityEngine.Object> owned, int layer)
        {
            owned.Add(mesh);
            GameObject go = new GameObject(name);
            go.layer = layer;
            go.transform.parent = root.transform;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            MeshFilter mf = go.AddComponent(typeof(MeshFilter)) as MeshFilter;
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent(typeof(MeshRenderer)) as MeshRenderer;
            mr.sharedMaterial = material;
            mr.castShadows = false;
            mr.receiveShadows = true;
        }

        static Font FindFont()
        {
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Font)))
            {
                if (o.name == "SNAP IT") { return (Font)o; }
            }
            // resources.assets lists it as "fonts/snap it".
            Font f = Resources.Load("fonts/snap it", typeof(Font)) as Font;
            if (f != null) { return f; }
            AutoBootSticker.Report(Level.Warn, "font SNAP IT not found, Arial");
            return Resources.GetBuiltinResource(typeof(Font), "Arial.ttf") as Font;
        }

        // "Unlit/Text" (NGUI's text shader, in the game's resources.assets) tests depth, writes
        // none, blends by the font texture's alpha, and takes the colour from the vertex colours,
        // which TextMesh.color sets. The font's own material (GUI/Text) ignores the depth buffer,
        // so the print would show through the car.
        static Material TextMaterial(Font font, List<UnityEngine.Object> owned)
        {
            Shader s = Shader.Find("Unlit/Text");
            if (s == null)
            {
                AutoBootSticker.Report(Level.Warn, "text shader Unlit/Text not found, font material");
                return font.material;
            }
            Material m = new Material(s);
            m.mainTexture = font.material.mainTexture;
            // Drawn after the opaque car and the decals.
            m.renderQueue = 3001;
            owned.Add(m);
            return m;
        }

        // The lid's surface, found by casting onto its collider straight down along the lid's up.
        sealed class Surface
        {
            readonly Transform lid;
            readonly Collider collider;

            internal Surface(Transform lid, Collider collider)
            {
                this.lid = lid;
                this.collider = collider;
            }

            // The lid's surface ahead of the given point of lid space (cast towards the car's
            // front), in world space, with the surface's normal there (outwards), or false when the
            // cast misses the lid.
            internal bool Cast(Vector3 from, out Vector3 point, out Vector3 normal)
            {
                Vector3 origin = lid.TransformPoint(from);
                Vector3 ahead = lid.TransformPoint(from + LidFront) - origin;
                RaycastHit hit;
                if (collider.Raycast(new Ray(origin, ahead.normalized), out hit, ahead.magnitude * CastDistance * 2f))
                {
                    point = hit.point;
                    normal = Vector3.Dot(hit.normal, ahead) > 0f ? -hit.normal : hit.normal;
                    return true;
                }
                point = origin;
                normal = -ahead.normalized;
                return false;
            }
        }

        // Places points of the sticker's plane (x to the car's right, y up, in game units
        // from the oval's centre) on the lid, in the sticker root's space.
        sealed class Placer
        {
            readonly Transform lid, root;
            readonly Surface surface;
            readonly float units;

            internal Placer(Transform lid, Transform root, Surface surface, float units)
            {
                this.lid = lid;
                this.root = root;
                this.surface = surface;
                this.units = units;
            }

            // The point on the lid at (x, y), moved off it by gap, and the surface normal there, both
            // in world space.
            internal bool World(float x, float y, float gap, out Vector3 position, out Vector3 normal)
            {
                Vector3 point;
                bool hit = surface.Cast(Above(x, y), out point, out normal);
                // The collider's normals are those of the mesh's flat faces; the mean of a few casts
                // around the point turns the letters smoothly along the curve.
                Vector3 sum = normal, p, n;
                for (int k = 0; k < 4; k++)
                {
                    float dx = k == 0 ? NormalSpread : k == 1 ? -NormalSpread : 0f;
                    float dy = k == 2 ? NormalSpread : k == 3 ? -NormalSpread : 0f;
                    if (surface.Cast(Above(x + dx, y + dy), out p, out n)) { sum += n; }
                }
                normal = sum.normalized;
                // Moved back along the car, the same for every point, so neighbouring points on
                // different faces stay together.
                position = point + Back() * gap;
                return hit;
            }

            Vector3 Above(float x, float y)
            {
                return LidCentre + (LidRight * x + LidUp * y) * units - LidFront * CastDistance;
            }

            Vector3 Back()
            {
                return (lid.TransformPoint(LidCentre - LidFront) - lid.TransformPoint(LidCentre)).normalized;
            }

            // The car's up in world space, along the lid.
            internal Vector3 Up(Vector3 normal)
            {
                Vector3 f = lid.TransformPoint(LidCentre + LidUp) - lid.TransformPoint(LidCentre);
                return (f - Vector3.Dot(f, normal) * normal).normalized;
            }

            internal Transform Root { get { return root; } }

            // True when the whole oval's edge lies on the lid.
            internal bool Covers(float a, float b)
            {
                for (int j = 0; j < Segments; j += 4)
                {
                    float th = 2f * Mathf.PI * j / Segments;
                    Vector3 p, n;
                    if (!World(a * Mathf.Cos(th), b * Mathf.Sin(th), 0f, out p, out n)) { return false; }
                }
                return true;
            }

            // An elliptic disc of polar rings following the lid, in the root's space, facing outwards.
            internal Mesh Disc(float a, float b, float gap, int rings, int segments)
            {
                var verts = new Vector3[1 + rings * segments];
                Vector3 p, n, n0;
                World(0f, 0f, gap, out p, out n0);
                verts[0] = root.InverseTransformPoint(p);
                for (int r = 1; r <= rings; r++)
                {
                    float f = (float)r / rings;
                    for (int j = 0; j < segments; j++)
                    {
                        float th = 2f * Mathf.PI * j / segments;
                        World(a * f * Mathf.Cos(th), b * f * Mathf.Sin(th), gap, out p, out n);
                        verts[1 + (r - 1) * segments + j] = root.InverseTransformPoint(p);
                    }
                }
                var tris = new List<int>(segments * 3 * (2 * rings - 1));
                for (int j = 0; j < segments; j++) { tris.Add(0); tris.Add(1 + j); tris.Add(1 + (j + 1) % segments); }
                for (int r = 1; r < rings; r++)
                {
                    int inner = 1 + (r - 1) * segments, outer = 1 + r * segments;
                    for (int j = 0; j < segments; j++)
                    {
                        int j1 = (j + 1) % segments;
                        tris.Add(inner + j); tris.Add(outer + j); tris.Add(outer + j1);
                        tris.Add(inner + j); tris.Add(outer + j1); tris.Add(inner + j1);
                    }
                }
                // Unity draws the side from which a triangle's corners run clockwise, the side its
                // cross product (b - a) x (c - a) points to: turn every triangle to face outwards.
                Vector3 up = root.InverseTransformDirection(n0);
                Vector3 c0 = Vector3.Cross(verts[tris[1]] - verts[tris[0]], verts[tris[2]] - verts[tris[0]]);
                if (Vector3.Dot(c0, up) < 0f)
                {
                    for (int i = 0; i < tris.Count; i += 3) { int x = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = x; }
                }
                Mesh mesh = new Mesh();
                mesh.name = "BootStickerDisc";
                mesh.vertices = verts;
                mesh.triangles = tris.ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // The three lines: sizes and heights in the oval, then one TextMesh per letter on the lid.
        sealed class Print
        {
            readonly Font font;
            readonly Material material;
            readonly float[] sizes = new float[3];
            readonly float[] heights = new float[3];

            internal Print(Font font, Material material)
            {
                this.font = font;
                this.material = material;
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
                if (material != null) { go.renderer.sharedMaterial = material; }
                go.renderer.castShadows = false;
                go.renderer.receiveShadows = false;
                return go;
            }

            // Size of a line at characterSize 1, measured on a TextMesh at the origin.
            Bounds Measure(string text)
            {
                GameObject go = NewText(text, Color.white, 1f);
                Bounds bounds = go.renderer.bounds;
                UnityEngine.Object.DestroyImmediate(go);
                if (bounds.size.x <= 0f || bounds.size.y <= 0f)
                {
                    bounds = new Bounds(Vector3.zero, new Vector3(text.Length * FontSize * PixelSize * 0.5f, FontSize * PixelSize * 0.8f, 0f));
                }
                return bounds;
            }

            // Advance of each letter at characterSize 1, in game units.
            float[] Advances(string text)
            {
                font.RequestCharactersInTexture(text, FontSize);
                var widths = new float[text.Length];
                for (int i = 0; i < text.Length; i++)
                {
                    CharacterInfo info;
                    widths[i] = font.GetCharacterInfo(text[i], out info, FontSize) ? info.width * PixelSize : Measure(text[i].ToString()).size.x;
                }
                return widths;
            }

            // "Nora's Mods" centred, as large as its share of the oval allows; "Powered By" above and
            // "Cheater Edition" below at one common size, the largest for which both fit between it
            // and the oval's edge (computed for the longest bottom line, "Cheater Edition", so the size
            // does not depend on which one is shown); the bottom line shown sets only its own height.
            internal void Layout(float ia, float ib, string bottomLine)
            {
                Bounds top = Measure(Lines[0]), main = Measure(Lines[1]), bottom = Measure(Lines[2]), shown = Measure(bottomLine);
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
                // Heights of the lines' centres; each letter's TextMesh is centred on the line's box
                // as the whole line's is, so the ink's offset in that box is taken from the line.
                heights[0] = mainHalf + gap + top.size.y * small / 2f - top.center.y * small;
                heights[1] = -main.center.y * f;
                heights[2] = -(mainHalf + gap + bottom.size.y * small / 2f) - shown.center.y * small;
                AutoBootSticker.Report(Level.Debug, "text: main " + f.ToString("0.000") + ", lines above/below " + small.ToString("0.000"));
            }

            static bool Inside(float x, float y, float ea, float eb)
            {
                return (x * x) / (ea * ea) + (y * y) / (eb * eb) <= 1f;
            }

            internal void Place(int line, string text, Color color, Placer placer, Transform root, int layer)
            {
                float size = sizes[line];
                float[] adv = Advances(text);
                float total = 0f;
                foreach (float w in adv) { total += w * size; }
                float x = -total / 2f;
                for (int i = 0; i < text.Length; i++)
                {
                    float w = adv[i] * size;
                    if (text[i] != ' ')
                    {
                        Vector3 p, n;
                        placer.World(x + w / 2f, heights[line], PrintGap, out p, out n);
                        GameObject go = NewText(text[i].ToString(), color, size);
                        go.layer = layer;
                        // A TextMesh reads from its -z side: -z outwards, its up to the car's up,
                        // so it reads from behind the car.
                        go.transform.position = p;
                        go.transform.rotation = Quaternion.LookRotation(-n, placer.Up(n));
                        go.transform.parent = root;
                    }
                    x += w;
                }
            }
        }
    }

    // On the sticker's root: frees its own meshes and materials with it.
    public class BootStickerOwner : MonoBehaviour
    {
        public List<UnityEngine.Object> Owned;

        void OnDestroy()
        {
            if (Owned == null) { return; }
            foreach (UnityEngine.Object o in Owned) { if (o != null) { Destroy(o); } }
        }
    }
}
