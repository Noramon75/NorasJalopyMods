using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace NorasJalopyMods.App
{
    // The dialogs of a window, on top of its content: while one is open the whole content is shaded
    // and disabled, and the dialog's box takes three quarters of the width and height of the page
    // area, in its middle. A dialog opened from another one covers it; closing it shows the first
    // one again as it was. The size follows the window.
    internal sealed class DialogLayer : Grid
    {
        internal const double Share = 0.75;

        sealed class Entry
        {
            public Dialog Dialog;
            public Border Box;
            public IInputElement FocusBefore;
            public TaskCompletionSource<object> Result;
        }

        readonly FrameworkElement covered;
        readonly FrameworkElement area;
        readonly List<Entry> open = new List<Entry>();
        bool enabledBefore;
        bool closed;

        // covered: what the layer lies on and disables; area: the part of it the boxes are placed in.
        internal DialogLayer(FrameworkElement covered, FrameworkElement area)
        {
            this.covered = covered;
            this.area = area;
            Background = new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0));
            Visibility = Visibility.Collapsed;
            KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetControlTabNavigation(this, KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetDirectionalNavigation(this, KeyboardNavigationMode.Contained);
            SizeChanged += (s, e) => Place();
            area.SizeChanged += (s, e) => Place();
        }

        // The dialog on top, or null.
        internal Dialog Current => open.LastOrDefault()?.Dialog;
        internal Border CurrentBox => open.LastOrDefault()?.Box;

        internal Task<object> Show(Dialog dialog)
        {
            if (closed) { return Task.FromResult(dialog.Dismissed); }
            // The code after the await runs on its own turn, not inside the click or key that answered.
            var entry = new Entry { Dialog = dialog, FocusBefore = Keyboard.FocusedElement, Result = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously) };
            dialog.Finished = result => Finish(entry, result);
            entry.Box = dialog.Build();
            entry.Box.HorizontalAlignment = HorizontalAlignment.Left;
            entry.Box.VerticalAlignment = VerticalAlignment.Top;
            if (open.Count == 0)
            {
                enabledBefore = covered.IsEnabled;
                covered.IsEnabled = false;
                Visibility = Visibility.Visible;
            }
            else { open.Last().Box.Visibility = Visibility.Hidden; }
            open.Add(entry);
            Children.Add(entry.Box);
            Place();
            // After the layout: an element that was never arranged takes no focus.
            Dispatcher.BeginInvoke(new Action(() => { if (open.LastOrDefault() == entry) { dialog.FirstFocus.Focus(); } }), DispatcherPriority.Input);
            return entry.Result.Task;
        }

        void Finish(Entry entry, object result)
        {
            if (!open.Remove(entry)) { return; }
            Children.Remove(entry.Box);
            if (open.Count > 0) { open.Last().Box.Visibility = Visibility.Visible; }
            else
            {
                Visibility = Visibility.Collapsed;
                covered.IsEnabled = enabledBefore;
            }
            entry.FocusBefore?.Focus();
            entry.Result.SetResult(result);
        }

        // The window is gone: every open dialog, and any later one, counts as closed without an answer.
        internal void Close()
        {
            closed = true;
            foreach (var entry in open.AsEnumerable().Reverse().ToList()) { Finish(entry, entry.Dialog.Dismissed); }
        }

        void Place()
        {
            if (open.Count == 0 || !area.IsDescendantOf((Visual)Parent)) { return; }
            Rect at = area.TransformToVisual((Visual)Parent).TransformBounds(new Rect(area.RenderSize));
            foreach (var entry in open)
            {
                entry.Box.Width = at.Width * Share;
                entry.Box.Height = at.Height * Share;
                entry.Box.Margin = new Thickness(at.X + at.Width * (1 - Share) / 2, at.Y + at.Height * (1 - Share) / 2, 0, 0);
            }
        }
    }
}
