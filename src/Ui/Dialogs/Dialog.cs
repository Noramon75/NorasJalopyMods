using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    // A dialog of the app: a box inside the window (DialogLayer), not a window of its own. Its header
    // has an icon, the title, and a close button (X); below it stand the content, which is free, and
    // the buttons, if the dialog asks something. Escape and X give the result Dismissed.
    internal class Dialog
    {
        const double HeaderIconSize = 28, CornerSize = 6;

        readonly List<Button> buttons = new List<Button>();
        Button defaultButton;

        internal Dialog(string title, IconShape icon = null, Brush iconBrush = null)
        {
            Title = title;
            Icon = icon;
            IconBrush = iconBrush ?? Visuals.Blue;
        }

        internal string Title { get; }
        internal IconShape Icon { get; }
        internal Brush IconBrush { get; }
        internal FrameworkElement Content { get; set; }
        // Whether the content scrolls as a whole; off for a content that fills the box by itself.
        internal bool Scrolls { get; set; } = true;
        // The result of a dialog closed without an answer.
        internal object Dismissed { get; set; }

        // Set by the layer that shows the dialog; called with the result.
        internal Action<object> Finished { get; set; }

        internal void Finish(object result) => Finished?.Invoke(result);

        // A button of the dialog, from left to right; its result is asked for when it is clicked.
        // The default button has the focus first and answers Enter.
        internal Button AddButton(string caption, Func<object> result, bool isDefault = false)
        {
            var button = new Button { Content = caption, MinWidth = 88, Padding = new Thickness(12, 4, 12, 4), HorizontalContentAlignment = HorizontalAlignment.Center };
            button.Click += (s, e) => Finish(result());
            buttons.Add(button);
            if (isDefault) { defaultButton = button; }
            return button;
        }

        // The box with everything in it.
        internal Border Build()
        {
            var header = new Grid { Margin = new Thickness(20, 14, 12, 12) };
            Visuals.Columns(header, "Auto,*,Auto");
            if (Icon != null)
            {
                header.Children.Add(new IconView(Icon, HeaderIconSize) { Foreground = IconBrush, Margin = new Thickness(0, 3, 10, 0), VerticalAlignment = VerticalAlignment.Top });
            }
            var title = Visuals.Text(Title, Visuals.HeaderFontSize, FontWeights.SemiBold);
            Grid.SetColumn(title, 1);
            header.Children.Add(title);
            var close = Visuals.IconButton(Icons.Close, "Close");
            close.VerticalAlignment = VerticalAlignment.Top;
            close.Margin = new Thickness(8, 2, 0, 0);
            close.Click += (s, e) => Finish(Dismissed);
            Grid.SetColumn(close, 2);
            header.Children.Add(close);

            var body = new Grid();
            Visuals.Rows(body, "Auto,Auto,*,Auto");
            body.Children.Add(header);
            var rule = Visuals.Rule(new Thickness(0));
            Grid.SetRow(rule, 1);
            body.Children.Add(rule);
            FrameworkElement main = Content;
            if (Scrolls)
            {
                // Focusable, so that the arrow and page keys scroll a dialog without buttons.
                main = new ScrollViewer
                {
                    Content = Content, Focusable = true, FocusVisualStyle = null,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                };
            }
            // On the content, not the scroll viewer: a scrolled content goes up to the box's lines.
            Content.Margin = new Thickness(20, 16, 20, 16);
            // Without a row of buttons the scroll bar would stand over the box's round corner.
            if (Scrolls && buttons.Count == 0) { main.Margin = new Thickness(0, 0, 0, CornerSize); }
            Grid.SetRow(main, 2);
            body.Children.Add(main);
            if (buttons.Count > 0)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                foreach (var button in buttons) { Visuals.AddWithSpacing(row, button, 8); }
                var footer = new Border { Child = row, Padding = new Thickness(20, 12, 20, 12), BorderBrush = Visuals.Line, BorderThickness = new Thickness(0, 1, 0, 0) };
                Grid.SetRow(footer, 3);
                body.Children.Add(footer);
            }
            var box = new Border { Child = body, Background = Brushes.White, BorderBrush = Visuals.DimGray, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(CornerSize) };
            box.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) { e.Handled = true; Finish(Dismissed); }
                else if (e.Key == Key.Enter)
                {
                    // Handled here, also without a default button: Enter must not reach the window's.
                    e.Handled = true;
                    if (defaultButton != null) { defaultButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); }
                    else if (buttons.Count == 0) { Finish(Dismissed); }
                }
            };
            FirstFocus = defaultButton ?? main;
            return box;
        }

        // What has the focus when the dialog opens (set by Build).
        internal UIElement FirstFocus { get; private set; }

        // Shows the dialog in the window and gives its result.
        internal async Task<T> Show<T>(Window owner)
        {
            object result = Answer != null ? Answer(this) ?? Dismissed : await ((DialogWindow)owner).Dialogs.Show(this);
            return result == null ? default(T) : (T)result;
        }

        // Set by the Windows tests (tests/Windows): answers a dialog instead of showing it (null: as
        // closed without an answer), so that no test waits for a click.
        internal static Func<Dialog, object> Answer;
    }
}
