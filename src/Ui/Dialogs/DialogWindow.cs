using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    // A window that shows its dialogs inside itself (DialogLayer).
    internal abstract class DialogWindow : Window
    {
        internal const double StartWidth = 1020, StartHeight = 840;

        internal DialogLayer Dialogs { get; private set; }

        protected DialogWindow()
        {
            Title = AppInfo.Title;
            FontSize = Visuals.BaseFontSize;
            Width = StartWidth;
            Height = StartHeight;
            MinWidth = 800;
            MinHeight = 560;
            UseLayoutRounding = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        // The window's content, and the part of it the dialogs are placed in.
        protected void SetContent(FrameworkElement content, FrameworkElement dialogArea)
        {
            Dialogs = new DialogLayer(content, dialogArea);
            Content = new Grid { Children = { content, Dialogs } };
        }
    }

    // An empty window for what has to be asked or said before the main window exists (the game
    // folder); the main window takes its place. Closed by the user, its dialogs count as cancelled.
    internal sealed class StartWindow : DialogWindow
    {
        internal StartWindow()
        {
            var empty = new Border();
            SetContent(empty, empty);
            // Nothing to shade here.
            Dialogs.Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            Closed += (s, e) => Dialogs.Close();
        }
    }
}
