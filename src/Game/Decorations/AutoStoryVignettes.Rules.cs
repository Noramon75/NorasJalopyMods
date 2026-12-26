using System;

namespace NorasJalopyMods
{
    // The story vignettes (docs/game/decorations.md#story-vignettes), engine-free for the tests and
    // the app: the save entries of the counts, when a finished story counts, and the picture.
    internal static class AutoStoryVignettesRules
    {
        // How often the story was finished, one save entry per difficulty (Easy Save 2, one Int32
        // each): Normal, Hard, Hard+. Nothing deletes them, neither a new game nor a reset.
        internal static readonly string[] Keys = { "norasStoryN", "norasStoryH", "norasStoryHPlus" };
        internal static readonly string[] Signs = { "N", "H", "H+" };

        // The entry of Hard mode's level (0 off, 1 Hard, 2 Hard+).
        internal static int IndexOf(int hardLevel) { return hardLevel <= 0 ? 0 : hardLevel == 1 ? 1 : 2; }

        // A story that was finished before the mods counted belongs to Normal: finished, and no count
        // anywhere.
        internal static bool CountsAsNormal(bool finished, int[] counts)
        {
            return finished && counts[0] <= 0 && counts[1] <= 0 && counts[2] <= 0;
        }

        // The picture: a square of Size pixels, laid out on a grid of 548.
        internal const int Size = 256;
        const float Grid = 548f;
        static readonly byte[] Ground = { 180, 192, 52 };
        static readonly byte[] Dot = { 171, 176, 62 };
        static readonly byte[] Field = { 29, 124, 61 };
        static readonly byte[] White = { 255, 255, 255 };
        static readonly byte[] Dark = { 25, 45, 25 };
        // Columns of dots along both sides: middle across, middle of the first one down, radius.
        // They repeat every DotStep downwards.
        const float DotStep = 48f;
        static readonly float[][] Dots =
        {
            new[] { 11f, 10.5f, 14f }, new[] { 39f, 35f, 10.8f }, new[] { 60f, 10.5f, 9f }, new[] { 82f, 36f, 6.4f }, new[] { 107f, 17f, 5.4f }, new[] { 130f, 35.5f, 3.4f },
            new[] { 416f, 36.5f, 3.4f }, new[] { 440f, 18f, 5.4f }, new[] { 465f, 37f, 6.4f }, new[] { 487f, 11.5f, 9f }, new[] { 508f, 36f, 10.8f }, new[] { 536f, 11.5f, 14f },
        };
        static readonly float[] FieldBox = { 161f, 17f, 387f, 243f };
        // The sign and the number fill these as far as their shape allows.
        static readonly float[] SignBox = { 180f, 64f, 368f, 196f };
        static readonly float[] CountBox = { 90f, 300f, 458f, 492f };

        // The glyph sheet StoryVignetteGlyphs.png: white on black, one row, all of the same height.
        const string Glyphs = "NH+0123456789";
        static readonly int[] Widths = { 109, 109, 109, 91, 91, 91, 91, 91, 91, 91, 91, 91, 91 };
        internal const int SheetWidth = 1237;
        internal const int SheetHeight = 96;

        // The picture as RGB bytes, rows from the top. sheet: one byte per pixel, rows from the top.
        internal static byte[] Draw(byte[] sheet, string sign, int count)
        {
            var image = new byte[Size * Size * 3];
            float unit = Grid / Size;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float gx = (x + 0.5f) * unit, gy = (y + 0.5f) * unit;
                    int at = (y * Size + x) * 3;
                    Mix(image, at, Ground, 1f);
                    foreach (float[] d in Dots)
                    {
                        float dy = (gy - d[1]) % DotStep;
                        if (dy > DotStep / 2f) { dy -= DotStep; } else if (dy < -DotStep / 2f) { dy += DotStep; }
                        float dx = gx - d[0];
                        // Smooth over about one pixel at the edge.
                        Mix(image, at, Dot, Clamp((d[2] - (float)Math.Sqrt(dx * dx + dy * dy)) / unit + 0.5f));
                    }
                    if (gx >= FieldBox[0] && gx <= FieldBox[2] && gy >= FieldBox[1] && gy <= FieldBox[3]) { Mix(image, at, Field, 1f); }
                }
            }
            Print(image, sheet, sign, SignBox, White);
            Print(image, sheet, count.ToString(System.Globalization.CultureInfo.InvariantCulture), CountBox, Dark);
            return image;
        }

        static void Print(byte[] image, byte[] sheet, string text, float[] box, byte[] color)
        {
            int width = 0;
            foreach (char c in text) { width += Widths[Glyphs.IndexOf(c)]; }
            float unit = Grid / Size;
            // Grid units per pixel of the sheet.
            float scale = Math.Min((box[2] - box[0]) / width, (box[3] - box[1]) / SheetHeight);
            float left = (box[0] + box[2] - width * scale) / 2f, top = (box[1] + box[3] - SheetHeight * scale) / 2f;
            foreach (char c in text)
            {
                int glyph = Glyphs.IndexOf(c), from = 0;
                for (int i = 0; i < glyph; i++) { from += Widths[i]; }
                float right = left + Widths[glyph] * scale, bottom = top + SheetHeight * scale;
                for (int y = Math.Max(0, (int)(top / unit)); y < Size && y * unit < bottom; y++)
                {
                    for (int x = Math.Max(0, (int)(left / unit)); x < Size && x * unit < right; x++)
                    {
                        Mix(image, (y * Size + x) * 3, color, Coverage(sheet, from, Widths[glyph], left, top, scale, x, y, unit));
                    }
                }
                left = right;
            }
        }

        // The glyph's share of a pixel, the mean of 4 x 4 points in it.
        static float Coverage(byte[] sheet, int from, int width, float left, float top, float scale, int x, int y, float unit)
        {
            const int N = 4;
            float sum = 0f;
            for (int k = 0; k < N * N; k++)
            {
                int sx = (int)Math.Floor(((x + (k % N + 0.5f) / N) * unit - left) / scale);
                int sy = (int)Math.Floor(((y + (k / N + 0.5f) / N) * unit - top) / scale);
                if (sx >= 0 && sx < width && sy >= 0 && sy < SheetHeight) { sum += sheet[sy * SheetWidth + from + sx] / 255f; }
            }
            return sum / (N * N);
        }

        static void Mix(byte[] image, int at, byte[] color, float share)
        {
            if (share <= 0f) { return; }
            for (int i = 0; i < 3; i++) { image[at + i] = (byte)Math.Round(image[at + i] + (color[i] - image[at + i]) * share); }
        }

        static float Clamp(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
