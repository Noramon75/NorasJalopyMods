using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;

namespace NorasJalopyMods
{
    // jit on / jit: which methods the runtime still compiles after Pre-compile game code, where their
    // code lies, and how far from the code compiled when the game started (docs/mono-runtime.md: with
    // Jalopy's original runtime a trampoline more than 2048 MiB above the startup code crashes). Uses the legacy profiler API that
    // the game's mono.dll exports: a JIT-end callback records the MonoMethod pointers in a fixed
    // ring; the console's update resolves names and addresses on the main thread (outside the JIT)
    // and logs one line per method. The callback cannot be removed again; "jit off" only stops
    // the logging. Debug console only.
    internal static class DevJit
    {
        const string Mono = "mono";
        const int JitCompilation = 1 << 4;   // MONO_PROFILE_JIT_COMPILATION
        const int RingSize = 4096;
        const double MiB = 1024.0 * 1024.0;
        const double Limit = 2048.0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate void JitResult(IntPtr profiler, IntPtr method, IntPtr jitInfo, int result);

        [DllImport(Mono)] static extern void mono_profiler_install(IntPtr profiler, IntPtr shutdown);
        [DllImport(Mono)] static extern void mono_profiler_install_jit_end(JitResult callback);
        [DllImport(Mono)] static extern void mono_profiler_set_events(int events);
        [DllImport(Mono)] static extern IntPtr mono_compile_method(IntPtr method);
        [DllImport(Mono)] static extern IntPtr mono_method_full_name(IntPtr method, bool signature);
        [DllImport(Mono)] static extern void g_free(IntPtr p);

        static JitResult callback;   // kept alive: the runtime holds its function pointer
        static bool installed, logging;
        static readonly long[] ring = new long[RingSize];
        static int written, read, dropped;
        // reference: code Pre-compile compiled at the title screen; startup: mscorlib code the
        // runtime compiled when the game started, the lowest code there is (the crash dumps showed
        // late callers about 2 GiB above code at about 100 MiB).
        static long reference, startup;
        static int count, over1900;
        static double farthest;
        static long lowest = long.MaxValue, highest;
        static string farthestName = "";
        static readonly List<string> recent = new List<string>();

        internal static string Run(string[] a)
        {
            string sub = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            if (sub == "on") { return On(); }
            if (sub == "off") { logging = false; return "jit: logging off (the callback stays installed)"; }
            return Summary();
        }

        static string On()
        {
            if (installed) { logging = true; return "jit: logging on"; }
            try
            {
                // The reference: a game method that Pre-compile compiles at the title screen.
                reference = typeof(RouteGenerator).GetMethod("Start").MethodHandle.GetFunctionPointer().ToInt64();
                startup = typeof(string).GetMethod("Concat", new[] { typeof(string), typeof(string) }).MethodHandle.GetFunctionPointer().ToInt64();
                callback = OnJitEnd;
                // Compile the callback and the code the drain uses before the callback can run.
                typeof(DevJit).GetMethod("OnJitEnd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).MethodHandle.GetFunctionPointer();
                Drain();
                mono_profiler_install(Marshal.AllocHGlobal(16), IntPtr.Zero);
                mono_profiler_install_jit_end(callback);
                mono_profiler_set_events(JitCompilation);
                installed = logging = true;
                return "jit: logging on; title-screen code at " + Mb(reference) + " MiB, startup code at " + Mb(startup) + " MiB";
            }
            catch (Exception e) { return "jit: not available: " + e.Message; }
        }

        // Called by the runtime inside the JIT, on any thread: only records the method.
        static void OnJitEnd(IntPtr profiler, IntPtr method, IntPtr jitInfo, int result)
        {
            int slot = Interlocked.Increment(ref written) - 1;
            if (slot - read >= RingSize) { Interlocked.Increment(ref dropped); return; }
            ring[slot % RingSize] = method.ToInt64();
        }

        // From DevConsole.Update: names and addresses of the methods compiled since the last call.
        internal static void Drain()
        {
            if (!installed) { return; }
            int end = written;
            while (read < end)
            {
                long m = ring[read % RingSize];
                read++;
                if (!logging || m == 0) { continue; }
                IntPtr method = new IntPtr(m);
                long code = mono_compile_method(method).ToInt64();
                IntPtr namePtr = mono_method_full_name(method, true);
                string name = Marshal.PtrToStringAnsi(namePtr);
                g_free(namePtr);
                // The distance that matters: from the startup code, the lowest, to the new code.
                double distance = Math.Abs(code - startup) / MiB;
                count++;
                if (code < lowest) { lowest = code; }
                if (code > highest) { highest = code; }
                if (distance > 1900.0) { over1900++; }
                if (distance > farthest) { farthest = distance; farthestName = name; }
                string line = "jit: at " + Mb(code) + " MiB, " + distance.ToString("0", CultureInfo.InvariantCulture) + " MiB from startup code: " + name;
                recent.Add(line);
                if (recent.Count > 20) { recent.RemoveAt(0); }
                ModLog.Log(Level.Info, line);
            }
        }

        static string Summary()
        {
            if (!installed) { return "jit: off (jit on starts it)"; }
            Drain();
            var sb = new StringBuilder();
            sb.Append("jit: ").Append(count).Append(" methods compiled since jit on, at ").Append(count == 0 ? "-" : Mb(lowest) + ".." + Mb(highest)).Append(" MiB (startup code ").Append(Mb(startup)).Append(", title-screen code ").Append(Mb(reference)).Append("), ")
              .Append(over1900).Append(" over 1900 MiB from startup code, farthest ")
              .Append(farthest.ToString("0", CultureInfo.InvariantCulture)).Append(" of ").Append(Limit.ToString("0", CultureInfo.InvariantCulture)).Append(" MiB (").Append(farthestName).Append(")");
            if (dropped > 0) { sb.Append(", ").Append(dropped).Append(" not recorded (ring full)"); }
            foreach (string line in recent) { sb.Append("\n  ").Append(line); }
            return sb.ToString();
        }

        static string Mb(long address) => (address / MiB).ToString("0", CultureInfo.InvariantCulture);
    }
}
