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

        // The game's code, the engine and script runtimes it calls, and the pathfinding plugin's
        // libraries: AstarPath.Awake reads its graphs through them (JSON in a zip) every time the game
        // scene starts, so left out they were compiled at that moment, far from the rest, and a load
        // after a long stay on the title screen could crash there. All loaded assemblies were tried
        // and crashed: compiling System.Drawing runs class constructors that load native libraries.
        // The .NET base libraries are left out for the same reason.
        static readonly string[] Assemblies =
        {
            "Assembly-UnityScript", "Assembly-UnityScript-firstpass", "Assembly-CSharp", "Assembly-CSharp-firstpass", "NorasJalopyMods.Game",
            "UnityEngine", "Boo.Lang", "UnityScript.Lang", "Pathfinding.JsonFx", "Pathfinding.Ionic.Zip.Reduced",
        };

        // From MenuStart.Attach (start of MainMenuBook.Start, the title screen), once per game session.
        internal static void Menu(MainMenuBook menu)
        {
            if (done || !Settings.On(ModKeys.PreCompile)) { return; }
            done = true;
            try { CompileAll(); }
            catch (Exception e) { Log(Level.Error, "pre-compile failed: " + e.Message); }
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
                    if (type == null || type.IsGenericTypeDefinition || type.IsInterface) { skipped++; continue; }
                    const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                    foreach (MethodBase method in type.GetMethods(all)) { if (Compile(method)) { compiled++; } else { skipped++; } }
                    foreach (MethodBase method in type.GetConstructors(all)) { if (Compile(method)) { compiled++; } else { skipped++; } }
                }
            }
            string text = "Pre-compile game code: " + compiled + " methods in " + watch.Elapsed.TotalSeconds.ToString("0.0") + " s (" + skipped + " skipped)";
            Log(Level.Info, text);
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
}
