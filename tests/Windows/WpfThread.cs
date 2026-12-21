using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using NorasJalopyMods.App;

[assembly: AssemblyFixture(typeof(NorasJalopyMods.Windows.Tests.WpfThread))]

namespace NorasJalopyMods.Windows.Tests
{
    // One STA thread with a running dispatcher and the app's Application object (its styles), for all
    // window tests: WPF allows one Application per process. Dialogs are answered without being shown
    // (Dialog.Answer): closed without an answer and recorded in Dialogs.
    public sealed class WpfThread : IDisposable
    {
        readonly Thread thread;
        Dispatcher dispatcher;

        public WpfThread()
        {
            if (!OperatingSystem.IsWindows()) { return; }
            Exception error = null;
            using var ready = new ManualResetEventSlim();
            thread = new Thread(() =>
            {
                try
                {
                    dispatcher = Dispatcher.CurrentDispatcher;
                    var app = new App.App { StylesOnly = true, ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    app.InitializeComponent();
                    // An exception of an async handler would end the process and leave the test
                    // host open; it is kept and thrown by Run, so the test fails and the host exits.
                    app.DispatcherUnhandledException += (s, e) => { lock (Unhandled) { Unhandled.Add(e.Exception); } e.Handled = true; };
                    Dialog.Answer = answer = dialog =>
                    {
                        Dialogs.Add(dialog.Title + ": " + string.Join(" ", UiTree.All(dialog.Content).OfType<System.Windows.Controls.TextBox>().Select(t => t.Text)));
                        return AnswerWith == null ? null : AnswerWith(dialog.Title);
                    };
                }
                catch (Exception e) { error = e; }
                ready.Set();
                Dispatcher.Run();
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            ready.Wait();
            if (error != null) { throw new InvalidOperationException("WPF thread failed to start", error); }
        }

        // What a dialog is answered with (by its title); null answers none.
        public Func<string, object> AnswerWith;

        // The dialogs asked for since the last Run (title and text).
        public readonly List<string> Dialogs = new List<string>();

        Func<Dialog, object> answer;

        // Runs the action with dialogs that really open in their window instead of being answered.
        public void WithRealDialogs(Action action)
        {
            Dialog.Answer = null;
            try { action(); } finally { Dialog.Answer = answer; }
        }

        // Lets the WPF thread do its waiting work: layout, focus, and code after an await.
        public static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        readonly List<Exception> Unhandled = new List<Exception>();

        // Runs the action on the WPF thread; its exceptions, and those of async handlers it
        // started, reach the caller.
        public void Run(Action action)
        {
            lock (Unhandled) { Unhandled.Clear(); }
            dispatcher.Invoke(() => { Dialogs.Clear(); action(); });
            dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            lock (Unhandled) { if (Unhandled.Count > 0) { throw new AggregateException("unhandled exception on the WPF thread", Unhandled.ToArray()); } }
        }

        public void Dispose()
        {
            if (dispatcher == null) { return; }
            dispatcher.InvokeShutdown();
            thread.Join(TimeSpan.FromSeconds(10));
        }
    }
}
