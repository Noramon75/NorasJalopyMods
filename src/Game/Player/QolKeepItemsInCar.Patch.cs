using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolKeepItemsInCar: catalog entry and patch sites (game side: Player/QolKeepItemsInCar.cs).
    internal static class QolKeepItemsInCarPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.KeepItemsInCar, Name = "Keep items when getting in", Tab = ModTab.QualityOfLife, Category = "Car", Warning = true,
            WarningText = "Held items stay in your hands while you drive; heavy items and loose ones may behave oddly.",
            Description = "Getting into the car keeps the items in your hands.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["KeepItemsInCar"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // The same method starts the coroutine "DropAllItems" by name (ldstr, callvirt
            // StartCoroutine(string)); the call becomes QolKeepItemsInCar.Start(this, name), same stack.
            counts["KeepItemsInCar"] = ReplaceDropAllItems(FindMethod(module, "SeatLogic", "Trigger"), refs.Get("QolKeepItemsInCar", "Start"));
        }

        internal static int ReplaceDropAllItems(MethodDefinition method, MethodReference hook)
        {
            int n = 0;
            var code = method.Body.Instructions;
            for (int i = 1; i < code.Count; i++)
            {
                var ins = code[i];
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.Name == "StartCoroutine" && m.Parameters.Count == 1
                    && m.Parameters[0].ParameterType.FullName == "System.String"
                    && code.Skip(Math.Max(0, i - 3)).Take(3).Any(x => x.OpCode == OpCodes.Ldstr && (string)x.Operand == "DropAllItems"))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = hook;
                    n++;
                }
            }
            return n;
        }
    }
}
