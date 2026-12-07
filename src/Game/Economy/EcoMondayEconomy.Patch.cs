using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of EcoMondayEconomy: patch sites (game side: Economy/EcoMondayEconomy.cs).
    internal static class EcoMondayEconomyPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MondayEconomy.Load"] = 1,
            ["MondayEconomy.Day"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RouteGenerator.Start: "ES2.Exists(\"economyState\") && routeLevel != 0" -> the
            // routeLevel read is followed by "call LoadLevel(int)".
            var load = refs.Get("EcoMondayEconomy", "LoadLevel");
            var start = CoroutineMoveNext(module, "RouteGenerator", "Start");
            var startIl = start.Body.GetILProcessor();
            int loads = 0;
            foreach (var ins in start.Body.Instructions.ToList())
            {
                if (!IsField(ins, OpCodes.Ldfld, "RouteGenerator", "routeLevel")) { continue; }
                // The key's ldstr stands a few instructions before (Exists, the branch, this, $self).
                bool afterKey = false;
                var p = ins.Previous;
                for (int i = 0; i < 6 && p != null; i++, p = p.Previous)
                {
                    if (p.OpCode == OpCodes.Ldstr && (string)p.Operand == "economyState") { afterKey = true; break; }
                }
                if (!afterKey) { continue; }
                startIl.InsertAfter(ins, startIl.Create(OpCodes.Call, load));
                loads++;
            }
            counts["MondayEconomy.Load"] = loads;

            // "daysPassed = daysPassed + 1" in BedLogic.Trigger and mainMenu.ReloadLevel1: the add
            // is followed by "call NewDay(int)".
            var day = refs.Get("EcoMondayEconomy", "NewDay");
            int days = 0;
            foreach (var method in new[] { CoroutineMoveNext(module, "BedLogic", "Trigger"), CoroutineMoveNext(module, "mainMenu", "ReloadLevel1") })
            {
                var il = method.Body.GetILProcessor();
                foreach (var ins in method.Body.Instructions.ToList())
                {
                    if (ins.OpCode == OpCodes.Add && IsI4(ins.Previous, 1) && ins.Previous.Previous != null && IsField(ins.Previous.Previous, OpCodes.Ldfld, "Director", "daysPassed")
                        && IsField(ins.Next, OpCodes.Stfld, "Director", "daysPassed"))
                    {
                        il.InsertAfter(ins, il.Create(OpCodes.Call, day));
                        days++;
                    }
                }
            }
            counts["MondayEconomy.Day"] = days;
        }
    }
}
