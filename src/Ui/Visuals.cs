using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    // Colours, sizes, and small control factories the windows share.
    internal static class Visuals
    {
        static SolidColorBrush Frozen(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        internal static readonly Brush GrayText = Frozen(0x6D, 0x6D, 0x6D);
        internal static readonly Brush Blue = Frozen(0, 102, 204);
        internal static readonly Brush Warning = Frozen(0xB8, 0x86, 0x0B);    // dark goldenrod
        internal static readonly Brush Orange = Frozen(0xFF, 0x8C, 0x00);     // dark orange
        internal static readonly Brush Red = Frozen(0xB2, 0x22, 0x22);        // firebrick
        internal static readonly Brush Green = Frozen(0, 128, 0);
        internal static readonly Brush DarkGreen = Frozen(0, 100, 0);
        internal static readonly Brush ForestGreen = Frozen(0x22, 0x8B, 0x22);     // forest green
        internal static readonly Brush DimGray = Frozen(0x69, 0x69, 0x69);
        internal static readonly Brush Line = Frozen(0xC8, 0xC8, 0xC8);

        // The mods' names are larger than the descriptions below them.
        internal const double BaseFontSize = 16;
        internal const double NameFontSize = 16;
        // The titles of the groups (categories of the mod tabs, areas of the bug list).
        internal const double HeaderFontSize = 26;
        // The headings of the groups inside a category (Road, Weather).
        internal const double SubHeaderFontSize = 1.25 * BaseFontSize;
        internal const double DescriptionFontSize = 14;

        // The icons after a mod's name, and those of the buttons.
        internal const double SignSize = 20;
        const double ButtonIconSize = 20;

        // The window stays resizable by its edges, but has no maximize button.
        internal static void WithoutMaximize(Window window)
        {
            const int GWL_STYLE = -16, WS_MAXIMIZEBOX = 0x10000;
            window.SourceInitialized += (s, e) =>
            {
                var handle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
                SetWindowLong(handle, GWL_STYLE, GetWindowLong(handle, GWL_STYLE) & ~WS_MAXIMIZEBOX);
            };
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);

        // A tooltip that wraps long text; null removes it. Shown on disabled controls too.
        internal static void Tip(FrameworkElement control, string text)
        {
            if (string.IsNullOrEmpty(text)) { ToolTipService.SetToolTip(control, null); return; }
            ToolTipService.SetToolTip(control, new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 });
            ToolTipService.SetShowOnDisabled(control, true);
            ToolTipService.SetInitialShowDelay(control, 300);
            ToolTipService.SetShowDuration(control, 60000);
        }

        internal static TextBlock Text(string text, double size = BaseFontSize, FontWeight? weight = null, Brush brush = null, Thickness? margin = null, bool wrap = true)
        {
            var block = new TextBlock { Text = text, FontSize = size, FontWeight = weight ?? FontWeights.Normal, TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap };
            if (brush != null) { block.Foreground = brush; }
            if (margin != null) { block.Margin = margin.Value; }
            return block;
        }

        // The grey line below a switch, aligned with its text.
        internal static TextBlock Description(string text, double indent) =>
            Text(text, DescriptionFontSize, brush: GrayText, margin: new Thickness(3 + indent, 0, 3, 6));

        // A thin horizontal rule.
        internal static Border Rule(Thickness margin) => new Border { Height = 1, Background = Line, Margin = margin, HorizontalAlignment = HorizontalAlignment.Stretch };

        // A sign after a mod's name: an icon with its own tooltip.
        internal static IconView Sign(IconShape shape, Brush brush, string tip)
        {
            var sign = new IconView(shape, SignSize) { Foreground = brush, Margin = new Thickness(3, 0, 3, 0), Cursor = Cursors.Help };
            Tip(sign, tip);
            return sign;
        }

        // An icon inside a text.
        internal static Inline InText(IconShape shape) =>
            new InlineUIContainer(new IconView(shape, BaseFontSize + 2)) { BaselineAlignment = BaselineAlignment.Center };

        static Style FlatStyle(string key) => (Style)Application.Current.FindResource(key);

        // A small flat icon button; the name is its tooltip and accessible name.
        internal static Button IconButton(IconShape shape, string name)
        {
            var button = new Button
            {
                Content = new IconView(shape, ButtonIconSize),
                Width = 32, Height = 30, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                Style = FlatStyle("FlatButton"),
            };
            AutomationProperties.SetName(button, name);
            return button;
        }

        // The blue help button ("?") of a mod: the whole area reacts.
        internal static Button HelpButton(string name)
        {
            var help = new Button
            {
                Content = new IconView(Icons.Help, SignSize) { Foreground = Blue },
                Width = 26, Height = 24, Margin = new Thickness(0, 0, 3, 0), VerticalAlignment = VerticalAlignment.Center,
                Style = FlatStyle("BlueFlatButton"),
            };
            AutomationProperties.SetName(help, "Help for " + name);
            Tip(help, "Help");
            return help;
        }

        // A horizontal row of elements with the given space between them.
        internal static StackPanel Row(double spacing, params UIElement[] items)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var item in items) { AddWithSpacing(row, item, spacing); }
            return row;
        }

        // Adds an element to a horizontal row, with the space before it unless it is the first.
        internal static void AddWithSpacing(StackPanel row, UIElement item, double spacing)
        {
            if (row.Children.Count > 0 && item is FrameworkElement element) { element.Margin = new Thickness(spacing, 0, 0, 0); }
            row.Children.Add(item);
        }

        // Sets the columns of a grid from a list such as "Auto,*" or "340,Auto".
        internal static void Columns(Grid grid, string spec)
        {
            foreach (var part in spec.Split(',')) { grid.ColumnDefinitions.Add(new ColumnDefinition { Width = Length(part) }); }
        }

        internal static void Rows(Grid grid, string spec)
        {
            foreach (var part in spec.Split(',')) { grid.RowDefinitions.Add(new RowDefinition { Height = Length(part) }); }
        }

        static GridLength Length(string part)
        {
            part = part.Trim();
            if (part == "Auto") { return GridLength.Auto; }
            if (part == "*") { return new GridLength(1, GridUnitType.Star); }
            return new GridLength(double.Parse(part, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
