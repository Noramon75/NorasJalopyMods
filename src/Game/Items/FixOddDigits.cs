using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Odd digits on notepad and till (key OddDigitsFix), docs/game/items.md. The notepad of a part
    // (DragRigidbody.SetEngineCompUI1 to 5) prints the difference to the fitted part with a bare
    // float.ToString(), so the remainder of the subtraction shows ("+ 0.001999999"). The till
    // (Shop.visualPrice) and the price tags (ObjectPickup.SetPriceTag) append a "0" to a broken value
    // and ".00" to a whole one, which fits values with one decimal only ("-1.250"), and the petrol
    // pump always appends ".00" ("6.3.00"). Only the texts change, no value and no price.
    public static class FixOddDigits
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.OddDigitsFix);

        // Replaces Single.ToString() on the notepad (the float's address on the stack).
        public static string Number(ref float value)
        {
            return on.On ? FixOddDigitsRules.Number(value) : value.ToString();
        }

        // Replaces TextMesh.set_text where the text ends in the appended "0" or ".00".
        public static void Price(TextMesh label, string gameText)
        {
            label.text = PriceText(gameText);
        }

        // The same for the pump's text, which EcoFuelPrice writes.
        internal static string PriceText(string gameText)
        {
            return on.On ? FixOddDigitsRules.Price(gameText) : gameText;
        }
    }
}
