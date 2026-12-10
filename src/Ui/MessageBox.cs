using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    internal enum MsgButtons { Ok, OkCancel, YesNo, YesNoCancel, RetryCancel }
    internal enum MsgResult { None, Ok, Cancel, Yes, No, Retry }
    internal enum MsgIcon { None, Information, Question, Warning, Error }

    // The app's message boxes: a modal window with a symbol, the text, and the buttons, styled like the
    // other windows instead of the system's box. Escape and the close button answer like Cancel, else
    // No, else OK.
    internal static class MessageBox
    {
        // defaultButton: the index of the button that has the focus and answers Enter.
        internal static Task<MsgResult> Show(Window owner, string text, string title, MsgButtons buttons = MsgButtons.Ok,
            MsgIcon icon = MsgIcon.Information, int defaultButton = 0) =>
            Task.FromResult(Ask(owner, text, title, buttons, icon, defaultButton));

        // The same, answered when the dialog is closed (ShowDialog runs its own message loop).
        internal static MsgResult Ask(Window owner, string text, string title, MsgButtons buttons = MsgButtons.Ok,
            MsgIcon icon = MsgIcon.Information, int defaultButton = 0)
        {
            // A window that is not shown cannot own a dialog (setting Owner throws); the dialog is
            // then centred on the screen.
            if (owner != null && !owner.IsVisible) { owner = null; }
            var dialog = new Window
            {
                Title = title, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, SizeToContent = SizeToContent.WidthAndHeight,
                MaxWidth = 620, MaxHeight = 720, MinWidth = 320, Owner = owner,
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                FontSize = Visuals.BaseFontSize,
            };
            var choices = Buttons(buttons);
            MsgResult dismiss = choices.Contains(MsgResult.Cancel) ? MsgResult.Cancel : choices.Contains(MsgResult.No) ? MsgResult.No : MsgResult.Ok;

            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            Button focus = null;
            for (int i = 0; i < choices.Count; i++)
            {
                MsgResult result = choices[i];
                var button = new Button { Content = Caption(result), MinWidth = 84, Padding = new Thickness(10, 3, 10, 3), HorizontalContentAlignment = HorizontalAlignment.Center };
                button.Click += (s, e) => DialogHost.Finish(dialog, result);
                if (i == defaultButton) { focus = button; button.IsDefault = true; }
                Visuals.AddWithSpacing(row, button, 8);
            }
            // A read-only text box, so the text can be selected and copied.
            var message = new TextBox
            {
                Text = text, TextWrapping = TextWrapping.Wrap, IsReadOnly = true, BorderThickness = new Thickness(0), Background = Brushes.Transparent,
                MaxWidth = 480, VerticalAlignment = VerticalAlignment.Center,
            };
            var body = new Grid { Margin = new Thickness(20, 18, 20, 16) };
            Visuals.Columns(body, "Auto,*");
            Visuals.Rows(body, "*,Auto");
            if (icon != MsgIcon.None)
            {
                var symbol = Symbol(icon);
                Grid.SetRow(symbol, 0);
                body.Children.Add(symbol);
            }
            var scroll = new ScrollViewer { Content = message, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxHeight = 560 };
            Grid.SetColumn(scroll, 1);
            body.Children.Add(scroll);
            Grid.SetRow(row, 1);
            Grid.SetColumnSpan(row, 2);
            body.Children.Add(row);
            dialog.Content = body;
            dialog.KeyDown += (s, e) => { if (e.Key == Key.Escape) { e.Handled = true; DialogHost.Finish(dialog, dismiss); } };
            dialog.ContentRendered += (s, e) => focus?.Focus();

            MsgResult answer = DialogHost.ShowModal<MsgResult>(dialog);
            return answer == MsgResult.None ? dismiss : answer;
        }

        static List<MsgResult> Buttons(MsgButtons buttons)
        {
            switch (buttons)
            {
                case MsgButtons.OkCancel: return new List<MsgResult> { MsgResult.Ok, MsgResult.Cancel };
                case MsgButtons.YesNo: return new List<MsgResult> { MsgResult.Yes, MsgResult.No };
                case MsgButtons.YesNoCancel: return new List<MsgResult> { MsgResult.Yes, MsgResult.No, MsgResult.Cancel };
                case MsgButtons.RetryCancel: return new List<MsgResult> { MsgResult.Retry, MsgResult.Cancel };
                default: return new List<MsgResult> { MsgResult.Ok };
            }
        }

        static string Caption(MsgResult result) => result == MsgResult.Ok ? "OK" : result.ToString();

        // A round badge with a letter, in the colour of the kind of message.
        static FrameworkElement Symbol(MsgIcon icon)
        {
            string glyph; Color color;
            switch (icon)
            {
                case MsgIcon.Question: glyph = "?"; color = Color.FromRgb(0, 102, 204); break;
                case MsgIcon.Warning: glyph = "!"; color = Color.FromRgb(0xD9, 0x8E, 0x00); break;
                case MsgIcon.Error: glyph = "×"; color = Color.FromRgb(0xC4, 0x30, 0x30); break;
                default: glyph = "i"; color = Color.FromRgb(0, 102, 204); break;
            }
            return new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock { Text = glyph, Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
        }
    }

    // Shows a window as a modal dialog and returns the result its code gave with Finish (the default
    // value when it was closed otherwise). ShowDialog returns when the window is closed, with or
    // without an owner (the start of the app, before a main window exists).
    internal static class DialogHost
    {
        static readonly Dictionary<Window, object> Results = new Dictionary<Window, object>();

        // Set by the Windows tests (tests/Windows): answers a dialog instead of showing it (null: as
        // closed without an answer), so that no test waits for a click.
        internal static Func<Window, object> Answer;

        internal static void Finish(Window dialog, object result)
        {
            Results[dialog] = result;
            dialog.Close();
        }

        internal static T ShowModal<T>(Window dialog)
        {
            if (Answer != null)
            {
                object answer = Answer(dialog);
                return answer == null ? default(T) : (T)answer;
            }
            dialog.ShowDialog();
            object value;
            if (Results.TryGetValue(dialog, out value)) { Results.Remove(dialog); return (T)value; }
            return default(T);
        }
    }
}
