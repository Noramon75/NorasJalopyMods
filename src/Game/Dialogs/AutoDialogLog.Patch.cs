using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of AutoDialogLog: patch sites (game side: Dialogs/AutoDialogLog.cs).
    internal static class AutoDialogLogPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["DialogLog"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // "ldarg.0; call AutoDialogLog.Line" at the start of DialogueStuffs.StartTypeText(GameObject).
            var method = FindMethodByName(module, "DialogueStuffs", "StartTypeText");
            var il = method.Body.GetILProcessor();
            var first = method.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Call, refs.Get("AutoDialogLog", "Line")));
            counts["DialogLog"] = 1;
        }
    }
}
