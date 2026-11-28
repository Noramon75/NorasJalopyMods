using System;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;

namespace NorasJalopyMods
{
    // Pre-compile game code (opt-in, docs/stability.md). The 64-bit Mono runtime of Unity 4.5
    // compiles a method when it first runs and calls other methods with a 32-bit displacement.
    // Late in a session, new code can be placed more than 2 GiB away from code compiled early;
    // the call then lands exactly 4 GiB off and the game crashes (crash dumps of 2026-11-28).
    // Compiling the game's and the mods' code once while the game scene loads keeps all of it
    // close together, so first actions later (getting into the car, lights) compile nothing new.
    // It runs at the title screen: compiled while the game scene loads, the code landed near the
    // 2 GiB limit already and the game crashed (2026-11-28); at the title screen the memory is
    // still nearly empty.
    public static class Stability
    {
        static bool done;

        // The game's code and the engine and script runtimes it calls. All loaded assemblies were
        // tried and crashed: compiling System.Drawing runs class constructors that load native
        // libraries (2026-11-28). The .NET base libraries are left out for the same reason.
        static readonly string[] Assemblies =
        {
            "Assembly-UnityScript", "Assembly-UnityScript-firstpass", "Assembly-CSharp", "Assembly-CSharp-firstpass", "NorasJalopyMods.Game",
            "UnityEngine", "Boo.Lang", "UnityScript.Lang",
        };

        // Start of RouteGenerator.Start (the game scene): only the diagnostics probe.
        public static void Attach(RouteGenerator rg)
        {
            JitProbe.Start(rg);
        }

        // Start of MainMenuBook.Start (the title screen), once per game session.
        public static void Menu(MainMenuBook menu)
        {
            if (done || !Settings.On(ModKeys.PreCompile)) { return; }
            done = true;
            try { CompileAll(); }
            catch (Exception e) { Settings.Log("pre-compile failed: " + e.Message); }
        }

        static void CompileAll()
        {
            var watch = Stopwatch.StartNew();
            int compiled = 0, skipped = 0;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (Array.IndexOf(Assemblies, assembly.GetName().Name) < 0) { continue; }
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                foreach (Type type in types)
                {
                    if (type == null || type.IsGenericTypeDefinition || type.IsInterface || type == typeof(JitProbeTargets)) { skipped++; continue; }
                    const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                    foreach (MethodBase method in type.GetMethods(all)) { if (Compile(method)) { compiled++; } else { skipped++; } }
                    foreach (MethodBase method in type.GetConstructors(all)) { if (Compile(method)) { compiled++; } else { skipped++; } }
                }
            }
            string text = "Pre-compile game code: " + compiled + " methods in " + watch.Elapsed.TotalSeconds.ToString("0.0") + " s (" + skipped + " skipped)";
            Settings.Log(text);
            Messages.Show(ModKeys.PreCompile, text);
        }

        // Mono compiles a method when its function pointer is requested.
        static bool Compile(MethodBase method)
        {
            if (method.IsAbstract || method.ContainsGenericParameters) { return false; }
            if ((method.GetMethodImplementationFlags() & (MethodImplAttributes.InternalCall | MethodImplAttributes.Runtime)) != 0) { return false; }
            try
            {
                method.MethodHandle.GetFunctionPointer();
                return true;
            }
            catch (Exception) { return false; }
        }
    }

    // Diagnostics (hidden setting JitProbe in mods.ini, 2026-11-28): every 15 s one method that has
    // not run yet is compiled and its code address logged with the memory use, to see where new
    // code lands as the session goes on (above about 2 GiB from early code, calls crash).
    public class JitProbe : MonoBehaviour
    {
        static bool started;
        float due;

        public static void Start(RouteGenerator rg)
        {
            if (started || !Settings.On("JitProbe")) { return; }
            started = true;
            GameObject go = new GameObject("NorasJalopyMods.JitProbe");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent(typeof(JitProbe));
            Sample("start");
        }

        void Update()
        {
            if (Time.realtimeSinceStartup < due) { return; }
            due = Time.realtimeSinceStartup + 15f;
            Sample("t=" + Time.realtimeSinceStartup.ToString("0"));
        }

        static int index;

        static void Sample(string when)
        {
            try
            {
                MethodInfo m = typeof(JitProbeTargets).GetMethod("P" + (index++ % 40).ToString("00"));
                long code = m.MethodHandle.GetFunctionPointer().ToInt64();
                long early = typeof(Settings).GetMethod("Log").MethodHandle.GetFunctionPointer().ToInt64();
                long mem = GC.GetTotalMemory(false);
                string proc = "";
                try { var p = Process.GetCurrentProcess(); proc = ", private " + (p.PrivateMemorySize64 >> 20) + " MiB, virtual " + (p.VirtualMemorySize64 >> 20) + " MiB"; } catch (Exception) { }
                Settings.Log("jit probe " + when + ": new code at 0x" + code.ToString("X") + ", early code at 0x" + early.ToString("X")
                    + ", distance " + ((code - early) / (1 << 20)) + " MiB, managed heap " + (mem >> 20) + " MiB" + proc);
            }
            catch (Exception e) { Settings.Log("jit probe failed: " + e.Message); }
        }
    }

    public static class JitProbeTargets
    {
        public static int P00(int x) { return x * 3 + 0; }
        public static int P01(int x) { return x * 4 + 1; }
        public static int P02(int x) { return x * 5 + 2; }
        public static int P03(int x) { return x * 6 + 3; }
        public static int P04(int x) { return x * 7 + 4; }
        public static int P05(int x) { return x * 8 + 5; }
        public static int P06(int x) { return x * 9 + 6; }
        public static int P07(int x) { return x * 10 + 7; }
        public static int P08(int x) { return x * 11 + 8; }
        public static int P09(int x) { return x * 12 + 9; }
        public static int P10(int x) { return x * 13 + 10; }
        public static int P11(int x) { return x * 14 + 11; }
        public static int P12(int x) { return x * 15 + 12; }
        public static int P13(int x) { return x * 16 + 13; }
        public static int P14(int x) { return x * 17 + 14; }
        public static int P15(int x) { return x * 18 + 15; }
        public static int P16(int x) { return x * 19 + 16; }
        public static int P17(int x) { return x * 20 + 17; }
        public static int P18(int x) { return x * 21 + 18; }
        public static int P19(int x) { return x * 22 + 19; }
        public static int P20(int x) { return x * 23 + 20; }
        public static int P21(int x) { return x * 24 + 21; }
        public static int P22(int x) { return x * 25 + 22; }
        public static int P23(int x) { return x * 26 + 23; }
        public static int P24(int x) { return x * 27 + 24; }
        public static int P25(int x) { return x * 28 + 25; }
        public static int P26(int x) { return x * 29 + 26; }
        public static int P27(int x) { return x * 30 + 27; }
        public static int P28(int x) { return x * 31 + 28; }
        public static int P29(int x) { return x * 32 + 29; }
        public static int P30(int x) { return x * 33 + 30; }
        public static int P31(int x) { return x * 34 + 31; }
        public static int P32(int x) { return x * 35 + 32; }
        public static int P33(int x) { return x * 36 + 33; }
        public static int P34(int x) { return x * 37 + 34; }
        public static int P35(int x) { return x * 38 + 35; }
        public static int P36(int x) { return x * 39 + 36; }
        public static int P37(int x) { return x * 40 + 37; }
        public static int P38(int x) { return x * 41 + 38; }
        public static int P39(int x) { return x * 42 + 39; }
    }
}
