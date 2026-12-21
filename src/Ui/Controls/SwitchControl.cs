using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    internal enum CheckState { Unchecked, Checked, Indeterminate }

    // The look and the common behaviour of the app's switches: a rounded track with a white thumb and
    // the text on its right, greyed out while Blocked (clicks ignored, the control stays enabled so
    // its tooltip, the reason, still shows) or disabled. Drawn by the control itself.
    internal abstract class SwitchBase : Control
    {
        internal static readonly Color OffColor = Color.FromRgb(158, 158, 158);
        internal static readonly Color PartialColor = Color.FromRgb(218, 160, 50);
        internal static readonly Color OnColor = Color.FromRgb(0, 150, 90);
        internal static readonly Color DisabledColor = Color.FromRgb(215, 215, 215);

        internal const double TrackWidth = 34;
        internal const double TrackHeight = 17;
        internal const double Gap = 9;

        // Left offset of the text; descriptions below a switch are indented by it.
        internal static double TextIndent => TrackWidth + Gap;

        string text = "";
        bool blocked;
        bool pressed;
        bool mouseFocus;
        bool showFocus;

        protected SwitchBase()
        {
            Focusable = true;
            Cursor = Cursors.Hand;
            FocusVisualStyle = null;
            FontSize = Visuals.NameFontSize;
            SnapsToDevicePixels = true;
        }

        public string Text
        {
            get => text;
            set { text = value ?? ""; InvalidateMeasure(); InvalidateVisual(); }
        }

        // Greyed out, clicks ignored; stays enabled so its tooltip (the reason) shows.
        public bool Blocked
        {
            get => blocked;
            set
            {
                if (blocked == value) { return; }
                blocked = value;
                Cursor = value ? Cursors.No : Cursors.Hand;
                InvalidateVisual();
            }
        }

        protected bool Grey => !IsEnabled || blocked;

        FormattedText Format()
        {
            Brush brush = Grey ? Visuals.GrayText : Foreground ?? Brushes.Black;
            return new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), FontSize, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var formatted = Format();
            double width = text.Length == 0 ? TrackWidth + 2 : TrackWidth + Gap + formatted.WidthIncludingTrailingWhitespace + 2;
            double height = Math.Max(TrackHeight, text.Length == 0 ? 0 : formatted.Height) + 6;
            return new Size(width, height);
        }

        // The track colour and the thumb position 0 (left) .. 1 (right) of the current state.
        protected abstract Color TrackColor { get; }
        protected abstract double ThumbPosition { get; }

        protected override void OnRender(DrawingContext context)
        {
            // The transparent fill makes the whole area hit-testable.
            context.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            double top = (RenderSize.Height - TrackHeight) / 2;
            var track = new Rect(1, top, TrackWidth - 2, TrackHeight);
            DrawTrack(context, track, Grey ? DisabledColor : TrackColor, ThumbPosition);
            if (text.Length == 0) { return; }
            var formatted = Format();
            var origin = new Point(TextIndent, (RenderSize.Height - formatted.Height) / 2);
            context.DrawText(formatted, origin);
            if (showFocus)
            {
                var pen = new Pen(Brushes.Gray, 1) { DashStyle = DashStyles.Dot };
                context.DrawRectangle(null, pen, new Rect(origin.X - 2, origin.Y - 1, formatted.Width + 4, formatted.Height + 2));
            }
        }

        // A rounded track in the given colour with the white thumb at position 0 (left) .. 1 (right).
        internal static void DrawTrack(DrawingContext context, Rect track, Color color, double position)
        {
            context.DrawRoundedRectangle(new SolidColorBrush(color), null, track, track.Height / 2, track.Height / 2);
            double inset = Math.Max(2, track.Height / 7);
            double thumb = track.Height - 2 * inset;
            double x = track.X + inset + position * (track.Width - thumb - 2 * inset);
            context.DrawEllipse(Brushes.White, null, new Point(x + thumb / 2, track.Y + inset + thumb / 2), thumb / 2, thumb / 2);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            mouseFocus = true;
            Focus();
            mouseFocus = false;
            pressed = true;
            CaptureMouse();
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!pressed) { return; }
            pressed = false;
            ReleaseMouseCapture();
            var point = e.GetPosition(this);
            if (!blocked && new Rect(RenderSize).Contains(point)) { Activate(point.X); }
            e.Handled = true;
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            pressed = false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (blocked || e.Handled) { return; }
            if (OnKey(e.Key)) { e.Handled = true; }
        }

        // A click at the given x position (relative to the control).
        protected abstract void Activate(double x);

        // A click on the text, ignored while Blocked or disabled like a mouse click.
        internal void PerformClick()
        {
            if (!blocked && IsEnabled) { Activate(TrackWidth + 1); }
        }

        // A key press; true when the switch used it.
        protected virtual bool OnKey(Key key)
        {
            if (key != Key.Space) { return false; }
            Activate(TrackWidth + 1);
            return true;
        }

        // The dotted focus frame shows only for keyboard focus, not after a click.
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnGotKeyboardFocus(e); showFocus = !mouseFocus; InvalidateVisual(); }
        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnLostKeyboardFocus(e); showFocus = false; InvalidateVisual(); }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsEnabledProperty || change.Property == ForegroundProperty) { InvalidateVisual(); }
            else if (change.Property == FontSizeProperty || change.Property == FontWeightProperty || change.Property == FontFamilyProperty) { InvalidateMeasure(); InvalidateVisual(); }
        }
    }

    // An on/off switch (green, thumb right) with, for "Select all", a middle position (amber, thumb
    // centred) for a partial selection. Checked/CheckState change it; with AutoCheck a click toggles it,
    // without it (the "Select all" switches) only Click is raised and the window sets the state.
    internal sealed class ToggleSwitch : SwitchBase
    {
        CheckState state;

        public bool AutoCheck { get; set; } = true;

        public event EventHandler CheckedChanged;
        public event EventHandler Click;

        public CheckState CheckState
        {
            get => state;
            set
            {
                if (state == value) { return; }
                bool was = Checked;
                state = value;
                InvalidateVisual();
                if (was != Checked) { CheckedChanged?.Invoke(this, EventArgs.Empty); }
            }
        }

        public bool Checked
        {
            get => state == CheckState.Checked;
            set => CheckState = value ? CheckState.Checked : CheckState.Unchecked;
        }

        protected override Color TrackColor => state == CheckState.Checked ? OnColor : state == CheckState.Indeterminate ? PartialColor : OffColor;
        protected override double ThumbPosition => state == CheckState.Checked ? 1 : state == CheckState.Indeterminate ? 0.5 : 0;

        protected override void Activate(double x)
        {
            if (AutoCheck) { Checked = !Checked; }
            Click?.Invoke(this, EventArgs.Empty);
        }
    }

    // A switch with three positions (left, middle, right), each one an option of a mod, drawn like
    // ToggleSwitch with the colour of the chosen option. The text shows the mod's name and the
    // chosen option (only the name with nameOnly, for "Select all"). A click on the track picks the
    // position under the mouse, a click on the text moves to the next position; Space does the same,
    // Left and Right move one position.
    internal sealed class ThreeWaySwitch : SwitchBase
    {
        static readonly Color RedColor = Color.FromRgb(200, 70, 60);
        readonly IList<ModOption> options;
        readonly string name;
        readonly bool nameOnly;
        int selected;

        public ThreeWaySwitch(string name, IList<ModOption> options, bool nameOnly = false)
        {
            this.name = name;
            this.options = options;
            this.nameOnly = nameOnly;
            UpdateText();
        }

        public event EventHandler SelectedIndexChanged;
        // A position picked by mouse or keyboard, also the one already shown (a "Select all" in the
        // middle for mixed mods sets them all to the middle when the middle is picked).
        public event EventHandler Picked;

        // Index into the options (0 = the game's behavior).
        public int SelectedIndex
        {
            get => selected;
            set
            {
                if (value < 0 || value >= options.Count || value == selected) { return; }
                selected = value;
                UpdateText();
                InvalidateVisual();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        void UpdateText() => Text = nameOnly ? name : name + ": " + options[selected].Label;

        protected override Color TrackColor
        {
            get
            {
                switch (options[selected].Tone)
                {
                    case SwitchTone.On: return OnColor;
                    case SwitchTone.Partial: return PartialColor;
                    case SwitchTone.Red: return RedColor;
                    default: return OffColor;
                }
            }
        }

        protected override double ThumbPosition => options[selected].Position / 2.0;

        int IndexAt(int position)
        {
            for (int i = 0; i < options.Count; i++) { if (options[i].Position == position) { return i; } }
            return selected;
        }

        protected override void Activate(double x)
        {
            if (x < TrackWidth) { Pick(IndexAt(Math.Min(2, (int)(x * 3 / TrackWidth)))); }
            else { Pick(IndexAt((options[selected].Position + 1) % 3)); }
        }

        internal void Pick(int index)
        {
            SelectedIndex = index;
            Picked?.Invoke(this, EventArgs.Empty);
        }

        protected override bool OnKey(Key key)
        {
            int position = options[selected].Position;
            if (key == Key.Left && position > 0) { Pick(IndexAt(position - 1)); return true; }
            if (key == Key.Right && position < 2) { Pick(IndexAt(position + 1)); return true; }
            if (key == Key.Space) { Pick(IndexAt((position + 1) % 3)); return true; }
            return false;
        }
    }
}
