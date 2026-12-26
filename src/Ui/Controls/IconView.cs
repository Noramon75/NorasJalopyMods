using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    // Draws an icon (Icons) in a square of the given size, in the text colour around it unless
    // Foreground is set. Mark adds "not allowed" or "required" to it.
    internal sealed class IconView : FrameworkElement
    {
        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(IconView),
            new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(nameof(Shape), typeof(IconShape), typeof(IconView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty MarkProperty = DependencyProperty.Register(nameof(Mark), typeof(IconMark), typeof(IconView),
            new FrameworkPropertyMetadata(IconMark.None, FrameworkPropertyMetadataOptions.AffectsRender));

        readonly double size;

        public IconView(IconShape shape, double size)
        {
            this.size = size;
            Shape = shape;
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
        }

        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
        public IconShape Shape { get => (IconShape)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }
        public IconMark Mark { get => (IconMark)GetValue(MarkProperty); set => SetValue(MarkProperty, value); }

        protected override Size MeasureOverride(Size availableSize) => new Size(size, size);

        protected override void OnRender(DrawingContext context)
        {
            // The whole square reacts to the mouse (tooltips), not only the lines.
            context.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            if (Shape == null) { return; }
            double scale = size / IconShape.Side;
            context.PushTransform(new MatrixTransform(scale, 0, 0, scale, 0, size));
            context.DrawGeometry(Foreground, null, Shape.With(Mark));
            context.Pop();
        }
    }
}
