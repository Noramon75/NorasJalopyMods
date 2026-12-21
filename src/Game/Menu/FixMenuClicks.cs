using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Menu entries react only in the middle (key MenuClickFix). The entries of the pause menu
    // (mainMenu.pauseUI) and of the options and key binding pages (mainMenu.localisationPickup) are
    // NGUI labels, each with a BoxCollider as its click area. The game only sets their text; NGUI
    // resizes a collider only when the label's autoResizeBoxCollider is set, and the game's font
    // swap for a language does not do it, so the areas keep the size they have in the scene and a
    // longer text of another language reacts only on a part (docs/game/menu.md).
    //
    // No patch site: a component on the mainMenu object (attached from SceneStart.Attach) widens
    // each collider to the label's printed size a few times a second, which covers a language
    // change, the font swap, and text that changes (the invert toggle). The area never gets smaller
    // than the one the scene gave the entry; for a text that is longer than that area it grows
    // from the label's pivot: both ways around a centred pivot, to the right of a left pivot, to
    // the left of a right pivot (likewise for the height).
    public static class FixMenuClicks
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.MenuClickFix);

        // From SceneStart.Attach (start of RouteGenerator.Start, the game scene).
        public static void Attach()
        {
            mainMenu menu = Object.FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (menu == null || menu.GetComponent(typeof(MenuClickAreas)) != null) { return; }
            MenuClickAreas areas = menu.gameObject.AddComponent(typeof(MenuClickAreas)) as MenuClickAreas;
            if (areas != null) { areas.Init(menu); }
        }

        internal static bool On { get { return on.On; } }
    }

    public class MenuClickAreas : MonoBehaviour
    {
        const float Interval = 0.3f;

        class Entry
        {
            public UILabel Label;
            public BoxCollider Box;
            // The area as the scene has it.
            public Vector3 Size;
            public Vector3 Center;
            public bool Grown;
        }

        readonly List<Entry> entries = new List<Entry>();
        float next;

        internal void Init(mainMenu menu)
        {
            Collect(menu.pauseUI);
            Collect(menu.localisationPickup);
        }

        void Collect(GameObject[] objects)
        {
            if (objects == null) { return; }
            foreach (GameObject go in objects)
            {
                if (go == null) { continue; }
                UILabel label = go.GetComponent(typeof(UILabel)) as UILabel;
                BoxCollider box = go.GetComponent(typeof(BoxCollider)) as BoxCollider;
                if (label == null || box == null || entries.Exists(e => e.Box == box)) { continue; }
                entries.Add(new Entry { Label = label, Box = box, Size = box.size, Center = box.center });
            }
        }

        void Update()
        {
            if (Time.realtimeSinceStartup < next) { return; }
            next = Time.realtimeSinceStartup + Interval;
            bool active = FixMenuClicks.On;
            foreach (Entry e in entries)
            {
                if (e.Label == null || e.Box == null) { continue; }
                if (!active)
                {
                    if (e.Grown) { e.Box.size = e.Size; e.Box.center = e.Center; e.Grown = false; }
                    continue;
                }
                Vector3 size, center;
                Fit(e, out size, out center);
                if (size != e.Box.size || center != e.Box.center)
                {
                    e.Box.size = size;
                    e.Box.center = center;
                }
                e.Grown = size != e.Size || center != e.Center;
            }
        }

        // The scene's area united with the text's rectangle, which hangs on the label's pivot.
        static void Fit(Entry e, out Vector3 size, out Vector3 center)
        {
            size = e.Size;
            center = e.Center;
            if (string.IsNullOrEmpty(e.Label.text)) { return; }
            Vector2 text = e.Label.printedSize;
            UIWidget.Pivot pivot = e.Label.pivot;
            float left = HorizontalStart(pivot, text.x), top = VerticalStart(pivot, text.y);
            float x0 = Mathf.Min(e.Center.x - e.Size.x / 2f, left);
            float x1 = Mathf.Max(e.Center.x + e.Size.x / 2f, left + text.x);
            float y0 = Mathf.Min(e.Center.y - e.Size.y / 2f, top);
            float y1 = Mathf.Max(e.Center.y + e.Size.y / 2f, top + text.y);
            size = new Vector3(x1 - x0, y1 - y0, e.Size.z);
            center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, e.Center.z);
        }

        // The text's left edge in the label's space: at the pivot for a left pivot, one text width
        // to the left of it for a right pivot, half of that for a centred one.
        static float HorizontalStart(UIWidget.Pivot pivot, float width)
        {
            switch (pivot)
            {
                case UIWidget.Pivot.TopLeft:
                case UIWidget.Pivot.Left:
                case UIWidget.Pivot.BottomLeft: return 0f;
                case UIWidget.Pivot.TopRight:
                case UIWidget.Pivot.Right:
                case UIWidget.Pivot.BottomRight: return -width;
                default: return -width / 2f;
            }
        }

        // The text's lower edge: the text hangs below a top pivot and stands above a bottom one.
        static float VerticalStart(UIWidget.Pivot pivot, float height)
        {
            switch (pivot)
            {
                case UIWidget.Pivot.TopLeft:
                case UIWidget.Pivot.Top:
                case UIWidget.Pivot.TopRight: return -height;
                case UIWidget.Pivot.BottomLeft:
                case UIWidget.Pivot.Bottom:
                case UIWidget.Pivot.BottomRight: return 0f;
                default: return -height / 2f;
            }
        }
    }
}
