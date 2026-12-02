using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBorderRoofSearch: patch sites (game side: Border/FixBorderRoofSearch.cs).
    internal static class FixBorderRoofSearchPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderRoofSearchFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BorderRoofSearchFix"] = RoofLoop(module, "PerformBootSearch", refs.Get("FixBorderRoofSearch", "Inventory"));
        }

        // BorderLogic.PerformBootSearch and WineAchievementCheck (FixBootleggerRoofPatch) keep both
        // inventories in locals ("ldfld CarLogic::bootInventory; stloc", the same for
        // roofInventory). After the roof's stloc, the "ldloc bootInventory" whose
        // GetComponent<InventoryLogic>() reads slot3x2x3 gets "ldloc roofInventory; call hook"
        // behind it; hook(boot, roof) returns the inventory the loop reads.
        internal static int RoofLoop(ModuleDefinition module, string name, MethodReference hook)
        {
            var method = FindMethod(module, "BorderLogic", name);
            var il = method.Body.GetILProcessor();
            int? boot = null, roof = null;
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "CarLogic", "bootInventory") && ins.Next != null && boot == null) { boot = StoredLocal(ins.Next); continue; }
                if (IsField(ins, OpCodes.Ldfld, "CarLogic", "roofInventory") && ins.Next != null && roof == null) { roof = StoredLocal(ins.Next); continue; }
                if (boot == null || roof == null || LoadedLocal(ins) != boot) { continue; }
                var read = ins.Next;
                for (int i = 0; i < 6 && read != null && !IsField(read, OpCodes.Ldfld, "InventoryLogic", "slot3x2x3"); i++) { read = read.Next; }
                if (read == null || !IsField(read, OpCodes.Ldfld, "InventoryLogic", "slot3x2x3")) { continue; }
                il.InsertAfter(ins, il.Create(OpCodes.Call, hook));
                il.InsertAfter(ins, il.Create(OpCodes.Ldloc, method.Body.Variables[roof.Value]));
                sites++;
            }
            return sites;
        }
    }
}
