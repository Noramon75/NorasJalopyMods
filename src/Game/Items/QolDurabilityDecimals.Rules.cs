using System;
using System.Globalization;

namespace NorasJalopyMods
{
    // Durability with decimals (docs/game/items.md): the text of the condition on the inspector
    // notepad. Engine-free so the app-side tests can check it.
    internal static class QolDurabilityDecimalsRules
    {
        // The condition with one decimal ("73.4"); with the mod off, the float as the game prints it.
        // The current culture decides the decimal separator, as it does for the game's own text.
        internal static string Condition(float value, bool on, IFormatProvider culture)
        {
            return on ? value.ToString("0.0", culture) : value.ToString(culture);
        }

        internal static string Condition(float value, bool on)
        {
            return Condition(value, on, CultureInfo.CurrentCulture);
        }

        // The repair kit's budget in condition units; RepairKit.SpannerRot adds the repaired amount
        // (at most 1.0 per use) to spannerDamageLvl and destroys the kit when it reaches this.
        internal const float KitBudget = 3f;

        // The kit's notepad line from the budget spent so far ("remaining: 2.4").
        internal static string Remaining(float spent, IFormatProvider culture)
        {
            return "remaining: " + Math.Max(0f, KitBudget - spent).ToString("0.0", culture);
        }

        internal static string Remaining(float spent)
        {
            return Remaining(spent, CultureInfo.CurrentCulture);
        }
    }
}
