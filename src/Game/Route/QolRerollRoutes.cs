using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Routes can be rerolled (QoL > Route): a die on the travel book's route page; a
    // click on it rolls the three routes anew. In the game the only reroll is the direction switch
    // ("head back", MapRelay route 8, which calls MapLogic.ChangeMap1/ChangeMap2), and that switch
    // refuses in Berlin (no way back) and has nothing to switch to in Istanbul (no way on).
    //
    // The roll is the game's own: RouteGenerator.RouteDistances, which rolls the lengths and runs
    // the chain behind it (GetRoadCondition, GetPrecipitation, GetRoute1..3: road, weather, stop-off,
    // the segment lists, and the page's distance texts and weather and road icons). The stop-off
    // icons are set as ChangeMap1/2 set them after their roll. The route lines drawn on the map
    // while the cursor is on a route text are picked by length (MapRelay.SetRouteToMap and
    // SetReturnRouteToMap, which BedLogic calls each morning after its roll); the direction switch
    // leaves the old ones, the die picks them again for the current direction.
    //
    // The die is shown only while the mod is on, the book is open on its route page (route text 1
    // active: MapLogic switches the route texts off on the other pages, on closing, and in Istanbul
    // on the way on), and no route is chosen (RouteGenerator.routeGenerated, set by
    // MapRelay.LockMap). It takes the clicks as the route texts do: the book frees the cursor while
    // it is open, Unity sends OnMouseEnter/OnMouseExit to the collider under it, and a highlighted
    // control acts on Fire1 or on the two keys MapRelay.Update also checks
    // (mainMenu.assignedInputStrings[16], [17]). Like a route text it is drawn black and turns white
    // under the cursor. The component sits on the RouteGenerator object (attached from SceneStart)
    // and checks the switch every frame, so the mod applies at once.
    public class QolRerollRoutes : MonoBehaviour
    {
        internal const string DiceName = "NJM_RerollDice";
        // Die size against the spacing of the route lines, and its tilt in degrees.
        const float SizeOfLine = 0.45f;
        // Die centre from the middle route text's pivot, in line spacings.
        const float RightOfText = 3f;
        const float BelowText = 0.3f;
        const float Tilt = 12f;

        static readonly ModSwitch on = new ModSwitch(ModKeys.RerollRoutes);

        RouteGenerator generator;
        MapLogic map;
        RerollDice dice;
        bool failed;

        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.GetComponent(typeof(QolRerollRoutes)) != null) { return; }
            QolRerollRoutes c = rg.gameObject.AddComponent(typeof(QolRerollRoutes)) as QolRerollRoutes;
            c.generator = rg;
        }

        void Update()
        {
            try { Tick(); }
            catch (System.Exception e) { Log(Level.Error, "reroll routes: " + e.Message); Show(false); enabled = false; }
        }

        void Tick()
        {
            bool show = on.On && Usable();
            if (show && dice == null && !failed) { Create(); }
            Show(show);
        }

        // The route page is open and no route is chosen.
        bool Usable()
        {
            if (generator == null || generator.routeGenerated) { return false; }
            if (map == null) { map = generator.mapObject == null ? null : generator.mapObject.GetComponent(typeof(MapLogic)) as MapLogic; }
            if (map == null || !map.isBookOpen || generator.mapText1 == null || !generator.mapText1.activeInHierarchy) { return false; }
            MapRelay first = generator.mapText1.GetComponent(typeof(MapRelay)) as MapRelay;
            return first != null && !first.mapIsLocked;
        }

        void Show(bool show)
        {
            if (dice == null || dice.gameObject.activeSelf == show) { return; }
            if (!show) { dice.Highlight(false); }
            dice.gameObject.SetActive(show);
        }

        // The die beside the route texts, in their plane and their parent, so it moves with the book.
        void Create()
        {
            failed = true;
            Transform t1 = Text(generator.mapText1), t2 = Text(generator.mapText2), t3 = Text(generator.mapText3);
            if (t1 == null || t2 == null || t3 == null)
            {
                Log(Level.Warn, "Routes can be rerolled: the route texts of the travel book are missing");
                return;
            }
            Shader shader = Shader.Find("Unlit/Transparent Colored");
            if (shader == null)
            {
                Log(Level.Warn, "Routes can be rerolled: shader Unlit/Transparent Colored not found");
                return;
            }
            // The scene's spacing of the route texts (BigTimeTrialRules.Book.RouteSpacing local units),
            // not their current distance: Time trial moves route 1 up while its record line is shown.
            float line = BigTimeTrialRules.Book.RouteSpacing * t2.lossyScale.y;
            if (line <= 0f) { return; }
            float size = line * SizeOfLine;
            GameObject go = new GameObject(DiceName);
            go.layer = t1.gameObject.layer;
            go.transform.parent = t1.parent;
            go.transform.rotation = t1.rotation * Quaternion.AngleAxis(Tilt, Vector3.forward);
            go.transform.position = DicePosition(t2, line);
            Vector3 parentScale = t1.parent != null ? t1.parent.lossyScale : Vector3.one;
            go.transform.localScale = new Vector3(size / NonZero(parentScale.x), size / NonZero(parentScale.y), size / NonZero(parentScale.z));
            MeshFilter filter = go.AddComponent(typeof(MeshFilter)) as MeshFilter;
            filter.sharedMesh = Quad();
            MeshRenderer renderer = go.AddComponent(typeof(MeshRenderer)) as MeshRenderer;
            renderer.sharedMaterial = new Material(shader) { mainTexture = Face() };
            renderer.castShadows = false;
            renderer.receiveShadows = false;
            BoxCollider box = go.AddComponent(typeof(BoxCollider)) as BoxCollider;
            box.size = new Vector3(1f, 1f, 0.1f);
            // Set up as the route texts are: a trigger with a kinematic rigidbody of its own. The book
            // hangs below the player's camera inside the car's hierarchy; without its own rigidbody
            // the collider would join the car's (FrameHolder) and Unity would send the mouse
            // messages to the car's object instead of the die.
            box.isTrigger = true;
            Rigidbody body = go.AddComponent(typeof(Rigidbody)) as Rigidbody;
            body.isKinematic = true;
            body.useGravity = false;
            dice = go.AddComponent(typeof(RerollDice)) as RerollDice;
            dice.owner = this;
            dice.mesh = filter.sharedMesh;
            dice.Highlight(false);
            go.SetActive(false);
            failed = false;
            Log(Level.Debug, "Routes can be rerolled: die at " + go.transform.localPosition.ToString("F3") + " under " + (t1.parent != null ? t1.parent.name : "none") + ", size " + size.ToString("0.###"));
        }

        // On the right page in the free space right of the middle route: the route texts start at
        // their pivot and, with their distance line and icons, end within about two line spacings
        // of it (German "350 Kilometer" is the longest); a little in front of the page.
        static Vector3 DicePosition(Transform t2, float line)
        {
            return t2.position + t2.right * line * RightOfText - t2.up * line * BelowText - t2.forward * line * 0.05f;
        }

        static Transform Text(GameObject text)
        {
            return text == null ? null : text.transform;
        }

        static float NonZero(float v) { return Mathf.Abs(v) < 0.0001f ? 1f : v; }

        // The game's roll, the stop-off icons as ChangeMap1/2 set them, the drawn route lines for
        // the current direction, and the page sound of the direction switch.
        internal void Roll()
        {
            if (!on.On || !Usable()) { return; }
            generator.RouteDistances();
            MapRelay[] relays = new MapRelay[3];
            GameObject[] texts = { generator.mapText1, generator.mapText2, generator.mapText3 };
            int[] stopOffs = { generator.route1StopOff, generator.route2StopOff, generator.route3StopOff };
            for (int i = 0; i < 3; i++)
            {
                MapRelay relay = texts[i] == null ? null : texts[i].GetComponent(typeof(MapRelay)) as MapRelay;
                relays[i] = relay;
                if (relay == null) { continue; }
                StopOffIcon(relay, stopOffs[i]);
                RouteLines(relay);
            }
            if (map.audio != null && map.audioPageTurn != null) { map.audio.PlayOneShot(map.audioPageTurn, 1f); }
            Log(Level.Info, "Routes can be rerolled: routes rolled anew, " + Length(relays[0]) + ", " + Length(relays[1]) + ", " + Length(relays[2]) + " segments");
        }

        void StopOffIcon(MapRelay relay, int stopOff)
        {
            if (relay.fuelIcon == null) { return; }
            if (relay.distance <= 3) { relay.fuelIcon.SetActive(false); return; }
            relay.fuelIcon.SetActive(true);
            if (map.stopOffIcons != null && stopOff >= 0 && stopOff < map.stopOffIcons.Length && relay.fuelIcon.renderer != null)
            {
                relay.fuelIcon.renderer.material = map.stopOffIcons[stopOff];
            }
        }

        // SetRouteToMap destroys the shown line (spawnedRoute, the outward one while driving out)
        // and makes the new one the shown one; SetReturnRouteToMap only replaces routeHolder2, so the
        // old line home is destroyed here and the new one shown, as ChangeMap1 shows it.
        void RouteLines(MapRelay relay)
        {
            if (!generator.drivingTowardsHome)
            {
                if (generator.routeLevel < 6) { relay.SetRouteToMap(); }
                return;
            }
            if (generator.routeLevel <= 0) { return; }
            GameObject old = relay.routeHolder2;
            relay.SetReturnRouteToMap();
            if (old != null && old != relay.routeHolder2) { Destroy(old); }
            relay.spawnedRoute = relay.routeHolder2;
        }

        static string Length(MapRelay relay)
        {
            return relay == null ? "?" : relay.distance.ToString();
        }

        // A unit quad in the XY plane, facing -Z as a TextMesh does; its vertex colours carry the
        // ink colour (Unlit/Transparent Colored multiplies the texture by them).
        static Mesh Quad()
        {
            Mesh mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.colors = new[] { Color.black, Color.black, Color.black, Color.black };
            mesh.RecalculateBounds();
            return mesh;
        }

        // A die's five face drawn as ink: a rounded square outline and five pips, white with alpha.
        static Texture2D Face()
        {
            const int n = 64;
            const float half = n / 2f;
            const float corner = 12f, edge = 31f, stroke = 4.5f, pip = 6f, pipOffset = 15f;
            Texture2D tex = new Texture2D(n, n, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Vector2[] pips = { Vector2.zero, new Vector2(-pipOffset, -pipOffset), new Vector2(pipOffset, -pipOffset), new Vector2(-pipOffset, pipOffset), new Vector2(pipOffset, pipOffset) };
            Color[] pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    // Signed distance to the rounded square's edge (negative inside).
                    float qx = Mathf.Abs(p.x) - (edge - corner), qy = Mathf.Abs(p.y) - (edge - corner);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - corner;
                    float ink = Mathf.Clamp01(stroke / 2f + 0.5f - Mathf.Abs(outside + stroke / 2f));
                    foreach (Vector2 c in pips) { ink = Mathf.Max(ink, Mathf.Clamp01(pip + 0.5f - (p - c).magnitude)); }
                    pixels[y * n + x] = new Color(1f, 1f, 1f, ink);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }

    // The die on the route page: hover and click as on a route text (MapRelay).
    public class RerollDice : MonoBehaviour
    {
        // The route texts' hover colour (MapRelay.OnMouseEnter sets 15, 15, 15: white).
        static readonly Color HoverColor = Color.white;

        internal QolRerollRoutes owner;
        internal Mesh mesh;
        bool highlighted;
        mainMenu menu;

        void OnMouseEnter() { Highlight(true); }

        void OnMouseExit() { Highlight(false); }

        internal void Highlight(bool on)
        {
            highlighted = on;
            if (mesh == null) { return; }
            Color c = on ? HoverColor : Color.black;
            mesh.colors = new[] { c, c, c, c };
        }

        void Update()
        {
            if (!highlighted || owner == null) { return; }
            if (Input.GetButtonDown("Fire1") || Key(16) || Key(17)) { Trigger(); }
        }

        bool Key(int index)
        {
            if (menu == null && Camera.main != null) { menu = Camera.main.GetComponent(typeof(mainMenu)) as mainMenu; }
            string[] keys = menu == null ? null : menu.assignedInputStrings;
            if (keys == null || index >= keys.Length || string.IsNullOrEmpty(keys[index])) { return false; }
            try { return Input.GetKeyDown(keys[index]); }
            catch (System.ArgumentException) { return false; }
        }

        // The click; also the message an object's click sends (Trigger), as the game's controls take it.
        public void Trigger()
        {
            if (owner == null) { return; }
            try { owner.Roll(); }
            catch (System.Exception e) { Log(Level.Error, "reroll routes: " + e.Message); }
        }
    }
}
