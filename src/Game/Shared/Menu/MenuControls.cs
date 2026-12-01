using System;
using UnityEngine;

namespace NorasJalopyMods
{
    // The mod's click and hover handler on a cloned widget. NGUI's UICamera sends OnClick and
    // OnHover to the widget's GameObject by SendMessage; the click acts on the left button only.
    public class MenuClick : MonoBehaviour
    {
        public Action Clicked;
        public Action<bool> Hovered;

        void OnClick()
        {
            if (!MenuKit.LeftClick() || Clicked == null) { return; }
            Clicked();
        }

        void OnHover(bool over)
        {
            if (Hovered != null) { Hovered(over); }
        }

        public static MenuClick On(GameObject go)
        {
            MenuClick click = go.GetComponent(typeof(MenuClick)) as MenuClick;
            return click ?? go.AddComponent(typeof(MenuClick)) as MenuClick;
        }
    }

    // A clickable text row: a stripped clone of a game label with a button, such as the pause
    // menu's "Invertierte Sicht" (the game shows a switch as a label whose text changes on click:
    // "Invertierte Sicht Aus" / "An"). Header rows and plain texts are clones without button and
    // collider (MenuKit.StripRow).
    public sealed class MenuRow
    {
        public readonly GameObject Go;
        public readonly UILabel Label;
        readonly UIButton button;
        readonly Collider collider;
        readonly Color normal;
        readonly Color hover;

        MenuRow(GameObject go)
        {
            Go = go;
            Label = go.GetComponent(typeof(UILabel)) as UILabel;
            button = go.GetComponent(typeof(UIButton)) as UIButton;
            collider = go.GetComponent(typeof(Collider)) as Collider;
            normal = button != null ? button.defaultColor : Label != null ? Label.color : Color.white;
            hover = button != null ? button.hover : normal;
            // Colour codes in the text ([ffb000]...[-]) for markers.
            if (Label != null) { Label.supportEncoding = true; }
        }

        // A clickable row from template (a label with button and collider).
        public static MenuRow Button(Transform template, Transform parent, string name)
        {
            GameObject go = MenuKit.Clone(template, parent);
            go.name = name;
            MenuKit.Strip(go);
            // TweenAlpha of a game entry would fade the clone with the game's own fades.
            Component tween = go.GetComponent(typeof(TweenAlpha));
            if (tween != null) { UnityEngine.Object.DestroyImmediate(tween); }
            var row = new MenuRow(go);
            if (row.Label != null) { row.Label.alpha = 1f; }
            if (row.collider != null) { row.collider.enabled = true; }
            return row;
        }

        // A plain text from template: no button, no collider.
        public static MenuRow Text(Transform template, Transform parent, string name)
        {
            GameObject go = MenuKit.Clone(template, parent);
            go.name = name;
            MenuKit.StripRow(go);
            Component tween = go.GetComponent(typeof(TweenAlpha));
            if (tween != null) { UnityEngine.Object.DestroyImmediate(tween); }
            var row = new MenuRow(go);
            if (row.Label != null) { row.Label.alpha = 1f; }
            return row;
        }

        public MenuClick Click { get { return MenuClick.On(Go); } }

        public void Place(float x, float y)
        {
            Go.transform.localPosition = new Vector3(x, y, Go.transform.localPosition.z);
        }

        // Left-aligned at x with a fixed width; longer texts shrink to fit.
        public void Column(float x, float y, int width)
        {
            if (Label != null)
            {
                Label.pivot = UIWidget.Pivot.Left;
                Label.overflowMethod = UILabel.Overflow.ShrinkContent;
                Label.width = width;
            }
            Place(x, y);
            NGUITools.UpdateWidgetCollider(Go);
        }

        // Centred with a fixed width; longer texts shrink to fit.
        public void Centred(float y, int width)
        {
            if (Label != null)
            {
                Label.pivot = UIWidget.Pivot.Center;
                Label.overflowMethod = UILabel.Overflow.ShrinkContent;
                Label.width = width;
            }
            Place(0f, y);
            NGUITools.UpdateWidgetCollider(Go);
        }

