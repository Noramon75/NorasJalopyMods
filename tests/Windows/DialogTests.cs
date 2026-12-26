using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using NorasJalopyMods.App;
using static NorasJalopyMods.Windows.Tests.UiTree;

namespace NorasJalopyMods.Windows.Tests
{
    // The dialogs inside a window (DialogLayer, Dialog) and the layout of their texts (DialogText).
    public sealed class DialogTests
    {
        readonly WpfThread wpf;

        public DialogTests(WpfThread wpf) { this.wpf = wpf; }

        // A column and a page beside it, like the main window; dialogs belong over the page.
        sealed class TestWindow : DialogWindow
        {
            internal readonly Button Below = new Button { Content = "Apply", IsDefault = true };
            internal readonly Border Page = new Border();
            internal readonly Grid Body = new Grid();

            internal TestWindow()
            {
                Visuals.Columns(Body, "180,*");
                Body.Children.Add(Below);
                Page.SetValue(Grid.ColumnProperty, 1);
                Body.Children.Add(Page);
                SetContent(Body, Page);
            }
        }

        void WithWindow(Action<TestWindow> test)
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "needs Windows");
            wpf.Run(() =>
            {
                var window = new TestWindow();
                try { ShowOffScreen(window); test(window); }
                finally { window.Close(); }
            });
        }

        static void Press(TestWindow window, Key key)
        {
            window.Dialogs.CurrentBox.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window), 0, key) { RoutedEvent = Keyboard.KeyDownEvent });
        }

        static void AssertPlaced(TestWindow window)
        {
            var box = window.Dialogs.CurrentBox;
            Rect page = window.Page.TransformToVisual(window.Body).TransformBounds(new Rect(window.Page.RenderSize));
            Rect at = box.TransformToVisual(window.Body).TransformBounds(new Rect(box.RenderSize));
            Assert.Equal(page.Width * 0.75, at.Width, 1.5);
            Assert.Equal(page.Height * 0.75, at.Height, 1.5);
            Assert.Equal(page.X + page.Width / 2, at.X + at.Width / 2, 1.5);
            Assert.Equal(page.Y + page.Height / 2, at.Y + at.Height / 2, 1.5);
        }

        [Fact]
        public void A_dialog_covers_three_quarters_of_the_page_and_blocks_the_window()
        {
            WithWindow(window =>
            {
                Assert.False(window.Dialogs.IsVisible);
                var answer = window.Dialogs.Show(App.MessageBox.Create("Title", "Text"));
                WpfThread.Pump();
                Assert.True(window.Dialogs.IsVisible);
                Assert.False(window.Below.IsEnabled);
                Assert.Equal(window.Body.ActualWidth, window.Dialogs.ActualWidth);
                AssertPlaced(window);
                window.Width = 1400;
                window.Height = 1000;
                WpfThread.Pump();
                AssertPlaced(window);
                // A message has the X and no other button.
                var close = All(window.Dialogs.CurrentBox).OfType<Button>().Single();
                Assert.Equal("Close", AutomationProperties.GetName(close));
                close.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Assert.True(answer.IsCompleted);
                Assert.False(window.Dialogs.IsVisible);
                Assert.True(window.Below.IsEnabled);
            });
        }

        [Fact]
        public void Escape_cancels_and_enter_gives_the_default_answer()
        {
            WithWindow(window =>
            {
                MsgResult Answer(MsgButtons buttons, int defaultButton, Key key)
                {
                    var answer = window.Dialogs.Show(App.MessageBox.Create("Title", "Text", buttons, MsgIcon.Question, defaultButton));
                    WpfThread.Pump();
                    Press(window, key);
                    return (MsgResult)answer.Result;
                }
                Assert.Equal(MsgResult.Cancel, Answer(MsgButtons.OkCancel, 0, Key.Escape));
                Assert.Equal(MsgResult.No, Answer(MsgButtons.YesNo, 0, Key.Escape));
                Assert.Equal(MsgResult.Cancel, Answer(MsgButtons.YesNoCancel, 0, Key.Escape));
                Assert.Equal(MsgResult.Yes, Answer(MsgButtons.YesNo, 0, Key.Enter));
                Assert.Equal(MsgResult.No, Answer(MsgButtons.YesNo, 1, Key.Enter));
                Assert.Equal(MsgResult.None, Answer(MsgButtons.None, 0, Key.Enter));
            });
        }

        [Fact]
        public void A_long_text_scrolls_with_the_mouse_wheel_over_it()
        {
            WithWindow(window =>
            {
                _ = window.Dialogs.Show(App.MessageBox.Create("Title", string.Join("\n\n", Enumerable.Repeat("A paragraph of the text.", 80))));
                WpfThread.Pump();
                var scroll = All(window.Dialogs.CurrentBox).OfType<ScrollViewer>().Single();
                var text = All(scroll).OfType<TextBox>().First();
                text.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -120) { RoutedEvent = UIElement.MouseWheelEvent });
                WpfThread.Pump();
                Assert.True(scroll.VerticalOffset > 0);
            });
        }

        [Fact]
        public void A_text_becomes_paragraphs_lists_and_columns()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "needs Windows");
            wpf.Run(() =>
            {
                var parts = DialogText.Build("First: a sentence.\nIts second line.\n\n- one\n- two\n\noff: as in the game.\nin the car: shown.\n\nThe end.\n<\tgood\tyes").Children;
                Assert.Equal("First: a sentence.\nIts second line.", ((TextBox)parts[0]).Text);
                string[] Cells(int part) => ((Grid)parts[part]).Children.OfType<TextBox>().Select(t => t.Text).ToArray();
                Assert.Equal(new[] { "\u2022", "one", "\u2022", "two" }, Cells(1));
                Assert.Equal(new[] { "off", "as in the game.", "in the car", "shown." }, Cells(2));
                Assert.Equal("The end.", ((TextBox)parts[3]).Text);
                Assert.Equal(new[] { "<", "good", "yes" }, Cells(4));
                Assert.Equal(5, parts.Count);
            });
        }
    }
}
