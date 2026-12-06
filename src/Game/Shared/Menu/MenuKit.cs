using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NorasJalopyMods
{
    // Building blocks for pages inside the game's NGUI menus: the mods clone the game's own widgets
    // (labels, buttons, sliders), so fonts, sizes, colours, and the hover behaviour match the
    // game's pages in every language. A clone loses the game's click and key handlers (Strip) and
    // gets the mod's own (MenuClick).
    public static class MenuKit
    {
        // Components that make a game widget act on its own: the button's click list is cleared,
        // these are removed.
        static readonly string[] Handlers = { "UIKeyBinding", "MainMenuClickers", "UIButtonMessage" };

        // A child by its exact name. Transform.Find treats '/' as a path separator
        // ("Pickup / Interact" on the key page).
        public static Transform Child(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).name == name) { return parent.GetChild(i); }
            }
            return null;
        }

        // An empty object under parent (same layer, no offset), for example a page that holds rows.
        public static GameObject Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            Transform t = go.transform;
            t.parent = parent;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return go;
        }

        // Instantiates a widget and parents it at once: NGUI looks for the widget's panel in Start,
        // so the clone joins the page's panel instead of creating one of its own. The clone is
        // active, named "NJM_" + the template's name, at the template's local position.
        public static GameObject Clone(Transform template, Transform parent)
        {
            GameObject go = (GameObject)Object.Instantiate(template.gameObject);
            go.name = "NJM_" + template.name;
            Transform tr = go.transform;
            tr.parent = parent;
            tr.localPosition = template.localPosition;
            tr.localRotation = template.localRotation;
            tr.localScale = template.localScale;
            go.SetActive(true);
            NGUITools.MarkParentAsChanged(go);
            return go;
        }

        // Removes the game's click and key handlers from a cloned button or key box; the UIButton
        // stays for the hover colour, with an empty onClick.
        public static void Strip(GameObject go)
        {
            UIButton button = go.GetComponent(typeof(UIButton)) as UIButton;
            if (button != null) { button.onClick.Clear(); }
            foreach (string type in Handlers)
            {
                Component c = go.GetComponent(type);
                if (c != null) { Object.DestroyImmediate(c); }
            }
        }

        // Strip on the object and all its children (a slider with its step buttons).
        public static void StripTree(GameObject go)
        {
            Strip(go);
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++) { StripTree(t.GetChild(i).gameObject); }
        }

        // A row label: no button, collider, or key binding of its own.
        public static void StripRow(GameObject row)
        {
            Strip(row);
            Component button = row.GetComponent(typeof(UIButton));
            if (button != null) { Object.DestroyImmediate(button); }
            Component collider = row.GetComponent(typeof(Collider));
            if (collider != null) { Object.DestroyImmediate(collider); }
        }

        // NGUI sends OnClick for every mouse button and for the keyboard's submit key (Return) on
        // the selected object; the mods' controls act on the left button only.
        public static bool LeftClick()
        {
            return UICamera.currentTouchID == -1;
        }

        // The width of the screen in the widget's UI units (the UI root scales by height).
        public static float ScreenWidth(GameObject widget)
        {
            return Screen.width * UIRoot.GetPixelSizeAdjustment(widget);
        }
    }

    // Objects a page hid; exactly those come back with Restore (an object that was already
    // hidden stays hidden).
    public sealed class HiddenObjects
    {
        readonly List<GameObject> hidden = new List<GameObject>();

        public void Hide(GameObject go)
        {
            if (go == null || !go.activeSelf) { return; }
            hidden.Add(go);
            go.SetActive(false);
        }

        public void Restore()
        {
            foreach (GameObject go in hidden) { if (go != null) { go.SetActive(true); } }
            hidden.Clear();
        }
    }

    // Pages of which at most one is active; Show(-1) hides them all.
    public sealed class MenuPages
    {
        readonly List<GameObject> pages = new List<GameObject>();

        public int Shown { get; private set; } = -1;
        public int Count { get { return pages.Count; } }

        public int Add(GameObject page)
        {
            pages.Add(page);
            page.SetActive(false);
            return pages.Count - 1;
        }

        public GameObject this[int i] { get { return pages[i]; } }

        // Forgets the pages (their objects are destroyed with their parent).
        public void Clear()
        {
            pages.Clear();
            Shown = -1;
        }

        public void Show(int n)
        {
            for (int p = 0; p < pages.Count; p++) { if (pages[p] != null) { pages[p].SetActive(p == n); } }
            Shown = n;
        }
    }
}
