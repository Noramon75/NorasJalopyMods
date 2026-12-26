using System;
using System.Globalization;

namespace NorasJalopyMods
{
    // Fuel with decimals (docs/game/items.md): the text of the litres on the inspector notepad.
    // Engine-free so the app-side tests can check it.
    internal static class QolFuelDecimalsRules
    {
        // The litres with one decimal ("9.6"), at least 0.1 while there is any fuel, and a plain 0
        // for none; with the mod off, the float as the game prints it. The current culture decides
        // the decimal separator, as it does for the game's own text.
        internal static string Litres(float value, bool on, IFormatProvider culture)
        {
            if (!on) { return value.ToString(culture); }
            if (value == 0f) { return "0"; }
            return (value > 0f && value < 0.1f ? 0.1f : value).ToString("0.0", culture);
        }

        internal static string Litres(float value, bool on)
        {
            return Litres(value, on, CultureInfo.CurrentCulture);
        }
    }
}
