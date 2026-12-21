using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Durability with decimals (QoL > Items), docs/game/items.md. The notepad line of a car part or
    // tyre ("Condition : x/y", DragRigidbody.SetEngineCompUI1) rounds the condition to a whole
    // number (Mathf.Round) before printing it; with the mod it shows one decimal. The durability
    // after the slash stays as the game prints it. A repair kit's notepad gets one more line, the
    // remaining budget ("remaining: 2.4"), which the game shows nowhere as text.
    public static class QolDurabilityDecimals
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.DurabilityDecimals);

        // Where the kit's line sits relative to its anchor, in the notepad's local units: the
        // horizontal anchor is the notepad's last, unused label (componentTitles[8], the label the
        // line is cloned from), the vertical one the top of the value line's printed text
        // (componentTitles[5]), so the line stands level with its first line. The debug console's
        // "world kitline" sets them for the running game.
        internal static float KitLineX = 0f;
        internal static float KitLineY = 0f;

        static KitRemainingLine line;

        // Replaces Mathf.Round of the condition: unrounded while the mod is on.
        public static float Round(float condition)
        {
            return on.On ? condition : UnityEngine.Mathf.Round(condition);
        }

        // Replaces Single.ToString() of the rounded condition (the float's address on the stack).
        public static string Text(ref float condition)
        {
            return QolDurabilityDecimalsRules.Condition(condition, on.On);
        }

        // Replaces the game's "label.text = string.Empty" of the unused notepad label in the
        // pickup branch of DragRigidbody.Update: sets that text, and shows the remaining budget for
        // a repair kit. The tool rack and the tyre repair kit have no such budget, and an unlimited
        // kit never runs out.
        public static void KitLine(UILabel label, string text, ObjectPickup pickup)
        {
            SetText(label, text);
            if (!on.On || (object)pickup == null) { return; }
            RepairKit kit = pickup.GetComponent(typeof(RepairKit)) as RepairKit;
            if (kit == null || kit.isToolRack || kit.isTyreRepairKit || CheatRepairKitUnlimited.kitUnlimited.On) { return; }
            if (line == null) { line = KitRemainingLine.Create(label); }
            line.Show(QolDurabilityDecimalsRules.Remaining(kit.spannerDamageLvl), pickup.gameObject);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void SetText(UILabel label, string text) { label.text = text; }
    }

    // The kit's line: a clone of the notepad's unused label. It shows its text while the notepad
    // still shows the kit (DragRigidbody.hitComponent, which stays set while the notepad slides
    // out) and is empty as soon as the notepad shows anything else.
    //
    // The clone keeps nothing of the source that moves it: NGUI anchors (UIRect, updated every
    // frame) and tweeners are removed, else they and Show would set the place in turn and the line
    // would shake. Its top stands level with the top of the value line's printed text
    // (componentTitles[5]: one line "Einkaufswert" for an unpaid kit, two lines "Verkaufswert" /
    // "(Einkaufswert)" for a bought one), taken again every frame after the game's Update has set
    // that text.
    public class KitRemainingLine : MonoBehaviour
    {
        UILabel label;
        UILabel value;
        float x;
        GameObject target;
        DragRigidbody hands;

        internal static KitRemainingLine Create(UILabel source)
        {
            GameObject go = NGUITools.AddChild(source.transform.parent.gameObject, source.gameObject);
            go.name = "KitRemaining";
            foreach (Component tween in go.GetComponents(typeof(UITweener))) { Object.Destroy(tween); }
            KitRemainingLine made = (KitRemainingLine)go.AddComponent(typeof(KitRemainingLine));
            made.label = go.GetComponent(typeof(UILabel)) as UILabel;
            made.label.SetAnchor((Transform)null);
            made.label.alignment = NGUIText.Alignment.Right;
            // The same horizontal pivot as the source (so its x keeps its meaning), on the top row.
            Vector2 offset = made.label.pivotOffset;
            made.label.rawPivot = offset.x < 0.25f ? UIWidget.Pivot.TopLeft : offset.x > 0.75f ? UIWidget.Pivot.TopRight : UIWidget.Pivot.Top;
            made.x = source.transform.localPosition.x;
            made.hands = Object.FindObjectOfType(typeof(DragRigidbody)) as DragRigidbody;
            if (made.hands != null && made.hands.componentTitles != null && made.hands.componentTitles.Length > 5 && made.hands.componentTitles[5] != null)
            {
                made.value = made.hands.componentTitles[5].GetComponent(typeof(UILabel)) as UILabel;
            }
            // The cloned label is drawn in a pale grey that is hard to read on the paper; the line
            // takes the colour of the notepad's first line (the repair or refill amount).
            if (made.hands != null && made.hands.componentTitles != null && made.hands.componentTitles.Length > 0 && made.hands.componentTitles[0] != null)
            {
                UILabel first = made.hands.componentTitles[0].GetComponent(typeof(UILabel)) as UILabel;
                if (first != null) { made.label.color = first.color; }
            }
            made.label.text = string.Empty;
            return made;
        }

        internal void Show(string text, GameObject kit)
        {
            target = kit;
            label.text = text;
        }

        void LateUpdate()
        {
            if (label.text.Length > 0 && (hands == null || hands.hitComponent != target)) { label.text = string.Empty; }
            if (label.text.Length == 0) { return; }
            transform.localPosition = new Vector3(x + QolDurabilityDecimals.KitLineX, ValueTop() + QolDurabilityDecimals.KitLineY, transform.localPosition.z);
        }

        // The top of the value line's printed text in the line's parent space; without the value
        // label the line's own height.
        float ValueTop()
        {
            if (value == null) { return transform.localPosition.y; }
            Transform v = value.transform;
            float top = (1f - value.pivotOffset.y) * value.printedSize.y * v.localScale.y;
            Transform parent = transform.parent;
            return v.parent == parent ? v.localPosition.y + top : parent.InverseTransformPoint(v.TransformPoint(new Vector3(0f, (1f - value.pivotOffset.y) * value.printedSize.y, 0f))).y;
        }
    }
}
