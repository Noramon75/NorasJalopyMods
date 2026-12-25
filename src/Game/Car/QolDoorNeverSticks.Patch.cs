using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolDoorNeverSticks: patch sites (game side: Car/QolDoorNeverSticks.cs).
    internal static class QolDoorNeverSticksPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["DoorNeverSticks.Door"] = 2,
            ["DoorNeverSticks.Window"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Both chances once for opening and once for closing.
            counts["DoorNeverSticks.Door"] = After(CoroutineMoveNext(module, "DoorLogic", "Trigger"), "DoorLogic", "brokenDoorFailChance", refs.Get("QolDoorNeverSticks", "DoorChance"));
            counts["DoorNeverSticks.Window"] = After(FindMethod(module, "WindowLogic", "Trigger"), "WindowLogic", "openChance", refs.Get("QolDoorNeverSticks", "WindowChance"));
        }

        static int After(MethodDefinition method, string type, string field, MethodReference hook)
        {
            var il = method.Body.GetILProcessor();
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, type, field)) { il.InsertAfter(ins, il.Create(OpCodes.Call, hook)); sites++; }
            }
            return sites;
        }
    }
}
