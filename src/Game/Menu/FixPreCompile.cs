using System;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Pre-compile game code (opt-in, docs/game/menu.md). The 64-bit Mono runtime of Unity 4.5
    // compiles a method when it first runs and calls other methods with a 32-bit displacement.
    // Late in a session, new code can be placed more than 2 GiB away from code compiled early;
    // the call then lands exactly 4 GiB off and the game crashes (crash dumps).
    // Compiling the game's and the mods' code once while the game scene loads keeps all of it
    // close together, so first actions later (getting into the car, lights) compile nothing new.
    // It runs at the title screen: compiled while the game scene loads, the code landed near the
    // 2 GiB limit already and the game crashed; at the title screen the memory is
    // still nearly empty.
    public static class FixPreCompile
    {
        static bool done;

        // The game's code, the engine and script runtimes it calls, and the game's plugins: the
        // pathfinding libraries (AstarPath.Awake reads its graphs through them, JSON in a zip, every
        // time the game scene starts; left out, a load after a long stay on the title screen could
        // crash there), Easy Save (ES2, with MoodkieSecurity; compiled at the first save otherwise),
        // and the camera effects (AmplifyColor, ProCore, SixBySeven).
        static readonly string[] Assemblies =
        {
            "Assembly-UnityScript", "Assembly-UnityScript-firstpass", "Assembly-CSharp", "Assembly-CSharp-firstpass", "NorasJalopyMods.Game",
            "UnityEngine", "Boo.Lang", "UnityScript.Lang", "Pathfinding.JsonFx", "Pathfinding.Ionic.Zip.Reduced",
            "ES2", "MoodkieSecurity", "AmplifyColor", "ProCore", "SixBySeven",
        };

        // The .NET base libraries the game calls (collections, parsing, text, delegates, files):
        // without them most of what still compiled late came from here. They come last and get at
        // most LibraryBudget seconds, so the title screen never waits much longer. Not every
        // loaded assembly: compiling System.Drawing runs class constructors that load native
        // libraries, and the game crashed.
        static readonly string[] Libraries = { "mscorlib", "System", "System.Core" };
        const double LibraryBudget = 3.0;

        // From MenuStart.Attach (start of MainMenuBook.Start, the title screen), once per game session.
        internal static void Menu(MainMenuBook menu)
        {
            if (done || !Settings.On(ModKeys.PreCompile)) { return; }
            done = true;
            try { CompileAll(); }
            catch (Exception e) { Log(Level.Error, "pre-compile failed: " + e.Message); }
        }

        static int compiled, skipped;

        static void CompileAll()
        {
            var watch = Stopwatch.StartNew();
            compiled = skipped = 0;
            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            foreach (string name in Assemblies) { CompileAssembly(loaded, name, null); }
            double game = watch.Elapsed.TotalSeconds;
            int gameMethods = compiled;
            var libraries = Stopwatch.StartNew();
            bool complete = true;
            foreach (string name in Libraries)
            {
                if (!CompileAssembly(loaded, name, () => libraries.Elapsed.TotalSeconds > LibraryBudget)) { complete = false; break; }
            }
            Log(Level.Info, "Pre-compile game code: " + compiled + " methods in " + watch.Elapsed.TotalSeconds.ToString("0.0") + " s (game and engine "
                + gameMethods + " in " + game.ToString("0.0") + " s, .NET libraries " + (compiled - gameMethods) + " in "
                + libraries.Elapsed.TotalSeconds.ToString("0.0") + " s" + (complete ? "" : ", stopped at the time limit") + "; " + skipped + " skipped)");
        }

        // Compiles every method and constructor of the loaded assembly of that name; false when
        // overTime said to stop.
        static bool CompileAssembly(Assembly[] loaded, string name, Func<bool> overTime)
        {
            Assembly assembly = Array.Find(loaded, a => a.GetName().Name == name);
            if (assembly == null) { return true; }
            Type[] types;
            try { types = assembly.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types; }
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (Type type in types)
            {
                if (overTime != null && overTime()) { return false; }
                if (type == null || type.IsGenericTypeDefinition || type.IsInterface) { skipped++; continue; }
                foreach (MethodBase method in type.GetMethods(all)) { if (Compile(method)) { compiled++; } else { skipped++; } }
                foreach (MethodBase method in type.GetConstructors(all)) { if (Compile(method)) { compiled++; } else { skipped++; } }
            }
            return true;
        }

        // Mono compiles a method when its function pointer is requested; for an engine call
        // (InternalCall) that is its managed-to-native wrapper, which was compiled late otherwise.
        static bool Compile(MethodBase method)
        {
            if (method.IsAbstract || method.ContainsGenericParameters) { return false; }
            if ((method.GetMethodImplementationFlags() & MethodImplAttributes.Runtime) != 0) { return false; }
            try
            {
                method.MethodHandle.GetFunctionPointer();
                return true;
            }
            catch (Exception) { return false; }
        }
    }
}
