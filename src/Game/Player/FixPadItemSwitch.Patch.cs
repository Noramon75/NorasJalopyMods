using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixPadItemSwitch: patch sites (game side: Player/FixPadItemSwitch.cs).
    internal static class FixPadItemSwitchPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["PadItemSwitchFix"] = 3,
        };

        const string GetAxis = "System.Single UnityEngine.Input::GetAxis(System.String)";

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // DragRigidbody.Update reads the D-pad twice:
            //   ldstr "JoypadDpadX"; call Input.GetAxis; ldc.r4 1;  bne.un ...; ... callvirt MoveItemsRight
            //   ldstr "JoypadDpadX"; call Input.GetAxis; ldc.r4 -1; bne.un ...; ... callvirt MoveItemsRight
            // Both reads become PadInput.Axis (2 sites), and the MoveItemsRight of the -1 branch
            // becomes FixPadItemSwitch.Left(this) (1 site; "this" is already on the stack for the call).
            var method = FindMethod(module, "DragRigidbody", "Update");
            var list = method.Body.Instructions;
            var axis = refs.Get("PadInput", "Axis");
            var left = refs.Get("FixPadItemSwitch", "Left");
            int sites = 0;
            foreach (var read in list.Where(i => IsCall(i, GetAxis) && i.Previous != null && i.Previous.OpCode == OpCodes.Ldstr && (string)i.Previous.Operand == "JoypadDpadX").ToList())
            {
                read.Operand = axis;
                sites++;
                if (read.Next == null || !IsR4(read.Next, -1f)) { continue; }
                for (var ins = read.Next; ins != null; ins = ins.Next)
                {
                    if ((ins.OpCode == OpCodes.Callvirt || ins.OpCode == OpCodes.Call) && ins.Operand is MethodReference m && m.DeclaringType.Name == "DragRigidbody" && m.Name == "MoveItemsRight")
                    {
                        ins.OpCode = OpCodes.Call;
                        ins.Operand = left;
                        sites++;
                        break;
                    }
                    if (IsCall(ins, GetAxis)) { break; }
                }
            }
            counts["PadItemSwitchFix"] = sites;
        }
    }
}
