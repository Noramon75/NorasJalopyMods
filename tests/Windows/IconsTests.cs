using System.Linq;
using System.Reflection;
using NorasJalopyMods.App;

namespace NorasJalopyMods.Windows.Tests
{
    public class IconsTests
    {
        // Every path is read as an SVG path of the symbols' square; each mark changes the shape and stays inside.
        [Fact]
        public void Every_icon_draws_inside_its_square_plain_and_with_each_mark()
        {
            var shapes = typeof(Icons).GetFields(BindingFlags.Static | BindingFlags.NonPublic).Where(f => f.FieldType == typeof(IconShape)).ToList();
            Assert.NotEmpty(shapes);
            Assert.All(shapes, f =>
            {
                var shape = (IconShape)f.GetValue(null);
                foreach (var mark in new[] { IconMark.None, IconMark.Struck, IconMark.Required })
                {
                    var geometry = shape.With(mark);
                    Assert.True(geometry.GetArea() > 0);
                    if (mark != IconMark.None) { Assert.NotEqual(shape.With(IconMark.None).GetArea(), geometry.GetArea()); }
                    Assert.InRange(geometry.Bounds.Left, 0, IconShape.Side);
                    Assert.InRange(geometry.Bounds.Right, 0, IconShape.Side);
                    Assert.InRange(geometry.Bounds.Top, -IconShape.Side, 0);
                    Assert.InRange(geometry.Bounds.Bottom, -IconShape.Side, 0);
                }
            });
        }
    }
}
