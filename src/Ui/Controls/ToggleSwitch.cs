using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NorasJalopyMods.App
{
    // A check box drawn as a switch with its text on the right: off (grey, thumb left), on (green,
    // thumb right), and with ThreeState the middle position (amber, thumb centred) for a partial
    // selection. Behaves like a CheckBox (Checked, CheckState, Space key, Click, AutoCheck).
    // Blocked draws it greyed out and ignores clicks while it stays enabled, so its tooltip (the
    // reason) still shows; Windows shows no tooltips on disabled controls.
    internal sealed class ToggleSwitch : CheckBox
    {
        bool blocked;

        public bool Blocked
        {
            get { return blocked; }
            set
            {
                if (blocked == value) { return; }
                blocked = value;
                Cursor = value ? Cursors.No : Cursors.Hand;
                Invalidate();
            }
        }

        internal static readonly Color OffColor = Color.FromArgb(158, 158, 158);
        internal static readonly Color PartialColor = Color.FromArgb(218, 160, 50);
        internal static readonly Color OnColor = Color.FromArgb(0, 150, 90);
        internal static readonly Color DisabledColor = Color.FromArgb(215, 215, 215);
        internal const TextFormatFlags TextFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            AutoSize = true;
            Cursor = Cursors.Hand;
        }

        // Track size and the gap before the text, from the font, so the switch scales with DPI. The
        // track is four fifths of the text's line height, about the height of its capitals, so
        // switch and name look the same height (the mod names use a larger font than the rest).
        internal static Size TrackSize(Font font) { int h = Math.Max(10, (font.Height * 4 + 2) / 5); return new Size(h * 2, h); }
        internal static int Gap(Font font) => font.Height / 2;

        // Left offset of the text; used to align description lines under the text.
        public static int TextIndent(Font font) => TrackSize(font).Width + Gap(font);

        public override Size GetPreferredSize(Size proposedSize)
        {
            var track = TrackSize(Font);
            var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFlags);
            return new Size(track.Width + Gap(Font) + text.Width + 2, Math.Max(track.Height, text.Height) + 4);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            ButtonRenderer.DrawParentBackground(g, ClientRectangle, this);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var size = TrackSize(Font);
            var track = new Rectangle(1, (Height - size.Height) / 2, size.Width - 2, size.Height - 1);
            Color color;
            float position;   // thumb position 0 (left) .. 1 (right)
            switch (CheckState)
            {
                case CheckState.Checked: color = OnColor; position = 1f; break;
                case CheckState.Indeterminate: color = PartialColor; position = 0.5f; break;
                default: color = OffColor; position = 0f; break;
            }
            bool grey = !Enabled || blocked;
            if (grey) { color = DisabledColor; }

            DrawTrack(g, track, color, position);

            var textRect = new Rectangle(TextIndent(Font), 0, Width - TextIndent(Font), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, grey ? SystemColors.GrayText : ForeColor, TextFlags);
            if (Focused && ShowFocusCues)
            {
                var measured = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFlags);
                ControlPaint.DrawFocusRectangle(g, new Rectangle(textRect.X - 1, (Height - measured.Height) / 2, measured.Width + 2, measured.Height));
            }
        }

        // A rounded track in the given colour with the white thumb at position 0 (left) .. 1 (right).
        internal static void DrawTrack(Graphics g, Rectangle track, Color color, float position)
        {
            using (var path = new GraphicsPath())
            {
                int d = track.Height;
                path.AddArc(track.X, track.Y, d, d, 90, 180);
                path.AddArc(track.Right - d, track.Y, d, d, 270, 180);
                path.CloseFigure();
                using (var brush = new SolidBrush(color)) { g.FillPath(brush, path); }
            }
            int inset = Math.Max(2, track.Height / 7);
            int thumb = track.Height - 2 * inset;
            float x = track.X + inset + position * (track.Width - thumb - 2 * inset);
            using (var brush = new SolidBrush(Color.White)) { g.FillEllipse(brush, x, track.Y + inset, thumb, thumb); }
        }

        protected override void OnClick(EventArgs e)
        {
            if (blocked) { return; }
            base.OnClick(e);
        }

        protected override void OnCheckStateChanged(EventArgs e)
        {
            base.OnCheckStateChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }
    }
}
