using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Price ratings and Buy and sell value: the patch replaces the two UILabel.text assignments of
    // the notepad price line (left label, buy) in DragRigidbody.Update with Notepad(label, text,
    // pickup) and the one of the label beside it (right, sell) with NotepadRight. The texts come
    // from QolPriceInfoRules (shared with the app-side tests).
    public static class QolPriceInfo
    {
        static readonly ModSwitch rating = new ModSwitch(ModKeys.PriceInfo);
        static readonly ModSwitch both = new ModSwitch(ModKeys.PriceBothValues);
        static DragRigidbody drag;

        // Left label (buy column) and right label (sell column); the patch passes the game's text
        // and the pickup.
        public static void Notepad(UILabel label, string text, ObjectPickup pickup) { Show(label, text, Text(text, pickup), pickup, left); }

        public static void NotepadRight(UILabel label, string text, ObjectPickup pickup) { Show(label, text, TextRight(text, pickup), pickup, right); }

        // Left label of a car part or tyre (DragRigidbody.SetEngineCompUI1, which sets the game's
        // colour for the part's sell value right after, so the colour stays the game's).
        public static void NotepadPart(UILabel label, string text, ObjectPickup pickup) { Show(label, text, TextPart(text, pickup), pickup, left, false); }

        static void Show(UILabel label, string text, string result, ObjectPickup pickup, Fit fit, bool colour = true)
        {
            SetText(label, result);
            bool ours = (object)result != (object)text;
            // Every frame while the notepad shows the item; ModLog leaves out the repeats.
            if (ours) { Log(Level.Trace, "Price info: " + pickup.name + ": " + result.Replace("\n", " / ")); }
            FitHeight(label, fit, ours && result.IndexOf('\n') >= 0);
            if (ours && colour) { ResetColour(label); }
        }

        // The labels are 26 px high, one line at font size 16, overflow ShrinkContent. NGUI wraps
        // at most height / line height lines and drops the rest without shrinking, so the second line
        // vanished (it does so for the game's own two-line text too). Setting a larger height had no
        // effect (still 134x26 after the change; the label is neither anchored nor
        // bound to an aspect ratio, so the reason stayed open). For the mods' two lines a label switches to ResizeHeight, which makes
        // NGUI size the height to the text itself; for everything else the game's overflow and size
        // come back. Each label keeps its own state; a new label object (the notepad is rebuilt with
        // every scene, for example when a save loads) starts with the game's settings again.
        sealed class Fit
        {
            public UILabel Label;
            public bool Resized;
            public UILabel.Overflow Overflow;
            public int Width, Height;
        }

        static readonly Fit left = new Fit();
        static readonly Fit right = new Fit();

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void FitHeight(UILabel label, Fit fit, bool twoLines)
        {
            if (!ReferenceEquals(fit.Label, label))
            {
                fit.Label = label;
                fit.Resized = false;
            }
            if (twoLines && !fit.Resized)
            {
                fit.Overflow = label.overflowMethod;
                fit.Width = label.width;
                fit.Height = label.height;
                label.overflowMethod = UILabel.Overflow.ResizeHeight;
                fit.Resized = true;
            }
            else if (!twoLines && fit.Resized)
            {
                label.overflowMethod = fit.Overflow;
                label.SetDimensions(fit.Width, fit.Height);
                fit.Resized = false;
            }
        }

        // DragRigidbody colours the price labels only for engine parts (red at sell value 0, orange
        // when worn, else blue) and leaves the colour as it is for other pickups, so a trade good
        // showed the colour of the part inspected before, for example red. With the mods'
        // text a label gets the game's normal price colour.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ResetColour(UILabel label)
        {
            if (drag == null) { drag = Object.FindObjectOfType(typeof(DragRigidbody)) as DragRigidbody; }
            if (drag != null) { label.color = drag.blue; }
        }

        // The game's labels of the notepad's price line, in the game's language: ui_pickup_15 the
        // buy value ("Einkaufswert"), ui_pickup_14 the sell value ("Verkaufswert").
        [MethodImpl(MethodImplOptions.NoInlining)]
        static string GameLabel(string key) { return Language.Get(key, "Inspector_UI"); }

        // The game's text, or the mods' buy column for a trade good.
        public static string Text(string text, ObjectPickup pickup)
        {
            // Reference comparison: UnityEngine.Object's == is an engine call.
            if ((!rating.On && !both.On) || (object)pickup == null || !pickup.isTradeGood) { return text; }
            return QolPriceInfoRules.Left(GameLabel("ui_pickup_15"), pickup.buyValue, pickup.supplyNumber, pickup.isPurchased, rating.On, both.On, EcoNarrowTrade.Share) ?? text;
        }

        // The game's text, or buy and sell value of a part with Buy and sell value on.
        public static string TextPart(string text, ObjectPickup pickup)
        {
            if (!both.On || (object)pickup == null) { return text; }
            return QolPriceInfoRules.Part(GameLabel("ui_pickup_15"), GameLabel("ui_pickup_14"), pickup.buyValue, CheatShopsBuyEverything.SellValue(pickup), true) ?? text;
        }

        // The game's text (empty for pickups), or the mods' sell column for a trade good.
        public static string TextRight(string text, ObjectPickup pickup)
        {
            if ((!rating.On && !both.On) || (object)pickup == null || !pickup.isTradeGood) { return text; }
            return QolPriceInfoRules.Right(GameLabel("ui_pickup_14"), pickup.sellValue, pickup.supplyNumber, pickup.isPurchased, rating.On, both.On, EcoNarrowTrade.Share) ?? text;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void SetText(UILabel label, string text) { label.text = text; }
    }
}
