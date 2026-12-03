using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // A switch with three positions (left, middle, right), each one an option of a mod, drawn like
    // ToggleSwitch with the colour of the chosen option. The text shows the mod's name and the
    // chosen option (only the name with nameOnly, for "Select all"). A click on the track picks the
    // position under the mouse, a click on the text moves to the next position; Space does the same,
    // Left and Right move one position.
    internal sealed class ThreeWaySwitch : Control
    {
        static readonly Color RedColor = Color.FromArgb(200, 70, 60);
        readonly IList<ModOption> options;
        readonly string name;
        readonly bool nameOnly;
        int selected;
        bool blocked;

        public ThreeWaySwitch(string name, IList<ModOption> options, bool nameOnly = false)
        {
            this.name = name;
            this.options = options;
            this.nameOnly = nameOnly;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            TabStop = true;
            AutoSize = true;
            Cursor = Cursors.Hand;
            UpdateText();
        }

        public event EventHandler SelectedIndexChanged;
        // A position picked by mouse or keyboard, also the one already shown (a "Select all" in the
        // middle for mixed mods sets them all to the middle when the middle is picked).
        public event EventHandler Picked;

        // Index into the options (0 = the game's behavior).
        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                if (value < 0 || value >= options.Count || value == selected) { return; }
                selected = value;
                UpdateText();
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        // Greyed out, clicks ignored; stays enabled so its tooltip (the reason) shows.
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

        void UpdateText()
        {
            Text = nameOnly ? name : name + ": " + options[selected].Label;
            if (AutoSize) { Size = GetPreferredSize(Size.Empty); }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            var track = ToggleSwitch.TrackSize(Font);
            var text = TextRenderer.MeasureText(Text, Font, Size.Empty, ToggleSwitch.TextFlags);
            return new Size(track.Width + ToggleSwitch.Gap(Font) + text.Width + 2, Math.Max(track.Height, text.Height) + 4);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateText();
        }

        int IndexAt(int position)
        {
            for (int i = 0; i < options.Count; i++) { if (options[i].Position == position) { return i; } }
            return selected;
        }

        static Color ToneColor(SwitchTone tone)
        {
            switch (tone)
            {
                case SwitchTone.On: return ToggleSwitch.OnColor;
                case SwitchTone.Partial: return ToggleSwitch.PartialColor;
                case SwitchTone.Red: return RedColor;
                default: return ToggleSwitch.OffColor;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var size = ToggleSwitch.TrackSize(Font);
            var track = new Rectangle(1, (Height - size.Height) / 2, size.Width - 2, size.Height - 1);
            bool grey = !Enabled || blocked;
            var option = options[selected];
            ToggleSwitch.DrawTrack(g, track, grey ? ToggleSwitch.DisabledColor : ToneColor(option.Tone), option.Position / 2f);
            int indent = ToggleSwitch.TextIndent(Font);
            var textRect = new Rectangle(indent, 0, Width - indent, Height);
            TextRenderer.DrawText(g, Text, Font, textRect, grey ? SystemColors.GrayText : ForeColor, ToggleSwitch.TextFlags);
            if (Focused && ShowFocusCues)
            {
                var measured = TextRenderer.MeasureText(Text, Font, Size.Empty, ToggleSwitch.TextFlags);
                ControlPaint.DrawFocusRectangle(g, new Rectangle(textRect.X - 1, (Height - measured.Height) / 2, measured.Width + 2, measured.Height));
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (blocked || e.Button != MouseButtons.Left) { return; }
            int width = ToggleSwitch.TrackSize(Font).Width;
            if (e.X < width) { Pick(IndexAt(Math.Min(2, e.X * 3 / width))); }
            else { Next(); }
        }

        void Next() => Pick(IndexAt((options[selected].Position + 1) % 3));

        void Pick(int index)
        {
            SelectedIndex = index;
            Picked?.Invoke(this, EventArgs.Empty);
        }

        protected override bool IsInputKey(Keys keyData) => keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (blocked) { return; }
            int position = options[selected].Position;
            if (e.KeyCode == Keys.Space) { Next(); }
            else if (e.KeyCode == Keys.Left && position > 0) { Pick(IndexAt(position - 1)); }
            else if (e.KeyCode == Keys.Right && position < 2) { Pick(IndexAt(position + 1)); }
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }
}