        public void SetText(string text)
        {
            if (Label == null || Label.text == text) { return; }
            Label.text = text;
            if (Label.overflowMethod == UILabel.Overflow.ResizeFreely) { NGUITools.UpdateWidgetCollider(Go); }
        }

        // A blocked row is faded (the game's rows are grey already); it still gets clicks and
        // hovers, so that it can say why it is blocked.
        public void Blocked(bool blocked)
        {
            Color c = blocked ? new Color(normal.r, normal.g, normal.b, normal.a * 0.4f) : normal;
            Color h = blocked ? c : hover;
            if (button != null)
            {
                button.hover = h;
                button.defaultColor = c;
            }
            else if (Label != null) { Label.color = c; }
        }

        // Without collider the row takes no clicks (a disabled slider's label, a hidden entry).
        public void Clickable(bool on)
        {
            if (collider != null) { collider.enabled = on; }
        }

        public void Show(bool on)
        {
            if (Go.activeSelf != on) { Go.SetActive(on); }
        }
    }

    // A slider like the pause menu's "Mausempfindlichkeit": a stripped clone of the game's
    // UIScrollBar with its "<" and ">" step buttons, in a fixed number of steps. Changed reports
    // the step the player chose (by dragging, a click on the bar, or a step button); setting Step
    // does not report.
    public sealed class MenuSlider
    {
        public readonly GameObject Go;
        public Action<int> Changed;
        readonly UIScrollBar bar;
        readonly int steps;
        readonly SliderRelay relay;
        bool setting;
        bool enabled = true;

        public MenuSlider(Transform template, Transform parent, string name, int steps)
        {
            this.steps = Math.Max(2, steps);
            Go = MenuKit.Clone(template, parent);
            Go.name = name;
            MenuKit.StripTree(Go);
            bar = Go.GetComponent(typeof(UIScrollBar)) as UIScrollBar;
            relay = Go.AddComponent(typeof(SliderRelay)) as SliderRelay;
            if (relay != null) { relay.Owner = this; }
            if (bar != null)
            {
                // The game's onChange sets the mouse sensitivity.
                bar.onChange.Clear();
                bar.numberOfSteps = this.steps;
                if (relay != null) { EventDelegate.Add(bar.onChange, relay.OnChange); }
            }
            for (int i = 0; i < Go.transform.childCount; i++)
            {
                Transform c = Go.transform.GetChild(i);
                if (c.name == "Down") { MenuClick.On(c.gameObject).Clicked = () => Nudge(-1); }
                else if (c.name == "Up") { MenuClick.On(c.gameObject).Clicked = () => Nudge(1); }
            }
            Enabled = true;
        }

        public int Step
        {
            get { return bar == null ? 0 : Mathf.RoundToInt(bar.value * (steps - 1)); }
            set
            {
                if (bar == null) { return; }
                setting = true;
                try { bar.value = Mathf.Clamp(value, 0, steps - 1) / (float)(steps - 1); }
                finally { setting = false; }
            }
        }

        // A disabled slider is dimmed and takes no input.
        public bool Enabled
        {
            get { return enabled; }
            set
            {
                enabled = value;
                foreach (Collider c in Go.GetComponentsInChildren(typeof(Collider), true)) { c.enabled = value; }
                foreach (UIWidget w in Go.GetComponentsInChildren(typeof(UIWidget), true)) { w.alpha = value ? 1f : 0.35f; }
            }
        }

        public void Place(float x, float y)
        {
            Go.transform.localPosition = new Vector3(x, y, Go.transform.localPosition.z);
        }

        void Nudge(int delta)
        {
            if (!enabled) { return; }
            int next = Mathf.Clamp(Step + delta, 0, steps - 1);
            if (next == Step) { return; }
            Step = next;
            Report();
        }

        internal void Report()
        {
            if (setting || !enabled || Changed == null) { return; }
            Changed(Step);
        }
    }

    // NGUI's EventDelegate calls a method of a MonoBehaviour; this one forwards the slider's
    // onChange to its MenuSlider.
    public class SliderRelay : MonoBehaviour
    {
        internal MenuSlider Owner;

        public void OnChange()
        {
            if (Owner != null) { Owner.Report(); }
        }
    }
}
