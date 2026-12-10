using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NorasJalopyMods.App;

namespace NorasJalopyMods.Windows.Tests
{
    // Finding controls in the logical tree (pages that are not shown are not attached to the window,
    // so a search starts at each page), and pictures of windows.
    internal static class UiTree
    {
        public static IEnumerable<DependencyObject> All(DependencyObject root)
        {
            yield return root;
            foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            {
                foreach (var d in All(child)) { yield return d; }
            }
        }

        public static IEnumerable<DependencyObject> All(MainWindow main) =>
            main.Pages.SelectMany(p => All(p.Value)).Concat(All((DependencyObject)main.Content)).Distinct();

        public static IEnumerable<string> Texts(DependencyObject root) => All(root).OfType<TextBlock>().Select(t => t.Text);

        public static Button ButtonNamed(IEnumerable<DependencyObject> all, string name) =>
            all.OfType<Button>().Single(b => AutomationProperties.GetName(b) == name);

        // The nearest GroupBox around the control, and its title.
        public static App.GroupBox GroupOf(DependencyObject d)
        {
            while (d != null && !(d is App.GroupBox)) { d = LogicalTreeHelper.GetParent(d); }
            return (App.GroupBox)d;
        }

        public static string Title(App.GroupBox group) => ((StackPanel)group.Child).Children.OfType<TextBlock>().First().Text;

        // A window shown off the screen, so that it lays out and draws without being in the way.
        public static void ShowOffScreen(Window window)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = -10000;
            window.Top = -10000;
            window.ShowInTaskbar = false;
            window.ShowActivated = false;
            window.Show();
            window.UpdateLayout();
        }

        // A picture of the window's content to NJM_PICTURES, when set.
        public static void Picture(Window window, string name)
        {
            string dir = TestEnvironment.PictureDir;
            if (string.IsNullOrEmpty(dir)) { return; }
            Directory.CreateDirectory(dir);
            window.UpdateLayout();
            var content = (FrameworkElement)window.Content;
            double scale = VisualTreeHelper.GetDpi(content).DpiScaleX;
            var bitmap = new RenderTargetBitmap((int)(content.ActualWidth * scale), (int)(content.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(content);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(dir, name + ".png"));
            encoder.Save(file);
        }
    }
}
