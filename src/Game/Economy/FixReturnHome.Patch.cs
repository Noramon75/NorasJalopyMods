using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixReturnHome: patch sites (game side: Economy/FixReturnHome.cs).
    internal static class FixReturnHomePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ReturnHomeFix"] = 2,
        };

        // Prefix FixReturnHome.Home(this) in mainMenu.SaveAndReturnHome (the pause menu's return
        // home, and the end of ReloadLevel1), and prefix FixReturnHome.Restart(this) in
        // mainMenu.RestartDemo, which starts ReloadLevel1 and so tells Home that the game counts
        // the day itself.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            int sites = Prefix(module, "mainMenu", "SaveAndReturnHome", refs.Get("FixReturnHome", "Home"));
            sites += Prefix(module, "mainMenu", "RestartDemo", refs.Get("FixReturnHome", "Restart"));
            counts["ReturnHomeFix"] = sites;
        }
    }
}
