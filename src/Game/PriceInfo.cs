using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Price info and Buy and sell value: the patch replaces the two UILabel.text assignments of
    // the notepad price line in DragRigidbody.Update with Notepad(label, text, pickup). The text
    // itself comes from PriceRating (shared with the app-side tests).
    public static class PriceInfo
    {
        static bool? rating;
        static bool? both;
        static DragRigidbody drag;

        public static void Notepad(UILabel label, string text, ObjectPickup pickup)
        {
            string result = Text(text, pickup);
            SetText(label, result);
            bool ours = (object)result != (object)text;
            FitHeight(label, ours && result.IndexOf('\n') >= 0);
            if (ours) { ResetColour(label); }
        }

        // The price label is 26 px high, one line at font size 16, overflow ShrinkContent. NGUI wraps
        // at most height / line height lines and drops the rest without shrinking, so the second line
        // vanished (it does so for the game's own two-line text too). Setting a larger height had no
        // effect (test 6, 2026-11-28: still 134x26 after the change; the label is neither anchored nor
        // bound to an aspect ratio, so the reason stayed open). For the mods' two lines the label switches to ResizeHeight, which makes
        // NGUI size the height to the text itself; for everything else the game's overflow and size
        // come back.
        static bool resized;
        static UILabel.Overflow gameOverflow;
        static int gameWidth, gameHeight;

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void FitHeight(UILabel label, bool twoLines)
        {
            if (twoLines && !resized)
            {
                gameOverflow = label.overflowMethod;
                gameWidth = label.width;
                gameHeight = label.height;
                label.overflowMethod = UILabel.Overflow.ResizeHeight;
                resized = true;
            }
            else if (!twoLines && resized)
            {
                label.overflowMethod = gameOverflow;
                label.SetDimensions(gameWidth, gameHeight);
                resized = false;
            }
        }

        // DragRigidbody colours the price line only for engine parts (red at sell value 0, orange
        // when worn, else blue) and leaves the colour as it is for other pickups, so a trade good
        // showed the colour of the part inspected before, for example red (user screenshot,
        // 2026-11-28). With the mods' text the line gets the game's normal price colour.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ResetColour(UILabel label)
        {
            if (drag == null) { drag = Object.FindObjectOfType(typeof(DragRigidbody)) as DragRigidbody; }
            if (drag != null) { label.color = drag.blue; }
        }

        // The game's text, or the mods' text for a trade good.
        public static string Text(string text, ObjectPickup pickup)
        {
            if (rating == null) { rating = Settings.On(ModKeys.PriceInfo); }
            if (both == null) { both = Settings.On(ModKeys.PriceBothValues); }
            // Reference comparison: UnityEngine.Object's == is an engine call.
            if ((!rating.Value && !both.Value) || (object)pickup == null || !pickup.isTradeGood) { return text; }
            string result = PriceRating.Notepad(Label("ui_pickup_15"), Label("ui_pickup_14"), pickup.buyValue, pickup.sellValue,
                pickup.supplyNumber, pickup.isPurchased, rating.Value, both.Value);
            return result ?? text;
        }

        // The game's localized labels ("Einkaufswert", "Verkaufswert"), as DragRigidbody gets them.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static string Label(string key) { return Language.Get(key, "Inspector_UI"); }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void SetText(UILabel label, string text) { label.text = text; }
    }
}
