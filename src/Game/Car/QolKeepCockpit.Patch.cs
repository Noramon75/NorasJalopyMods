using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolKeepCockpit: patch sites (game side: Car/QolKeepCockpit.cs).
    internal static class QolKeepCockpitPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["KeepCockpit"] = 4,
        };

        // Postfix QolKeepCockpit.Saved at the only ret of mainMenu.SaveData, Erase at the end of
        // MainMenuClickers.EraseSaveData (new game), Window at the end of WindowLogic.Start, and
        // Mirror at the end of MirrorLogic.Start (after the prefix of Wing mirror position).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["KeepCockpit"] = Postfix(FindMethodByName(module, "mainMenu", "SaveData"), refs.Get("QolKeepCockpit", "Saved"))
                + Postfix(module, "MainMenuClickers", "EraseSaveData", refs.Get("QolKeepCockpit", "Erase"))
                + Postfix(module, "WindowLogic", "Start", refs.Get("QolKeepCockpit", "Window"))
                + Postfix(module, "MirrorLogic", "Start", refs.Get("QolKeepCockpit", "Mirror"));
        }
    }
}
