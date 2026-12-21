using System;
using System.Text;

namespace NorasJalopyMods
{
    // Rules of FixMotelSign, shared by the game side and the tests.
    internal static class FixMotelSignRules
    {
        // The text with every character the font lacks replaced by its base letter when the font
        // has that one (the sign's font has no "ć", so "noćenju" becomes "nocenju" instead of
        // showing the font's missing-glyph mark). A character without a base letter in the font
        // stays as it is.
        internal static string Printable(string text, Func<char, bool> fontHas)
        {
            if (string.IsNullOrEmpty(text)) { return text; }
            StringBuilder result = null;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                char replacement = c;
                if (c > 127 && !fontHas(c))
                {
                    char letter = BaseLetter(c);
                    if (letter != c && fontHas(letter)) { replacement = letter; }
                }
                if (replacement != c && result == null) { result = new StringBuilder(text, 0, i, text.Length); }
                if (result != null) { result.Append(replacement); }
            }
            return result == null ? text : result.ToString();
        }

        // The first character of the canonical decomposition ("ć" -> "c"), or the character itself.
        static char BaseLetter(char c)
        {
            try
            {
                string parts = c.ToString().Normalize(NormalizationForm.FormD);
                return parts.Length > 0 ? parts[0] : c;
            }
            catch (Exception) { return c; }
        }
    }
}
