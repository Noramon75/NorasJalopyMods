using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NorasJalopyMods.App
{
    // A flat button like the mods' blue "?" that draws a small beetle instead of text: the symbol
    // behind "S.C.R.E.W. Bugs" that opens the list of the fixes. Drawn by the app, since emoji
    // glyphs look different on each Windows version and are drawn without colour by WinForms.
    internal sealed class BugButton : Button
    {
        internal static readonly Color Blue = Color.FromArgb(0, 102, 204);

        public BugButton()
        {
            Size = new Size(26, 24);
            Padding = Padding.Empty;
            FlatStyle = FlatStyle.Flat;
            BackColor = Color.Transparent;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            Text = string.Empty;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = Color.FromArgb(40, Blue);
            FlatAppearance.MouseDownBackColor = Color.FromArgb(80, Blue);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // The beetle fits a square of the smaller side, centred: body, head, legs, and feelers.
            float s = System.Math.Min(ClientSize.Width, ClientSize.Height) * 0.8f;
            float x = (ClientSize.Width - s) / 2f, y = (ClientSize.Height - s) / 2f;
            using (var pen = new Pen(Blue, System.Math.Max(1f, s / 14f)))
            using (var brush = new SolidBrush(Blue))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                // Legs: three on each side, from the body's middle outwards.
                for (int i = 0; i < 3; i++)
                {
                    float ly = y + s * (0.45f + i * 0.17f);
                    g.DrawLine(pen, x + s * 0.5f, ly, x + s * 0.1f, ly + s * (i - 1) * 0.08f);
                    g.DrawLine(pen, x + s * 0.5f, ly, x + s * 0.9f, ly + s * (i - 1) * 0.08f);
                }
                // Feelers.
                g.DrawLine(pen, x + s * 0.44f, y + s * 0.22f, x + s * 0.3f, y + s * 0.04f);
                g.DrawLine(pen, x + s * 0.56f, y + s * 0.22f, x + s * 0.7f, y + s * 0.04f);
                // Head and body, the body split by a light line between the wing cases.
                g.FillEllipse(brush, x + s * 0.36f, y + s * 0.16f, s * 0.28f, s * 0.22f);
                g.FillEllipse(brush, x + s * 0.25f, y + s * 0.32f, s * 0.5f, s * 0.62f);
                using (var split = new Pen(Color.White, System.Math.Max(1f, s / 18f)))
                {
                    g.DrawLine(split, x + s * 0.5f, y + s * 0.38f, x + s * 0.5f, y + s * 0.9f);
                }
            }
            if (Focused && ShowFocusCues) { ControlPaint.DrawFocusRectangle(g, ClientRectangle); }
        }
    }
}
