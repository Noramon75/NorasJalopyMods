using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxNoCarParticles: patch sites (game side: Car/GfxNoCarParticles.cs).
    internal static class GfxNoCarParticlesPatch
    {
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
