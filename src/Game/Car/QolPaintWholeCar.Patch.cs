using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolPaintWholeCar: catalog entry and patch sites (game side: Car/QolPaintWholeCar.cs).
    internal static class QolPaintWholeCarPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PaintWholeCar, Name = "Paint the whole car", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Spraying a body part paints the whole outside, spraying an interior part the whole interior.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["PaintWholeCar"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // PaintCan.Update: "call QolPaintWholeCar.Apply(this)" right after the only "stfld ammo", which is
            // reached only on frames that paint; the game's own colour writes come before it.
            var update = FindMethod(module, "PaintCan", "Update");
            var il = update.Body.GetILProcessor();
            int n = 0;
            foreach (var ins in update.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Stfld, "PaintCan", "ammo"))
                {
                    var load = il.Create(OpCodes.Ldarg_0);
                    il.InsertAfter(ins, load);
                    il.InsertAfter(load, il.Create(OpCodes.Call, refs.Get("QolPaintWholeCar", "Apply")));
                    n++;
                }
            }
            counts["PaintWholeCar"] = n;
        }
    }
}
