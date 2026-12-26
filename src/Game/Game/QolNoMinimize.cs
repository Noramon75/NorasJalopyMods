using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Full screen does not minimise (QoL > Game, key NoMinimize), docs/game/game.md. The game's full
    // screen is a window over the monitor, and the engine's window procedure minimises it on every
    // loss of activation; no setting controls that. Windows asks a computer-based training hook
    // (WH_CBT) of the window's thread before it carries that out, and the mod's hook refuses. The
    // window, its size, and the chosen resolution stay the engine's. An object that outlives the
    // scenes sets the hook while the mod is on and removes it when it is off or the game ends.
    public static class QolNoMinimize
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.NoMinimize);
        static GameObject keeper;

        internal static bool On { get { return on.On; } }

        // From LanguagePage and MenuStart, as QolRunInBackground.
        internal static void Attach()
        {
            if (keeper != null) { return; }
            keeper = new GameObject("NJM_NoMinimize");
            UnityEngine.Object.DontDestroyOnLoad(keeper);
            keeper.AddComponent(typeof(NoMinimizeKeeper));
        }
    }

    public class NoMinimizeKeeper : MonoBehaviour
    {
        delegate IntPtr HookProcedure(int code, IntPtr first, IntPtr second);

        [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")] static extern IntPtr SetWindowsHookEx(int kind, HookProcedure procedure, IntPtr module, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr first, IntPtr second);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr window, StringBuilder name, int size);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        const int TrainingHook = 5;
        const int ExtendedStyle = -20, Topmost = 0x8;
        const uint NoSize = 0x1, NoMove = 0x2, NoActivate = 0x10;
        static readonly IntPtr NotTopmost = new IntPtr(-2);

        // Windows holds only the native side: the delegate must not be collected while the hook is set.
        static HookProcedure procedure;
        static IntPtr hook;
        static bool asked;
        bool failed;

        void Update()
        {
            if (QolNoMinimize.On) { Set(); } else { Remove(); }
        }

        void OnDestroy() { Remove(); }

        void OnApplicationQuit()
        {
            enabled = false;
            Remove();
        }

        // Scripts run on the thread of the engine's window, so its own ID is the window's.
        void Set()
        {
            if (hook != IntPtr.Zero || failed) { return; }
            procedure = Asked;
            asked = false;
            hook = SetWindowsHookEx(TrainingHook, procedure, IntPtr.Zero, GetCurrentThreadId());
            failed = hook == IntPtr.Zero;
            if (failed) { Log(Level.Warn, "Full screen: Windows refused the hook; it minimises as without the mod"); }
            else { Log(Level.Info, "Full screen: does not minimise"); }
        }

        static void Remove()
        {
            if (hook == IntPtr.Zero) { return; }
            UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
            Log(Level.Info, "Full screen: minimises as the engine does");
        }

        // Called by Windows before a window of the thread is moved, activated, minimised, and so on.
        // Anything but 0 refuses. No exception may leave it: the caller is native code.
        static IntPtr Asked(int code, IntPtr first, IntPtr second)
        {
            try
            {
                if (QolNoMinimizeRules.Refuses(code, first.ToInt64(), second.ToInt64(), ref asked))
                {
                    LetOthersInFront(first);
                    Log(Level.Debug, "Full screen: stays while another window is in front");
                    return new IntPtr(1);
                }
            }
            catch (Exception e) { Log(Level.Error, "Full screen: " + e.Message); }
            return CallNextHookEx(hook, code, first, second);
        }

        // The engine's full screen window lies above all others. Left like that it would cover the
        // window the player changed to on the same monitor, so it goes behind that one. The desktop is
        // the lowest window: the game stays above it.
        static void LetOthersInFront(IntPtr window)
        {
            SetWindowPos(window, NotTopmost, 0, 0, 0, 0, NoSize | NoMove | NoActivate);
            IntPtr front = GetForegroundWindow();
            if (front == IntPtr.Zero || front == window || (GetWindowLong(front, ExtendedStyle) & Topmost) != 0) { return; }
            var name = new StringBuilder(64);
            GetClassNameW(front, name, name.Capacity);
            if (QolNoMinimizeRules.IsDesktop(name.ToString())) { return; }
            SetWindowPos(window, front, 0, 0, 0, 0, NoSize | NoMove | NoActivate);
        }
    }
}
