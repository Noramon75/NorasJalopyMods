using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxNoCarParticles: catalog entry and patch sites (game side: Car/GfxNoCarParticles.cs).
    internal static class GfxNoCarParticlesPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoCarParticles, Name = "No particles from the car", Tab = ModTab.Graphics, Category = "Visuals",
            Description = "Removes your car's dust clouds on dirt roads, smoke on grass, tyre smoke when skidding, and exhaust smoke.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoCarParticles"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // SkiddingScript.Update: "skidMudSmoke/skidGrassSmoke.GetComponent<ParticleSystem>().Play()"
            // (dust on dirt roads, smoke on grass) -> GfxNoCarParticles.Play(particleSystem).
            int dust = 0;
            foreach (var ins in FindMethod(module, "SkiddingScript", "Update").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference play && play.DeclaringType.Name == "ParticleSystem" && play.Name == "Play"
                    && !play.HasParameters && (IsField(ins.Previous.Previous, OpCodes.Ldfld, "SkiddingScript", "skidMudSmoke")
                    || IsField(ins.Previous.Previous, OpCodes.Ldfld, "SkiddingScript", "skidGrassSmoke")))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("GfxNoCarParticles", "Play");
                    dust++;
                }
            }
            counts["NoCarParticles"] = dust;
        }
    }
}
