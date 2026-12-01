using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolAutoDialogs: patch sites (game side: Dialogs/QolAutoDialogs.cs).
    internal static class QolAutoDialogsPatch
    {
        // The speakers whose coroutines wait for a click after a line (docs/game/dialogs.md).
        static readonly string[] Speakers = { "Scene1_Logic", "UncleLogic", "MotelLogic", "BorderLogic", "Shop", "LaikaBuilding", "doorKnocking" };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["AutoDialogs"] = 100,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Input.GetButtonDown("Fire1") (ldstr "Fire1"; call GetButtonDown) in the speakers and
            // their coroutines; the result goes through QolAutoDialogs.Click.
            var hook = refs.Get("QolAutoDialogs", "Click");
            int sites = 0;
            foreach (var type in module.Types.Where(t => Speakers.Contains(t.Name)).SelectMany(AndNested))
            {
                foreach (var method in type.Methods.Where(m => m.HasBody))
                {
                    var il = method.Body.GetILProcessor();
                    foreach (var ins in method.Body.Instructions.ToList())
                    {
                        if (ins.OpCode != OpCodes.Ldstr || (string)ins.Operand != "Fire1") { continue; }
                        var call = ins.Next;
                        if (call == null || call.OpCode != OpCodes.Call || !(call.Operand is MethodReference m) || m.Name != "GetButtonDown" || m.DeclaringType.Name != "Input") { continue; }
                        il.InsertAfter(call, il.Create(OpCodes.Call, hook));
                        sites++;
                    }
                }
            }
            counts["AutoDialogs"] = sites;
        }

        static IEnumerable<TypeDefinition> AndNested(TypeDefinition type) => new[] { type }.Concat(type.NestedTypes.SelectMany(AndNested));
    }
}
