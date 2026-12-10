using System;
using System.Windows;
using System.Windows.Controls;

namespace NorasJalopyMods.App
{
    // The panel of the navigation column: the entries stand below each other from the top, the last
    // BottomCount entries (in their order) at the bottom of the column. Space between entries is
    // the margin of the entry itself.
    internal sealed class NavPanel : Panel
    {
        public static readonly DependencyProperty BottomCountProperty =
            DependencyProperty.Register(nameof(BottomCount), typeof(int), typeof(NavPanel), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public int BottomCount { get => (int)GetValue(BottomCountProperty); set => SetValue(BottomCountProperty, value); }

        protected override Size MeasureOverride(Size available)
        {
            double height = 0, width = 0;
            foreach (UIElement child in InternalChildren)
            {
                child.Measure(new Size(available.Width, double.PositiveInfinity));
                height += child.DesiredSize.Height;
                width = Math.Max(width, child.DesiredSize.Width);
            }
            return new Size(double.IsInfinity(available.Width) ? width : available.Width, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            int count = InternalChildren.Count;
            int firstBottom = Math.Max(0, count - BottomCount);
            double bottomHeight = 0;
            for (int i = firstBottom; i < count; i++) { bottomHeight += InternalChildren[i].DesiredSize.Height; }
            double top = 0, bottom = Math.Max(0, finalSize.Height - bottomHeight);
            for (int i = 0; i < count; i++)
            {
                var child = InternalChildren[i];
                double y = i < firstBottom ? top : bottom;
                child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                if (i < firstBottom) { top += child.DesiredSize.Height; } else { bottom += child.DesiredSize.Height; }
            }
            return finalSize;
        }
    }
}
