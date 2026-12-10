using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    // A colour field: a swatch that opens a small window with a slider per channel (WPF has no
    // colour picker of its own). ColorChanged fires when the window is confirmed with a new colour.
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

        void Choose()
        {
            var chosen = ColorWindow.Ask(Window.GetWindow(this), color);
            if (chosen == null || chosen.Value == color) { return; }
            color = chosen.Value;
            Background = new SolidColorBrush(color);
            ColorChanged?.Invoke(this, EventArgs.Empty);
        }

        // Red, green, and blue sliders with a preview.
        sealed class ColorWindow : Window
        {
            readonly Slider[] sliders = new Slider[3];
            readonly Border preview = new Border { Height = 36, BorderBrush = Visuals.DimGray, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 10) };
            readonly TextBlock[] values = new TextBlock[3];

            ColorWindow(Window owner, Color start)
            {
                Title = "Colour";
                Owner = owner;
                ResizeMode = ResizeMode.NoResize;
                ShowInTaskbar = false;
                SizeToContent = SizeToContent.WidthAndHeight;
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
                FontSize = Visuals.BaseFontSize;
                var table = new Grid();
                Visuals.Columns(table, "Auto,260,Auto");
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
                var ok = new Button { Content = "OK", MinWidth = 84, IsDefault = true, Padding = new Thickness(10, 3, 10, 3) };
                ok.Click += (s, e) => DialogHost.Finish(this, (Color?)Current());
                var cancel = new Button { Content = "Cancel", MinWidth = 84, IsCancel = true, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
                cancel.Click += (s, e) => DialogHost.Finish(this, null);
                var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0), Children = { ok, cancel } };
                Content = new StackPanel { Margin = new Thickness(16), Children = { preview, table, buttons } };
                Update();
            }

            Color Current() => Color.FromRgb((byte)sliders[0].Value, (byte)sliders[1].Value, (byte)sliders[2].Value);

            void Update()
            {
                for (int i = 0; i < 3; i++) { values[i].Text = ((int)sliders[i].Value).ToString(); }
                preview.Background = new SolidColorBrush(Current());
            }

            internal static Color? Ask(Window owner, Color start) => DialogHost.ShowModal<Color?>(new ColorWindow(owner, start));
        }
    }
}
