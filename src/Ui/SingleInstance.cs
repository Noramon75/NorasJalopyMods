using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace NorasJalopyMods.App
{
    // Only one instance of the app runs per Windows session: two would overwrite each other's settings
    // and patch the same game folder. The mark is a named event, which Windows removes with the process,
    // also after a crash. A second start sets the event, on which the running app comes to the front,
    // and ends. The debug console build has a name of its own, like its settings folder.
    internal sealed class SingleInstance : IDisposable
    {
        internal enum Start { First, Shown, NotReachable }

        // Any process may come to the front next (ASFW_ANY): the second start has that right from the
        // user's click and passes it on.
        const int AnyProcess = -1;
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);

        readonly string name;
        EventWaitHandle mark;
        RegisteredWaitHandle listener;

        internal SingleInstance(string name) { this.name = @"Local\" + name; }

        // First: this is the running instance, and show is called (on a pool thread) at every further
        // start. Shown: another one runs and was told to come to the front. NotReachable: another one
        // runs with administrator rights, which this one cannot signal.
        internal Start Enter(Action show)
        {
            try { mark = new EventWaitHandle(false, EventResetMode.AutoReset, name, out bool created); if (created) { return Listen(show); } }
            catch (UnauthorizedAccessException) { return Start.NotReachable; }
            AllowSetForegroundWindow(AnyProcess);
            mark.Set();
            return Start.Shown;
        }

        Start Listen(Action show)
        {
            listener = ThreadPool.RegisterWaitForSingleObject(mark, (state, timedOut) => show(), null, Timeout.Infinite, executeOnlyOnce: false);
            return Start.First;
        }

        public void Dispose()
        {
            listener?.Unregister(null);
            mark?.Dispose();
        }

        // Brings the app to the front, back from the taskbar.
        internal static void ShowApp(Application app)
        {
            if (app.MainWindow == null) { return; }
            if (app.MainWindow.WindowState == WindowState.Minimized) { SystemCommands.RestoreWindow(app.MainWindow); }
            app.MainWindow.Activate();
        }
    }
}
