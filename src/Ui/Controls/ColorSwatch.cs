using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    // A colour field: a swatch that opens a dialog with a slider per channel (WPF has no colour
    // picker of its own). ColorChanged fires when the dialog is confirmed with a new colour.
    internal sealed class ColorSwatch : Border
    {
        Color color;

        public ColorSwatch(Color color)
        {
            this.color = color;
            Width = 36;
            Height = 22;
            BorderBrush = Visuals.DimGray;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(2);
            Cursor = Cursors.Hand;
            Background = new SolidColorBrush(color);
            Focusable = true;
            MouseLeftButtonUp += (s, e) => Choose();
            KeyDown += (s, e) => { if (e.Key == Key.Space || e.Key == Key.Enter) { Choose(); e.Handled = true; } };
        }

        public event EventHandler ColorChanged;

        public Color Color => color;

        async void Choose()
        {
            var chosen = await new ColorDialog(color).Show<Color?>(Window.GetWindow(this));
            if (chosen == null || chosen.Value == color) { return; }
            color = chosen.Value;
            Background = new SolidColorBrush(color);
            ColorChanged?.Invoke(this, EventArgs.Empty);
        }

        // Red, green, and blue sliders with a preview.
        internal sealed class ColorDialog : Dialog
        {
            readonly Slider[] sliders = new Slider[3];
            readonly Border preview = new Border { Height = 36, BorderBrush = Visuals.DimGray, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 10) };
            readonly TextBlock[] values = new TextBlock[3];

            internal ColorDialog(Color start) : base("Colour")
            {
                var table = new Grid();
                Visuals.Columns(table, "Auto,300,Auto");
                string[] names = { "Red", "Green", "Blue" };
                byte[] initial = { start.R, start.G, start.B };
                for (int i = 0; i < 3; i++)
                {
                    table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    var name = new TextBlock { Text = names[i], VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 10, 4) };
                    sliders[i] = new Slider { Minimum = 0, Maximum = 255, Value = initial[i], SmallChange = 1, LargeChange = 16, IsSnapToTickEnabled = true, TickFrequency = 1, VerticalAlignment = VerticalAlignment.Center };
                    values[i] = new TextBlock { Width = 34, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                    sliders[i].ValueChanged += (s, e) => Update();
                    Grid.SetRow(name, i);
                    Grid.SetRow(sliders[i], i);
                    Grid.SetColumn(sliders[i], 1);
                    Grid.SetRow(values[i], i);
                    Grid.SetColumn(values[i], 2);
                    table.Children.Add(name);
                    table.Children.Add(sliders[i]);
                    table.Children.Add(values[i]);
                }
                Content = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, Children = { preview, table } };
                AddButton("OK", () => (Color?)Current(), true);
                AddButton("Cancel", () => null);
                Update();
            }

            Color Current() => Color.FromRgb((byte)sliders[0].Value, (byte)sliders[1].Value, (byte)sliders[2].Value);

            void Update()
            {
                for (int i = 0; i < 3; i++) { values[i].Text = ((int)sliders[i].Value).ToString(); }
                preview.Background = new SolidColorBrush(Current());
            }
        }
    }
}
