using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatCarNeverDirty: catalog entry and patch sites (game side: Car/CheatCarNeverDirty.cs).
    internal static class CheatCarNeverDirtyPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CarNeverDirty, Name = "Car never dirty", Tab = ModTab.Cheats, Category = "Cleaning",
            Description = "Prevents dirt from dirt roads, grass, and puddles, and cleans the car when a save is loaded.",
            Achievements = "Prevents: Proud Owner (clean dirt off the car 50 times).",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["CarNeverDirty.Rate"] = 8,
            ["CarNeverDirty.Puddle"] = 8,
            ["CarNeverDirty.Load"] = 22,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarLogic.Update: the dirt rates "c * deltaTime" stored into locals 1-4 (dirt road and
            // grass, body and wheels) go through CheatCarNeverDirty.Rate. Rain washing uses other locals.
            var rate = refs.Get("CheatCarNeverDirty", "Rate");
            var update = FindMethod(module, "CarLogic", "Update");
            var il = update.Body.GetILProcessor();
            var list = update.Body.Instructions.ToList();
            int rates = 0;
            for (int i = 0; i < list.Count - 3; i++)
            {
                if (list[i].OpCode == OpCodes.Ldc_R4 && list[i + 1].OpCode == OpCodes.Call && list[i + 1].Operand is MethodReference dt &&
                    dt.Name == "get_deltaTime" && list[i + 2].OpCode == OpCodes.Mul && StoredLocal(list[i + 3]) is int local && local >= 1 && local <= 4)
                {
                    il.InsertAfter(list[i + 2], il.Create(OpCodes.Call, rate));
                    rates++;
                }
            }
            counts["CarNeverDirty.Rate"] = rates;

            // Director.<Wheel>PuddleSplash/Glide only fade dirt up: "if (CheatCarNeverDirty.Skip()) return;" in front.
            var skip = refs.Get("CheatCarNeverDirty", "Skip");
            int puddles = 0;
            foreach (var m in module.GetType("Director").Methods.Where(m => m.HasBody &&
                (m.Name.EndsWith("PuddleSplash", StringComparison.Ordinal) || m.Name.EndsWith("PuddleGlide", StringComparison.Ordinal))))
            {
                if (m.ReturnType.MetadataType != MetadataType.Void || m.HasParameters) { throw new PatchException($"Director.{m.Name}: unexpected signature."); }
                var pil = m.Body.GetILProcessor();
                var first = m.Body.Instructions[0];
                pil.InsertBefore(first, pil.Create(OpCodes.Call, skip));
                pil.InsertBefore(first, pil.Create(OpCodes.Brfalse, first));
                pil.InsertBefore(first, pil.Create(OpCodes.Ret));
                puddles++;
            }
            counts["CarNeverDirty.Puddle"] = puddles;

            // Loading a save: every ES2.Load<float>("...dirt...") of the car's start coroutine and of
            // CarPerformance.LoadTyreComponents goes through CheatCarNeverDirty.Level.
            var level = refs.Get("CheatCarNeverDirty", "Level");
            int loads = 0;
            foreach (var m in new[] { CoroutineMoveNext(module, "CarLogic", "Start"), FindMethod(module, "CarPerformance", "LoadTyreComponents") })
            {
                var lil = m.Body.GetILProcessor();
                var ins = m.Body.Instructions.ToList();
                for (int i = 1; i < ins.Count; i++)
                {
                    if (ins[i].OpCode == OpCodes.Call && ins[i].Operand is GenericInstanceMethod g && g.ElementMethod.Name == "Load" &&
                        g.DeclaringType.Name == "ES2" && g.GenericArguments.Count == 1 && g.GenericArguments[0].MetadataType == MetadataType.Single &&
                        ins[i - 1].OpCode == OpCodes.Ldstr && ((string)ins[i - 1].Operand).IndexOf("dirt", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lil.InsertAfter(ins[i], lil.Create(OpCodes.Call, level));
                        loads++;
                    }
                }
            }
            counts["CarNeverDirty.Load"] = loads;
        }
    }
}
