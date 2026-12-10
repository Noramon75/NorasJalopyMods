using System.Windows;
using System.Windows.Controls;

namespace NorasJalopyMods.App
{
    // A framed group with a bold title on top, like the categories of the mod tabs; the rows go
    // into Body. (WPF's own GroupBox has a different frame and needs a style for the look.)
    internal sealed class GroupBox : Border
    {
        public StackPanel Body { get; } = new StackPanel();

        public GroupBox(string title)
        {
            BorderBrush = Visuals.Line;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(4);
            Padding = new Thickness(10, 6, 10, 6);
            // The space between stacked groups.
            Margin = new Thickness(0, 0, 0, 8);
            var outer = new StackPanel();
            if (!string.IsNullOrEmpty(title)) { outer.Children.Add(Visuals.Text(title, Visuals.HeaderFontSize, FontWeights.SemiBold, margin: new Thickness(0, 0, 0, 4))); }
            outer.Children.Add(Body);
            Child = outer;
        }
    }
}
