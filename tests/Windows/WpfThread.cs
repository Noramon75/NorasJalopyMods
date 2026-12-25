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
                    Dialog.Answer = answer = dialog =>
                    {
                        Dialogs.Add(dialog.Title + ": " + string.Join(" ", UiTree.All(dialog.Content).OfType<System.Windows.Controls.TextBox>().Select(t => t.Text)));
                        return null;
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

        // Runs the action on the WPF thread; its exceptions reach the caller.
        public void Run(Action action)
        {
            dispatcher.Invoke(() => { Dialogs.Clear(); action(); });
        }

        public void Dispose()
        {
            if (dispatcher == null) { return; }
            dispatcher.InvokeShutdown();
            thread.Join(TimeSpan.FromSeconds(10));
        }
    }
}
