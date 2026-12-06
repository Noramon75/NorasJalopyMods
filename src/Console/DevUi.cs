using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // uidump: the layout of the game's menus, for building pages of their own into them. Lists every
    // GameObject and GameObject[] field of the pause menu (mainMenu, on the main camera) or of the
    // title screen's options book (MainMenuBook), each object with its children down to two levels:
    // active state, local position, size and depth of its NGUI widget, its rectangle on the screen
    // in pixels from the bottom left (the bars at the top and bottom of the pause screen are the
    // eyelids, listed with their screen rectangles too), component types, and a label's text.
    internal static class DevUi
    {
        const int ChildDepth = 2;

        internal static string Dump(string[] a)
        {
            string which = a.Length > 1 ? a[1].ToLowerInvariant() : null;
            var sb = new StringBuilder("screen " + Screen.width + "x" + Screen.height);
            UnityEngine.Object root = UnityEngine.Object.FindObjectOfType(typeof(UIRoot));
            if (root != null) { sb.Append(", UIRoot ").Append(Fields(root)); }
            if (which == null) { which = UnityEngine.Object.FindObjectOfType(typeof(MainMenuBook)) != null ? "title" : "pause"; }
            object owner;
            if (which == "title") { owner = UnityEngine.Object.FindObjectOfType(typeof(MainMenuBook)); }
            else if (which == "pause") { owner = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)); }
            else { return DevHelp.Usage("ui dump"); }
            if (owner == null) { return sb.Append("\nno ").Append(which == "title" ? "MainMenuBook" : "mainMenu").Append(" in this scene").ToString(); }
            if (which == "pause")
            {
                var m = (mainMenu)owner;
                sb.Append("\nisPaused ").Append(m.isPaused);
            }
            var seen = new HashSet<GameObject>();
            foreach (FieldInfo f in owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                object v = f.GetValue(owner);
                if (v is GameObject) { Object(sb, f.Name, (GameObject)v, 0, seen); }
                else if (v is GameObject[])
                {
                    GameObject[] list = (GameObject[])v;
                    for (int i = 0; i < list.Length; i++) { Object(sb, f.Name + "[" + i + "]", list[i], 0, seen); }
                }
            }
            return sb.ToString();
        }

        // uilabels [text]: the visible NGUI labels (active, alpha above zero) whose text or object
        // name contains the filter, with local position, size, colour, and whether they take clicks.
        internal static string Labels(string[] a)
        {
            string filter = a.Length > 1 ? string.Join(" ", a, 1, a.Length - 1) : null;
            var sb = new StringBuilder();
            int count = 0;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(UILabel)))
            {
                UILabel l = (UILabel)o;
                if (!l.gameObject.activeInHierarchy || l.finalAlpha <= 0.001f) { continue; }
                if (filter != null && (l.text ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 && l.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) { continue; }
                if (count++ > 0) { sb.Append('\n'); }
                Collider c = l.collider;
                sb.Append(l.name).Append(" local ").Append(V(l.transform.localPosition)).Append(" size ").Append(l.width).Append('x').Append(l.height)
                  .Append(" pivot ").Append(l.pivot).Append(" colour ").Append(ColorText(l.color)).Append(c != null && c.enabled ? " click" : "")
                  .Append(" text \"").Append(Short(l.text)).Append('"');
            }
            return count > 0 ? sb.ToString() : "no visible label" + (filter != null ? " matches " + filter : "");
        }

        // uiclick <name or text>: a left click on the visible clickable widget with that object
        // name, else the first whose label text contains it, as NGUI sends it (OnClick).
        internal static string Click(string[] a)
        {
            if (a.Length < 2) { return DevHelp.Usage("ui click"); }
            string what = string.Join(" ", a, 1, a.Length - 1);
            UIWidget hit = null;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(UIWidget)))
            {
                UIWidget w = (UIWidget)o;
                if (!w.gameObject.activeInHierarchy || w.collider == null || !w.collider.enabled || w.finalAlpha <= 0.001f) { continue; }
                if (string.Equals(w.name, what, StringComparison.OrdinalIgnoreCase)) { hit = w; break; }
                UILabel l = w as UILabel;
                if (hit == null && l != null && (l.text ?? "").IndexOf(what, StringComparison.OrdinalIgnoreCase) >= 0) { hit = w; }
            }
            if (hit == null) { return "no clickable widget " + what; }
            int touch = UICamera.currentTouchID;
            UICamera.currentTouchID = -1;
            try
            {
                // An entry of an open drop-down (UIPopupList) is chosen on the press, not the click.
                if (hit.GetComponent(typeof(UIEventListener)) != null)
                {
                    hit.gameObject.SendMessage("OnPress", true, SendMessageOptions.DontRequireReceiver);
                    hit.gameObject.SendMessage("OnPress", false, SendMessageOptions.DontRequireReceiver);
                }
                hit.gameObject.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
            }
            finally { UICamera.currentTouchID = touch; }
            UILabel label = hit as UILabel;
            return "clicked " + Path(hit.transform) + (label != null ? " \"" + Short(label.text) + "\"" : "");
        }

        static string ColorText(Color c) => string.Format(CultureInfo.InvariantCulture, "{0:0.##},{1:0.##},{2:0.##},{3:0.##}", c.r, c.g, c.b, c.a);

        static void Object(StringBuilder sb, string name, GameObject go, int depth, HashSet<GameObject> seen)
        {
            sb.Append('\n').Append(' ', depth * 2).Append(name).Append(": ");
            if (go == null) { sb.Append("null"); return; }
            if (!seen.Add(go)) { sb.Append("(listed above) ").Append(go.name); return; }
            Transform t = go.transform;
            sb.Append(Path(t)).Append(" active ").Append(go.activeSelf ? "1" : "0").Append('/').Append(go.activeInHierarchy ? "1" : "0")
              .Append(" local ").Append(V(t.localPosition)).Append(" scale ").Append(V(t.localScale)).Append(" layer ").Append(go.layer);
            UIWidget w = go.GetComponent(typeof(UIWidget)) as UIWidget;
            if (w != null)
            {
                sb.Append(" size ").Append(w.width).Append('x').Append(w.height).Append(" depth ").Append(w.depth).Append(" pivot ").Append(w.pivot);
                Camera cam = NGUITools.FindCameraForLayer(go.layer);
                if (cam != null) { sb.Append(" screen ").Append(Rect(cam, w.worldCorners)); }
                UILabel label = w as UILabel;
                if (label != null) { sb.Append(" font ").Append(label.fontSize).Append(" overflow ").Append(label.overflowMethod).Append(" text \"").Append(Short(label.text)).Append('"'); }
            }
            else
            {
                // A mesh such as an eyelid: the eight corners of its own bounds, through its transform.
                MeshFilter mf = go.GetComponent(typeof(MeshFilter)) as MeshFilter;
                Camera main = Camera.main;
                if (mf != null && mf.sharedMesh != null && main != null)
                {
                    Bounds b = mf.sharedMesh.bounds;
                    var corners = new Vector3[8];
                    for (int i = 0; i < 8; i++)
                    {
                        var local = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                        corners[i] = t.TransformPoint(local);
                    }
                    sb.Append(" screen ").Append(Rect(main, corners));
                }
            }
            if (go.collider != null) { sb.Append(" collider ").Append(go.collider.enabled ? "on" : "off"); }
            sb.Append(" [");
            bool first = true;
            foreach (Component c in go.GetComponents(typeof(Component)))
            {
                if (c == null || c is Transform) { continue; }
                if (!first) { sb.Append(','); }
                sb.Append(c.GetType().Name);
                first = false;
            }
            sb.Append(']');
            if (depth >= ChildDepth) { if (t.childCount > 0) { sb.Append(" +").Append(t.childCount).Append(" children"); } return; }
            for (int i = 0; i < t.childCount; i++) { Object(sb, "child " + i, t.GetChild(i).gameObject, depth + 1, seen); }
        }

        // assets <type> <text>: loaded objects of a Unity type (GameObject, Mesh, AnimationClip,
        // RuntimeAnimatorController, Avatar, Material, Texture2D, ...) whose name contains the text,
        // scene objects and assets in memory alike (Resources.FindObjectsOfTypeAll), at most 40.
        internal static string Assets(string[] a)
        {
            if (a.Length < 3) { return DevHelp.Usage("obj assets"); }
            Type type = typeof(UnityEngine.Object).Assembly.GetType("UnityEngine." + a[1], false, true);
            if (type == null || !typeof(UnityEngine.Object).IsAssignableFrom(type)) { return "unknown Unity type " + a[1]; }
            string text = a[2].ToLowerInvariant();
            var sb = new StringBuilder();
            int n = 0;
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(type))
            {
                if (o == null || o.name.ToLowerInvariant().IndexOf(text, StringComparison.Ordinal) < 0) { continue; }
                if (++n > 40) { continue; }
                GameObject go = o as GameObject;
                sb.Append('\n').Append(go != null ? Path(go.transform) : o.name);
                if (go != null) { sb.Append(go.activeInHierarchy ? " (active)" : " (inactive or prefab)"); }
            }
            return n + " " + type.Name + " named like " + a[2] + (n > 40 ? " (first 40)" : "") + sb;
        }

        // Screen rectangle in pixels (bottom left origin) of the given world points.
        static string Rect(Camera cam, Vector3[] corners)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (Vector3 c in corners)
            {
                Vector3 s = cam.WorldToScreenPoint(c);
                x0 = Mathf.Min(x0, s.x); y0 = Mathf.Min(y0, s.y); x1 = Mathf.Max(x1, s.x); y1 = Mathf.Max(y1, s.y);
            }
            return string.Format(CultureInfo.InvariantCulture, "x {0:0}-{1:0} y {2:0}-{3:0}", x0, x1, y0, y1);
        }

        static string Path(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
            return path;
        }

        static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.##} {1:0.##} {2:0.##})", v.x, v.y, v.z);

        static string Short(string s)
        {
            if (s == null) { return ""; }
            s = s.Replace("\n", "\\n");
            return s.Length > 40 ? s.Substring(0, 40) + "…" : s;
        }

        static string Fields(UnityEngine.Object o)
        {
            var sb = new StringBuilder();
            foreach (FieldInfo f in o.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                object v = f.GetValue(o);
                if (v is ValueType) { sb.Append(f.Name).Append('=').Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append(' '); }
            }
            return sb.ToString().TrimEnd();
        }
    }
}
