using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace NorasJalopyMods.App
{
    // A number field with up and down buttons, limited to a range (WPF has no numeric field of its
    // own). The text is read when the field loses the focus or Enter is pressed; text that is not a
    // number in the range returns to the last value. Up, Down, and the mouse wheel step by Increment.
    internal sealed class NumberBox : Grid
    {
        readonly TextBox box = new TextBox { VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(4, 2, 4, 2) };
        readonly RepeatButton up = Arrow("▲");
        readonly RepeatButton down = Arrow("▼");
        readonly decimal minimum, maximum, increment;
        readonly int decimals;
        decimal value;

        public NumberBox(decimal minimum, decimal maximum, decimal value, int decimals, decimal increment)
        {
            this.minimum = minimum;
            this.maximum = Math.Max(minimum, maximum);
            this.increment = increment;
            this.decimals = decimals;
            this.value = Clamp(value);
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition());
            RowDefinitions.Add(new RowDefinition());
            Children.Add(box);
            SetRowSpan(box, 2);
            SetColumn(up, 1);
            SetColumn(down, 1);
            SetRow(down, 1);
            Children.Add(up);
            Children.Add(down);
            Height = 26;
            Show();
            up.Click += (s, e) => Step(1);
            down.Click += (s, e) => Step(-1);
            box.LostFocus += (s, e) => Commit();
            box.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Up) { Step(1); e.Handled = true; }
                else if (e.Key == Key.Down) { Step(-1); e.Handled = true; }
                else if (e.Key == Key.Enter) { Commit(); }
            };
            box.PreviewMouseWheel += (s, e) =>
            {
                if (!box.IsKeyboardFocused) { return; }
                Step(e.Delta > 0 ? 1 : -1);
                e.Handled = true;
            };
        }

        public event EventHandler ValueChanged;

        public decimal Value
        {
            get => value;
            set => Set(value);
        }

        static RepeatButton Arrow(string glyph) => new RepeatButton
        {
            Content = new TextBlock { Text = glyph, FontSize = 6, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            Width = 18, Focusable = false, Padding = new Thickness(0),
        };

        decimal Clamp(decimal v) => Math.Round(Math.Min(maximum, Math.Max(minimum, v)), decimals);

        string Format(decimal v) => v.ToString((decimals == 0 ? "N0" : "N" + decimals), CultureInfo.CurrentCulture);

        void Show() => box.Text = Format(value);

        void Step(int direction) => Set(value + direction * increment);

        void Set(decimal v)
        {
            v = Clamp(v);
            Show();
            if (v == value) { return; }
            value = v;
            Show();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        void Commit()
        {
            decimal parsed;
            if (decimal.TryParse(box.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out parsed) && parsed >= minimum && parsed <= maximum) { Set(parsed); }
            else { Show(); }
        }
    }
}
