using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: calling game code and watching values over time, to provoke and observe bugs.
    // "obj call <name> <component> <method>" runs a parameterless method of a script on the nearest
    // object named like the text (a coroutine is started on that script); "obj watch <name>
    // <component> <member> [seconds]" samples a field or property every 0.05 s and reports each
    // change; "obj get" and "obj set" read or write one field or property.
    internal static class DevProbe
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        internal static string Call(string[] a)
        {
            if (a.Length != 4) { return DevHelp.Usage("obj call"); }
            Component c = Find(a[1], a[2]);
            if (c == null) { return "no " + a[2] + " on an object named like " + a[1]; }
            MethodInfo m = c.GetType().GetMethod(a[3], Any, null, Type.EmptyTypes, null);
            if (m == null) { return c.GetType().Name + " has no parameterless method " + a[3]; }
            object r;
            try { r = m.Invoke(c, null); }
            catch (TargetInvocationException thrown)
            {
                Exception inner = thrown.InnerException ?? thrown;
                return c.name + ": " + c.GetType().Name + "." + a[3] + " threw " + inner.GetType().Name + ": " + inner.Message;
            }
            var e = r as IEnumerator;
            if (e != null && c is MonoBehaviour)
            {
                ((MonoBehaviour)c).StartCoroutine(e);
                return c.name + ": " + c.GetType().Name + "." + a[3] + " started as a coroutine";
            }
            return c.name + ": " + c.GetType().Name + "." + a[3] + (m.ReturnType == typeof(void) ? " called" : " returned " + Convert.ToString(r, CultureInfo.InvariantCulture));
        }

        // "obj get <name> <component> <member>" (a[0] is "get"): a field or property read once; "*"
        // as the component: the first script on the nearest object named like the text that has it.
        internal static string Get(string[] a)
        {
            if (a.Length != 4) { return DevHelp.Usage("obj get"); }
            Component c = Target(a[1], a[2], a[3]);
            if (c == null) { return "no " + a[2] + " with " + a[3] + " on an object named like " + a[1]; }
            Func<object> read = Reader(c, a[3]);
            return read == null ? c.GetType().Name + " has no field or property " + a[3] : c.name + " " + c.GetType().Name + "." + a[3] + " = " + Text(read());
        }

        // "obj set <name> <component> <member> <value>": a field or writable property of a number,
        // bool (true, false, 1, 0), string, or enum type, public or not.
        internal static string Set(string[] a)
        {
            if (a.Length != 5) { return DevHelp.Usage("obj set"); }
            Component c = Target(a[1], a[2], a[3]);
            if (c == null) { return "no " + a[2] + " with " + a[3] + " on an object named like " + a[1]; }
            FieldInfo f = c.GetType().GetField(a[3], Any);
            PropertyInfo p = f == null ? c.GetType().GetProperty(a[3], Any) : null;
            if (f == null && (p == null || !p.CanWrite || p.GetIndexParameters().Length > 0)) { return c.GetType().Name + " has no field or writable property " + a[3]; }
            Type type = f != null ? f.FieldType : p.PropertyType;
            object v;
            try { v = Parse(type, a[4]); }
            catch (Exception) { return "not a " + type.Name + ": " + a[4]; }
            if (v == null) { return a[3] + " is a " + type.Name + "; obj set takes numbers, bools, strings, and enums"; }
            object old = f != null ? f.GetValue(c) : p.GetValue(c, null);
            if (f != null) { f.SetValue(c, v); } else { p.SetValue(c, v, null); }
            return c.name + " " + c.GetType().Name + "." + a[3] + ": " + Text(old) + " -> " + Text(v);
        }

        // "obj move <name> <component> <x> <y> <z>": the object with the script, found as by "obj get",
        // out of its parent and to a place in the world.
        internal static string Move(string[] a)
        {
            if (a.Length != 6) { return DevHelp.Usage("obj move"); }
            var to = new float[3];
            for (int i = 0; i < 3; i++)
            {
                if (!float.TryParse(a[i + 3].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out to[i])) { return "not a number: " + a[i + 3]; }
            }
            Component c = Target(a[1], a[2], "transform");
            if (c == null) { return "no " + a[2] + " on an object named like " + a[1]; }
            Vector3 old = c.transform.position;
            c.transform.parent = null;
            c.transform.position = new Vector3(to[0], to[1], to[2]);
            return c.name + ": " + old + " -> " + c.transform.position;
        }

        static object Parse(Type type, string s)
        {
            if (type == typeof(string)) { return s; }
            if (type == typeof(bool)) { return s == "1" || (s != "0" && bool.Parse(s)); }
            if (type.IsEnum) { return Enum.Parse(type, s, true); }
            if (type == typeof(float) || type == typeof(double) || type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte))
            {
                return Convert.ChangeType(double.Parse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture), type, CultureInfo.InvariantCulture);
            }
            return null;
        }

        // The component, or with "*" the first script on the nearest object named like the text that
        // has the member.
        static Component Target(string name, string component, string member)
        {
            if (component != "*") { return Find(name, component); }
            Vector3 from = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            Component best = null;
            float bestDistance = float.MaxValue;
            foreach (GameObject go in UnityEngine.Object.FindObjectsOfType(typeof(GameObject)))
            {
                if ((name != "*" && go.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) || go.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                foreach (MonoBehaviour b in go.GetComponents<MonoBehaviour>())
                {
                    if (b == null || Reader(b, member) == null) { continue; }
                    float d = (go.transform.position - from).sqrMagnitude - (string.Equals(go.name, name, StringComparison.OrdinalIgnoreCase) ? 1e9f : 0f);
                    if (d < bestDistance) { bestDistance = d; best = b; }
                    break;
                }
            }
            return best;
        }

        internal static string Watch(string[] a)
        {
            if (a.Length < 4) { return DevHelp.Usage("obj watch"); }
            Component c = Find(a[1], a[2]);
            if (c == null) { return "no " + a[2] + " on an object named like " + a[1]; }
            Func<object> read = Reader(c, a[3]);
            if (read == null) { return c.GetType().Name + " has no field or property " + a[3]; }
            float seconds = a.Length > 4 ? float.Parse(a[4].Replace(',', '.'), CultureInfo.InvariantCulture) : 3f;
            DevConsole.Instance.StartCoroutine(Sample(c.name + " " + c.GetType().Name + "." + a[3], read, seconds));
            return "watching " + c.name + " " + c.GetType().Name + "." + a[3] + " for " + seconds.ToString("0.##", CultureInfo.InvariantCulture) + " s";
        }

        static IEnumerator Sample(string what, Func<object> read, float seconds)
        {
            float start = Time.realtimeSinceStartup;
            string last = Text(read());
            var sb = new StringBuilder(what + ": " + last);
            int changes = 0;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                yield return new WaitForSeconds(0.05f);
                string now;
                try { now = Text(read()); }
                catch (Exception e) { now = "(" + e.GetType().Name + ")"; }
                if (now == last) { continue; }
                changes++;
                if (changes <= 40) { sb.Append(", ").Append((Time.realtimeSinceStartup - start).ToString("0.00", CultureInfo.InvariantCulture)).Append(" s ").Append(now); }
                last = now;
            }
            sb.Append(" | ").Append(changes).Append(" changes in ").Append(seconds.ToString("0.##", CultureInfo.InvariantCulture)).Append(" s");
            DevConsole.Instance.Report(sb.ToString());
        }

        static Func<object> Reader(Component c, string member)
        {
            FieldInfo f = c.GetType().GetField(member, Any);
            if (f != null) { return () => f.GetValue(c); }
            PropertyInfo p = c.GetType().GetProperty(member, Any);
            if (p != null && p.CanRead && p.GetIndexParameters().Length == 0) { return () => p.GetValue(c, null); }
            return null;
        }

        static string Text(object v)
        {
            if (v == null) { return "null"; }
            if (v is float) { return ((float)v).ToString("0.###", CultureInfo.InvariantCulture); }
            // A scene object with its parent, so that two objects of one name (such as the two
            // headlight lenses) can be told apart.
            GameObject go = v as GameObject ?? (v is Component ? ((Component)v).gameObject : null);
            if (go != null) { return go.transform.parent == null ? go.name : go.transform.parent.name + "/" + go.name; }
            if (v is UnityEngine.Object) { return ((UnityEngine.Object)v).name; }
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        // The component of the given type name on the nearest object named like the text that has
        // one ("*": any object).
        static Component Find(string name, string component)
        {
            Vector3 from = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            Component best = null;
            float bestDistance = float.MaxValue;
            foreach (GameObject go in UnityEngine.Object.FindObjectsOfType(typeof(GameObject)))
            {
                if ((name != "*" && go.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) || go.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                Component c = go.GetComponent(component) ?? ByTypeName(go, component);
                if (c == null) { continue; }
                float d = (go.transform.position - from).sqrMagnitude - (string.Equals(go.name, name, StringComparison.OrdinalIgnoreCase) ? 1e9f : 0f);
                if (d < bestDistance) { bestDistance = d; best = c; }
            }
            return best ?? Inactive(name, component);
        }

        // FindObjectsOfType sees active objects only; the title screen keeps scripts such as
        // MainMenuClickers on book pages that are inactive until the book opens. The first inactive
        // object named like the text that has the component.
        static Component Inactive(string name, string component)
        {
            foreach (GameObject go in Resources.FindObjectsOfTypeAll(typeof(GameObject)))
            {
                if (go.activeInHierarchy || (name != "*" && go.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) || go.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                Component c = go.GetComponent(component) ?? ByTypeName(go, component);
                if (c != null) { return c; }
            }
            return null;
        }

        // GetComponent(string) misses a script whose type name exists twice (the game's
        // DragRigidbody next to the one of Unity's standard assets); the type's own name finds it.
        static Component ByTypeName(GameObject go, string component)
        {
            foreach (Component c in go.GetComponents(typeof(Component)))
            {
                if (c != null && c.GetType().Name == component) { return c; }
            }
            return null;
        }
    }
}
