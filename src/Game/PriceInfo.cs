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
        static string lastText;
        static string lastShown;
        static DragRigidbody drag;

        public static void Notepad(UILabel label, string text, ObjectPickup pickup)
        {
            string result = Text(text, pickup);
            SetText(label, result);
            bool ours = (object)result != (object)text;
            FitHeight(label, ours && result.IndexOf('\n') >= 0);
            if (ours)
            {
                ResetColour(label);
                if (Messages.Enabled && result != lastShown) { lastShown = result; LogLabel(label); }
            }
        }

        // The price label is 26 px high, one line at font size 16, and NGUI's ShrinkContent dropped
        // the second line instead of shrinking it (test 6, 2026-11-28: "price label: ... size 134x26
        // ... shown" only the first line). For the mods' two lines the label gets twice the height;
        // for everything else it is set back to the game's height.
        static int gameHeight = -1;

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void FitHeight(UILabel label, bool twoLines)
        {
            if (gameHeight < 0) { gameHeight = label.height; }
            int wanted = twoLines ? gameHeight * 2 + 2 : gameHeight;
            if (label.height != wanted) { label.height = wanted; }
        }

        // Diagnostics for test 6 (2026-11-28): with Buy and sell value the notepad showed only the
        // first of the two lines. Logs how the label is set up and what it really shows.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void LogLabel(UILabel label)
        {
            try
            {
                Settings.Log("price label: overflow " + label.overflowMethod + ", pivot " + label.pivot + ", max lines " + label.maxLineCount + ", size " + label.width + "x" + label.height
                    + ", font size " + label.fontSize + ", shown '" + (label.processedText ?? "").Replace("\n", " | ") + "'");
            }
            catch (System.Exception e) { Settings.Log("price label: " + e.Message); }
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
            // Diagnostics for test 4: a good showed only "buy : 0" (2026-11-28).
            if (Messages.Enabled && text != lastText)
            {
                lastText = text;
                Settings.Log("price info: good " + pickup.supplyNumber + ", purchased " + pickup.isPurchased + ", buy " + pickup.buyValue + ", sell " + pickup.sellValue
                    + ", game text '" + text.Replace("\n", " | ") + "', mod text '" + (result ?? "").Replace("\n", " | ") + "'");
            }
            return result ?? text;
        }

        // The game's localized labels ("Einkaufswert", "Verkaufswert"), as DragRigidbody gets them.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static string Label(string key) { return Language.Get(key, "Inspector_UI"); }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void SetText(UILabel label, string text) { label.text = text; }
    }
}
