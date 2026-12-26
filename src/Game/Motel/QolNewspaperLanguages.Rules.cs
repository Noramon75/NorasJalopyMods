using System;

namespace NorasJalopyMods
{
    // Newspaper in every language (docs/game/motel.md): how far a headline is made smaller to
    // fit. Engine-free so the app-side tests can check it.
    internal static class QolNewspaperLanguagesRules
    {
        // The smallest share of the game's font size a headline is shrunk to; a longer text stays
        // readable rather than tiny.
        internal const float MinShare = 0.5f;

        // The attempts per headline: shrinking changes the line breaks, so the fit is measured again.
        internal const int MaxSteps = 8;

        // A little below the exact ratio, so the measured size lands inside the box.
        const float Margin = 0.97f;

        // The font size to try next: the size itself when the text (width x height) fits the
        // reference box (the English headline's size times slack) or the minimum is reached, else
        // the size scaled by the worse of the two ratios, never below the minimum share of the
        // game's size.
        internal static float NextSize(float size, float baseSize, float width, float height, float boxWidth, float boxHeight, float slack)
        {
            float maxWidth = boxWidth * slack;
            float maxHeight = boxHeight * slack;
            if (maxWidth <= 0f || maxHeight <= 0f || width <= 0f || height <= 0f) { return size; }
            if (width <= maxWidth && height <= maxHeight) { return size; }
            float ratio = Math.Min(width > maxWidth ? maxWidth / width : 1f, height > maxHeight ? maxHeight / height : 1f);
            float next = size * ratio * Margin;
            float min = baseSize * MinShare;
            return next < min ? min : next;
        }
    }
}
