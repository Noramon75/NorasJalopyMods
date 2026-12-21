using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: the boxes of a border post. "border zone" prints each post's zone: its
    // state, whether its frame comes from the barrier's arm, the zone box's extent from the gate,
    // the last edge that re-armed it, and where the car and the player stand in the zone's frame.
    //
    // "border box <box> <action> [values]" works on the boxes of the post nearest the player;
    // box is zone, search, check, or all (the default for the values). The check box (the post's
    // trigger) is purple, the zone box brown, the search box yellow: see-through cubes without a
    // collider, the zone and search box as high as the check box. They follow the tuning values
    // (border tune) and the per-post boxes at once, and so does the switch Border boxes shown
    // (BigBorderBoxes), which draws every kind that the command has not hidden. Actions: show and
    // hide (the display), reset (the derived box again), back, front, left, right (an edge, in
    // metres from the gate; left and right of the driving direction), move (a shift). Edges and
    // move apply to the zone and search box only; the check box is the game's trigger.
        internal static class DevBorderZone
    {
        static bool show;
        // Which kinds are drawn: check, zone, search.
        static readonly bool[] kinds = { true, true, true };
        static readonly Dictionary<int, GameObject[]> boxes = new Dictionary<int, GameObject[]>();
        static readonly Color[] colours =
        {
            new Color(0.6f, 0.2f, 0.9f, 0.35f),
            new Color(0.55f, 0.3f, 0.1f, 0.35f),
            new Color(1f, 0.85f, 0.1f, 0.15f),
        };
        static readonly string[] names = { "check box", "zone box", "search box" };
        static Material[] materials;
        static RigidbodyController player;

        internal static bool Showing { get { return show || BigBorderBoxes.On; } }

        internal static string Run(string[] a)
        {
            return a.Length == 1 ? Describe() : DevHelp.Usage("border zone");
        }

        static int Kind(string word)
        {
            switch (word.ToLowerInvariant())
            {
                case "check": case "purple": return 0;
                case "zone": case "brown": return 1;
                case "search": case "yellow": return 2;
                default: return -1;
            }
        }

        // border box [zone|search|check|all [show|hide|reset|back|front|left|right <m>|move <forward m> <left m>]]
        internal static string Box(string[] a)
        {
            string usage = DevHelp.Usage("border box");
            int kind = -1;
            if (a.Length >= 2)
            {
                kind = a[1].ToLowerInvariant() == "all" ? 3 : Kind(a[1]);
                if (kind < 0) { return usage; }
            }
            string act = a.Length >= 3 ? a[2].ToLowerInvariant() : "";
            int values = act == "move" ? 2 : Edge(act) >= 0 ? 1 : 0;
            if (a.Length != (a.Length >= 3 ? 3 + values : a.Length)) { return usage; }

            BorderLogic border = Nearest();
            if (border == null) { return "no border post here"; }
            HelperBorderBoxes.Frame f = HelperBorderBoxes.Of(border);
            if (f == null) { return border.name + ": no gate"; }
            if (kind < 0) { kind = 3; }
            bool set = false;
            if (act == "show" || act == "hide")
            {
                bool on = act == "show";
                for (int i = 0; i < 3; i++) { if (kind == 3 || kind == i) { kinds[i] = on; } }
                if (kind == 3) { show = on; } else if (on) { show = true; }
                set = true;
            }
            else if (act == "reset")
            {
                if (kind == 0) { return "refused: the check box is the game's trigger; there is nothing to reset"; }
                if (kind == 3 || kind == 1) { f.zone = null; }
                if (kind == 3 || kind == 2) { f.search = null; }
                set = true;
            }
            else if (act != "")
            {
                bool move = act == "move";
                if (!move && Edge(act) < 0) { return usage; }
                if (kind == 0) { return "refused: the check box is the game's trigger; its size is not changed here"; }
                if (kind == 3) { return "refused: " + act + " needs one box, zone or search"; }
                float m1, m2 = 0f;
                if (!float.TryParse(a[3], NumberStyles.Float, CultureInfo.InvariantCulture, out m1)) { return usage; }
                if (move && !float.TryParse(a[4], NumberStyles.Float, CultureInfo.InvariantCulture, out m2)) { return usage; }
                float[] box = kind == 1 ? f.Zone : (float[])f.Search.Clone();
                float u = m1 * 2.5f;
                if (move) { box[0] += u; box[1] += u; box[2] += m2 * 2.5f; box[3] += m2 * 2.5f; }
                else
                {
                    int edge = Edge(act);
                    box[edge] = edge == 0 || edge == 2 ? -u : u;
                }
                if (box[0] >= box[1] || box[2] >= box[3]) { return "refused: the box would have no size"; }
                if (kind == 1) { f.zone = box; } else { f.search = box; }
                set = true;
            }
            return DescribeBox(border, f, kind, set);
        }

        // The index of an edge's word in a box's four values: back, front, right, left.
        static int Edge(string word)
        {
            switch (word)
            {
                case "back": return 0;
                case "front": return 1;
                case "right": return 2;
                case "left": return 3;
                default: return -1;
            }
        }

        internal static BorderLogic Nearest()
        {
            Player.Controller(ref player);
            return Nearest(player != null ? player.transform.position : Vector3.zero);
        }

        // The post nearest a point.
        internal static BorderLogic Nearest(Vector3 at)
        {
            BorderLogic best = null;
            float bestD = float.MaxValue;
            foreach (BorderLogic b in Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                float d = (b.transform.position - at).sqrMagnitude;
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        static string DescribeBox(BorderLogic border, HelperBorderBoxes.Frame f, int kind, bool changed)
        {
            float yaw = Mathf.Atan2(f.nx, f.nz) * Mathf.Rad2Deg;
            if (yaw < 0f) { yaw += 360f; }
            var sb = new StringBuilder(f.key + " (" + border.name + "), driving direction " + yaw.ToString("0", CultureInfo.InvariantCulture)
                + " degrees (0 = +z, 90 = +x), metres from the gate (back: before it, front: beyond it, left/right of the driving direction)"
                + (changed ? ", now:" : ":"));
            if (kind == 3 || kind == 1) { sb.Append("\n  zone box (brown, ").Append(Shown(1)).Append(")").Append(f.zone != null ? ", set" : ", derived").Append(": ").Append(Edges(f.Zone)); }
            if (kind == 3 || kind == 2) { sb.Append("\n  search box (yellow, ").Append(Shown(2)).Append(")").Append(f.search != null ? ", set" : ", derived").Append(": ").Append(Edges(f.Search)); }
            Collider c = border.collider;
            if ((kind == 3 || kind == 0) && c != null) { sb.Append("\n  check box (purple, ").Append(Shown(0)).Append(", the game's trigger): ").Append(Size(c)); }
            if (kind == 3) { sb.Append("\n  window at ").Append(M(f.windowAlong)).Append(" along"); }
            return sb.ToString();
        }

        static string Shown(int kind)
        {
            return Showing && kinds[kind] ? "shown" : "hidden";
        }

        static string Edges(float[] b)
        {
            return "back " + M(-b[0]) + " front " + M(b[1]) + " right " + M(-b[2]) + " left " + M(b[3])
                + " (" + M(b[1] - b[0]) + " long, " + M(b[3] - b[2]) + " wide)";
        }

        static string Size(Collider c)
        {
            var cube = c as BoxCollider;
            Vector3 s = c.bounds.size;
            if (cube != null)
            {
                Vector3 l = cube.transform.lossyScale;
                s = new Vector3(cube.size.x * Mathf.Abs(l.x), cube.size.y * Mathf.Abs(l.y), cube.size.z * Mathf.Abs(l.z));
            }
            return M(s.x) + " x " + M(s.z) + ", " + M(s.y) + " high";
        }

        static string Describe()
        {
            var sb = new StringBuilder("border zone " + (BigBorderZone.On ? "on" : "off") + ", boxes " + (Showing ? "shown" : "hidden")
                + ", zone box: beyond the gate " + M(HelperBorderTuning.ZoneFarEdge) + ", behind the window " + M(HelperBorderTuning.ZoneBackBehindWindow)
                + ", from the window's side " + M(HelperBorderTuning.ZoneLaneFromWindow) + " into the lane"
                + "; search box half " + M(HelperBorderTuning.GroundSearchHalf) + " (m)");
            GameObject car = Scene.CarObject();
            Player.Controller(ref player);
            foreach (BorderLogic b in Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                BigBorderZone.Post post = BigBorderZone.Of(b);
                HelperBorderBoxes.Frame f = HelperBorderBoxes.Of(b);
                sb.Append("\n  ").Append(b.name).Append(b.isReturnBorder ? " (return)" : "").Append(": ");
                if (f == null) { sb.Append("no gate"); continue; }
                sb.Append(post != null ? post.state.ToString() : "not watched")
                    .Append(f.fromArm ? ", direction from the barrier's arm" : ", direction from the window to the gate")
                    .Append(f.zone != null ? ", zone box set" : f.WindowSideKnown ? "" : ", window on the gate's line: zone box centred on the gate")
                    .Append(", along ").Append(M(f.MinAlong)).Append("..").Append(M(f.MaxAlong))
                    .Append(" side ").Append(M(f.MinSide)).Append("..").Append(M(f.MaxSide))
                    .Append(" window at ").Append(M(f.windowAlong)).Append(" side ").Append(M(f.windowSide));
                if (post != null)
                {
                    sb.Append(", re-armed ").Append(post.rearms);
                    if (post.lastWho != BigBorderZoneRules.Who.None) { sb.Append(" (last: ").Append(post.lastWho == BigBorderZoneRules.Who.Car ? "car" : "player").Append(" by the ").Append(post.lastEdge.ToString().ToLowerInvariant()).Append(" edge)"); }
                    if (post.closePending) { sb.Append(", barrier waits to close"); }
                }
                if (car != null) { sb.Append(", car ").Append(Where(f, car.transform.position)); }
                if (player != null) { sb.Append(", player ").Append(Where(f, player.transform.position)); }
            }
            return sb.ToString();
        }

        // A position in the zone's frame in metres: along (+ beyond the gate) and to the left.
        internal static string Where(HelperBorderBoxes.Frame f, Vector3 p)
        {
            float along, side;
            BigBorderZoneRules.Local(p.x, p.z, f.gx, f.gz, f.nx, f.nz, out along, out side);
            BigBorderZoneRules.Edge edge = BigBorderZoneRules.Outside(along, side, f.MinAlong, f.MaxAlong, f.MinSide, f.MaxSide);
            return "along " + M(along) + " side " + M(side) + (edge == BigBorderZoneRules.Edge.None ? " inside" : " beyond the " + edge.ToString().ToLowerInvariant() + " edge");
        }

        // The places of "tp ... borderbox <where>" and "car glide borderbox <where>": a distance along
        // the driving direction from the gate (units); across it, the car on DriveSide and the player
        // on the zone box's middle line.
        internal const string Places = "inside, behind, farbehind, window, gate, ahead";

        internal static bool PlaceAlong(HelperBorderBoxes.Frame f, string where, out float along)
        {
            switch (where)
            {
                case "inside": along = f.MinAlong + 2.5f; return true;
                case "behind": along = f.MinAlong - 5f; return true;
                case "farbehind": along = f.MinAlong - 25f; return true;
                case "window": along = f.windowAlong; return true;
                case "gate": along = 0f; return true;
                case "ahead": along = f.MaxAlong + 5f; return true;
                default: along = 0f; return false;
            }
        }

        // The line of the car's middle on its way to the post, as a side value in the frame (units,
        // left of the driving direction positive): the car's side towards the booth on the middle
        // line of the check box (the game's trigger, which starts the border check), the car beside
        // it in the lane, so it covers half of the trigger without touching the booth; never closer
        // to the booth than the window plane. The zone box's middle line can miss the trigger.
        // Without a trigger or a window side: the zone box's middle line.
        internal static float DriveSide(BorderLogic post, HelperBorderBoxes.Frame f, float carHalf)
        {
            Collider c = post.collider;
            if (c == null || !c.isTrigger || !f.WindowSideKnown) { return f.LaneMiddle; }
            float along, middle;
            Vector3 m = c.bounds.center;
            BigBorderZoneRules.Local(m.x, m.z, f.gx, f.gz, f.nx, f.nz, out along, out middle);
            // The lane lies from the window towards the gate's line (BigBorderZoneRules.ZoneBox).
            float toLane = f.windowSide > 0f ? -1f : 1f;
            float boothSide = Mathf.Max(toLane * middle, toLane * f.windowSide);
            return toLane * (boothSide + carHalf);
        }

        internal static string M(float units)
        {
            return (units / 2.5f).ToString("0.0", CultureInfo.InvariantCulture);
        }

        // From BorderUpdate.Tick, every frame for every post: the post's boxes while they are shown.
        internal static void Draw(BorderLogic border)
        {
            int id = border.GetInstanceID();
            GameObject[] set;
            boxes.TryGetValue(id, out set);
            HelperBorderBoxes.Frame f = Showing ? HelperBorderBoxes.Of(border) : null;
            if (f == null)
            {
                if (set != null && set[0] != null && set[0].activeSelf) { foreach (GameObject box in set) { if (box != null) { box.SetActive(false); } } }
                return;
            }
            if (set == null || set[0] == null)
            {
                set = new GameObject[3];
                for (int i = 0; i < 3; i++) { set[i] = NewBox(border.name + " " + names[i], i); }
                boxes[id] = set;
            }
            for (int i = 0; i < 3; i++) { if (set[i].activeSelf != kinds[i]) { set[i].SetActive(kinds[i]); } }

            var n = new Vector3(f.nx, 0f, f.nz);
            var left = new Vector3(-f.nz, 0f, f.nx);
            Quaternion aligned = Quaternion.LookRotation(n);
            var gate = new Vector3(f.gx, f.gy, f.gz);

            // Check box: the trigger collider as it stands in the scene. The zone and search box
            // take its height and its middle's height.
            Collider c = border.collider;
            float height = 5f, middle = f.gy;
            if (c != null)
            {
                height = c.bounds.size.y;
                middle = c.bounds.center.y;
                var cube = c as BoxCollider;
                if (cube != null)
                {
                    Vector3 s = cube.transform.lossyScale;
                    Place(set[0], cube.transform.TransformPoint(cube.center), cube.transform.rotation,
                        new Vector3(cube.size.x * Mathf.Abs(s.x), cube.size.y * Mathf.Abs(s.y), cube.size.z * Mathf.Abs(s.z)));
                }
                else { Place(set[0], c.bounds.center, Quaternion.identity, c.bounds.size); }
            }
            else if (set[0].activeSelf) { set[0].SetActive(false); }

            // Zone box: the lane. Search box: around the post.
            PlaceBox(set[1], f.Zone, gate, n, left, aligned, middle, height);
            PlaceBox(set[2], f.Search, gate, n, left, aligned, middle, height);
        }

        static void PlaceBox(GameObject box, float[] e, Vector3 gate, Vector3 n, Vector3 left, Quaternion aligned, float middle, float height)
        {
            Vector3 at = gate + n * ((e[0] + e[1]) / 2f) + left * ((e[2] + e[3]) / 2f);
            at.y = middle;
            Place(box, at, aligned, new Vector3(e[3] - e[2], height, e[1] - e[0]));
        }

        static void Place(GameObject box, Vector3 at, Quaternion rotation, Vector3 size)
        {
            box.transform.position = at;
            box.transform.rotation = rotation;
            box.transform.localScale = size;
        }

        static GameObject NewBox(string name, int kind)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(box.GetComponent(typeof(Collider)));
            box.name = "NorasJalopyMods " + name;
            var r = (Renderer)box.GetComponent(typeof(Renderer));
            r.castShadows = false;
            r.receiveShadows = false;
            if (materials == null) { materials = new Material[3]; }
            if (materials[kind] == null) { materials[kind] = new Material(Shader.Find("Transparent/Diffuse")) { color = colours[kind] }; }
            r.sharedMaterial = materials[kind];
            return box;
        }
    }
}
