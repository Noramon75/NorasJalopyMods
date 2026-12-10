using System;
using System.Windows;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    // A small beetle in the blue of the mods' "?": the symbol behind "S.C.R.E.W. Bugs" that opens the
    // list of the fixes. Drawn by the app, since emoji glyphs look different on each system.
    internal sealed class BugGlyph : FrameworkElement
    {
        protected override Size MeasureOverride(Size availableSize) => new Size(26, 24);

        protected override void OnRender(DrawingContext context)
        {
            // The beetle fits a square of the smaller side, centred: body, head, legs, and feelers.
            double w = ActualWidth, h = ActualHeight;
            double s = Math.Min(w, h) * 0.8;
            double x = (w - s) / 2, y = (h - s) / 2;
            Brush blue = Visuals.Blue;
            var pen = new Pen(blue, Math.Max(1, s / 14)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            // Legs: three on each side, from the body's middle outwards.
            for (int i = 0; i < 3; i++)
            {
                double ly = y + s * (0.45 + i * 0.17);
                context.DrawLine(pen, new Point(x + s * 0.5, ly), new Point(x + s * 0.1, ly + s * (i - 1) * 0.08));
                context.DrawLine(pen, new Point(x + s * 0.5, ly), new Point(x + s * 0.9, ly + s * (i - 1) * 0.08));
            }
            // Feelers.
            context.DrawLine(pen, new Point(x + s * 0.44, y + s * 0.22), new Point(x + s * 0.3, y + s * 0.04));
            context.DrawLine(pen, new Point(x + s * 0.56, y + s * 0.22), new Point(x + s * 0.7, y + s * 0.04));
            // Head and body, the body split by a light line between the wing cases.
            Ellipse(context, blue, x + s * 0.36, y + s * 0.16, s * 0.28, s * 0.22);
            Ellipse(context, blue, x + s * 0.25, y + s * 0.32, s * 0.5, s * 0.62);
            context.DrawLine(new Pen(Brushes.White, Math.Max(1, s / 18)), new Point(x + s * 0.5, y + s * 0.38), new Point(x + s * 0.5, y + s * 0.9));
        }

        // An ellipse in the rectangle at (x, y) of the given size.
        static void Ellipse(DrawingContext context, Brush brush, double x, double y, double width, double height) =>
            context.DrawEllipse(brush, null, new Point(x + width / 2, y + height / 2), width / 2, height / 2);
    }
}
