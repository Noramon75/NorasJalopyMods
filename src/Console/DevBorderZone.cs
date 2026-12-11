using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: the boxes of Border zone (BigBorderZone). "world borderzone" prints each
    // post's zone: its state, whether the box was taken at a check or only guessed from the
    // trigger, the last edge that re-armed it, and where the car and the player stand in the zone's
    // frame. "world borderzone show|hide" draws the boxes as see-through cubes without a collider,
    // coloured by state; they follow the tuning values (world bordertune) at once.
    internal static class DevBorderZone
    {
        const float Height = 10f;
        static bool show;
        static readonly Dictionary<int, GameObject> boxes = new Dictionary<int, GameObject>();
        static readonly Dictionary<BigBorderZoneRules.State, Material> materials = new Dictionary<BigBorderZoneRules.State, Material>();
        static RigidbodyController player;

        internal static string Run(string[] a)
        {
            if (a.Length == 2)
            {
                string act = a[1].ToLowerInvariant();
                if (act != "show" && act != "hide") { return DevHelp.Usage("world borderzone"); }
                show = act == "show";
                if (!show) { foreach (GameObject box in boxes.Values) { if (box != null) { box.SetActive(false); } } }
            }
            else if (a.Length != 1) { return DevHelp.Usage("world borderzone"); }
            return Describe();
        }

        static string Describe()
        {
            var sb = new StringBuilder("border zone " + (BigBorderZone.On ? "on" : "off") + ", boxes " + (show ? "shown" : "hidden")
                + ", near " + M(HelperBorderTuning.ZoneNearEdge) + " far " + M(HelperBorderTuning.ZoneFarEdge) + " half width " + M(HelperBorderTuning.ZoneHalfWidth) + " (m)");
            GameObject car = Scene.CarObject();
            Player.Controller(ref player);
            foreach (BorderLogic b in Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                BigBorderZone.Post post = BigBorderZone.Of(b);
                sb.Append("\n  ").Append(b.name).Append(b.isReturnBorder ? " (return)" : "").Append(": ");
                if (post == null) { sb.Append("not watched"); continue; }
                sb.Append(post.state).Append(post.known ? (post.measured ? ", zone from a check" : ", zone guessed") : ", no zone")
                    .Append(", re-armed ").Append(post.rearms);
                if (post.lastWho != BigBorderZoneRules.Who.None) { sb.Append(" (last: ").Append(post.lastWho == BigBorderZoneRules.Who.Car ? "car" : "player").Append(" by the ").Append(post.lastEdge.ToString().ToLowerInvariant()).Append(" edge)"); }
                if (post.closePending) { sb.Append(", barrier waits to close"); }
                if (post.restartPending) { sb.Append(", check restarts when seated in the trigger"); }
                if (!post.known) { continue; }
                if (car != null) { sb.Append(", car ").Append(Where(post, car.transform.position)); }
                if (player != null) { sb.Append(", player ").Append(Where(post, player.transform.position)); }
            }
            return sb.ToString();
        }

        // A position in the zone's frame in metres: along (+ beyond the gate) and to the left.
        static string Where(BigBorderZone.Post post, Vector3 p)
        {
            float along, side;
            BigBorderZoneRules.Local(p.x, p.z, post.px, post.pz, post.nx, post.nz, out along, out side);
            BigBorderZoneRules.Edge edge = BigBorderZoneRules.Outside(along, side, HelperBorderTuning.ZoneNearEdge, HelperBorderTuning.ZoneFarEdge, HelperBorderTuning.ZoneHalfWidth);
            return "along " + M(along) + " side " + M(side) + (edge == BigBorderZoneRules.Edge.None ? " inside" : " beyond the " + edge.ToString().ToLowerInvariant() + " edge");
        }

        static string M(float units)
        {
            return (units / 2.5f).ToString("0.0", CultureInfo.InvariantCulture);
        }

        // From BigBorderZone.Watch, every frame for every post.
        internal static void Draw(BorderLogic border, BigBorderZone.Post post)
        {
            int id = border.GetInstanceID();
            GameObject box;
            boxes.TryGetValue(id, out box);
            if (!show || !post.known)
            {
                if (box != null && box.activeSelf) { box.SetActive(false); }
                return;
            }
            if (box == null)
            {
                box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(box.GetComponent(typeof(Collider)));
                box.name = "NorasJalopyMods border zone " + border.name;
                Renderer r = (Renderer)box.GetComponent(typeof(Renderer));
                r.castShadows = false;
                r.receiveShadows = false;
                boxes[id] = box;
            }
            if (!box.activeSelf) { box.SetActive(true); }
            float near = HelperBorderTuning.ZoneNearEdge, far = HelperBorderTuning.ZoneFarEdge, half = HelperBorderTuning.ZoneHalfWidth;
            var n = new Vector3(post.nx, 0f, post.nz);
            box.transform.position = new Vector3(post.px, post.py, post.pz) + n * ((far - near) / 2f);
            box.transform.rotation = Quaternion.LookRotation(n);
            box.transform.localScale = new Vector3(2f * half, Height, near + far);
            ((Renderer)box.GetComponent(typeof(Renderer))).sharedMaterial = Paint(post.state);
        }

        static Material Paint(BigBorderZoneRules.State state)
        {
            Material m;
            if (materials.TryGetValue(state, out m) && m != null) { return m; }
            Color c;
            switch (state)
            {
                case BigBorderZoneRules.State.Checking: c = new Color(1f, 0.8f, 0.1f, 0.25f); break;
                case BigBorderZoneRules.State.Released: c = new Color(0.1f, 0.9f, 0.2f, 0.25f); break;
                case BigBorderZoneRules.State.Done: c = new Color(0.2f, 0.4f, 1f, 0.2f); break;
                case BigBorderZoneRules.State.Returned: c = new Color(1f, 0.2f, 0.1f, 0.3f); break;
                default: c = new Color(0.8f, 0.8f, 0.8f, 0.2f); break;
            }
            m = new Material(Shader.Find("Transparent/Diffuse")) { color = c };
            materials[state] = m;
            return m;
        }
    }
}
