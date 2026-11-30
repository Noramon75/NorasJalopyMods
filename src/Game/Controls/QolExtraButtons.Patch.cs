using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolExtraButtons: catalog entry and patch sites (game side: Controls/QolExtraButtons.cs).
    internal static class QolExtraButtonsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ExtraButtons, Name = "Extra key bindings", Tab = ModTab.QualityOfLife, Category = "Controls",
            Description = "Adds keyboard controls for the car and a key for running on foot.",
            // Short on purpose: the keys themselves are listed on the game's page.
            Help = "Adds a number of new key functions: in the car (lights, indicators, horn, doors, windows, the key, the travel book and more) and on foot (running).\n\nYou can see and change all of them in the game's options menu: Options > Gameplay > key input, then the KEYS button at the bottom left.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ExtraButtons.Prefix"] = 7,
            ["ExtraButtons.WiperSpray"] = 1,
            ["ExtraButtons.DriverDoor"] = 1,
            ["ExtraButtons.DriverWindow"] = 1,
            ["ExtraButtons.GetOut"] = 1,
            ["ExtraButtons.InsertKey"] = 1,
            ["ExtraButtons.IgnitionHeld"] = 4,
            ["ExtraButtons.IgnitionReleased"] = 2,
            ["ExtraButtons.HornReleased"] = 2,
            ["ExtraButtons.IgnitionHovered"] = 1,
            ["ExtraButtons.KeyChild"] = 1,
            ["ExtraButtons.WalkSpeed"] = 1,
            ["ExtraButtons.DropButton"] = 9,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var down = refs.Get("QolExtraButtons", "Down");
            var getGameObject = FindMemberReference(module, "UnityEngine.GameObject UnityEngine.Component::get_gameObject()");
            var sendMessage = FindMemberReference(module, "System.Void UnityEngine.GameObject::SendMessage(System.String)");

            // Prefix in each control's Update(): if (QolExtraButtons.Down(action)) gameObject.SendMessage("Trigger").
            int prefixes = 0;
            foreach (var control in ExtraButtonControls)
            {
                var update = FindMethod(module, control.Key, "Update");
                var il = update.Body.GetILProcessor();
                var first = update.Body.Instructions[0];
                foreach (var ins in new[] {
                    il.Create(OpCodes.Ldstr, control.Value),
                    il.Create(OpCodes.Call, down),
                    il.Create(OpCodes.Brfalse, first),
                    il.Create(OpCodes.Ldarg_0),
                    il.Create(OpCodes.Callvirt, getGameObject),
                    il.Create(OpCodes.Ldstr, "Trigger"),
                    il.Create(OpCodes.Callvirt, sendMessage) })
                {
                    il.InsertBefore(first, ins);
                }
                prefixes++;
            }
            counts["ExtraButtons.Prefix"] = prefixes;

            // Key actions of controls the game has several of or that need an object: the hook gets
            // the control (this) and picks the player's own instance.
            counts["ExtraButtons.WiperSpray"] = Prefix(module, "WindowWiperSprayLogic", "Update", refs.Get("QolExtraButtons", "WiperSpray"));
            counts["ExtraButtons.DriverDoor"] = Prefix(module, "DoorLogic", "Update", refs.Get("QolExtraButtons", "DriverDoor"));
            counts["ExtraButtons.DriverWindow"] = Prefix(module, "WindowLogic", "Update", refs.Get("QolExtraButtons", "DriverWindow"));
            counts["ExtraButtons.GetOut"] = Prefix(module, "DoorExitLogic", "Update", refs.Get("QolExtraButtons", "GetOut"));
            counts["ExtraButtons.InsertKey"] = Prefix(module, "IgnitionLogic", "Update", refs.Get("QolExtraButtons", "InsertKeyPressed"));
        }

        internal static void PatchKeys(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Hold and release checks of horn and ignition: Input.GetKey/GetKeyUp(mouse button) is
            // replaced by a method with the same argument that also checks the key.
            const string getKey = "System.Boolean UnityEngine.Input::GetKey(System.String)";
            const string getKeyUp = "System.Boolean UnityEngine.Input::GetKeyUp(System.String)";
            var ignitionUpdate = FindMethod(module, "IgnitionLogic", "Update");
            var ignitionTrigger = CoroutineMoveNext(module, "IgnitionLogic", "Trigger");
            var hornUpdate = FindMethod(module, "CarHorn", "Update");
            counts["ExtraButtons.IgnitionHeld"] = Swap(ignitionUpdate, getKey, refs.Get("QolExtraButtons", "IgnitionHeld"))
                + Swap(ignitionTrigger, getKey, refs.Get("QolExtraButtons", "IgnitionHeld"));
            counts["ExtraButtons.IgnitionReleased"] = Swap(ignitionUpdate, getKeyUp, refs.Get("QolExtraButtons", "IgnitionReleased"));
            counts["ExtraButtons.HornReleased"] = Swap(hornUpdate, getKeyUp, refs.Get("QolExtraButtons", "HornReleased"));

            // Cranking in IgnitionLogic.Update needs "isTriggered && isGlowing" (cursor on the key);
            // the isGlowing read right after the isTriggered check goes through IgnitionHovered.
            var hovered = refs.Get("QolExtraButtons", "IgnitionHovered");
            var ign = ignitionUpdate.Body.Instructions.ToList();
            int hover = 0;
            for (int i = 3; i < ign.Count; i++)
            {
                if (IsField(ign[i], OpCodes.Ldfld, "IgnitionLogic", "isGlowing") && IsField(ign[i - 3], OpCodes.Ldfld, "IgnitionLogic", "isTriggered")
                    && ign[i - 2].OpCode == OpCodes.Brfalse)
                {
                    ignitionUpdate.Body.GetILProcessor().InsertAfter(ign[i], Instruction.Create(OpCodes.Call, hovered));
                    hover++;
                }
            }
            counts["ExtraButtons.IgnitionHovered"] = hover;

            // IgnitionLogic.Trigger: the game's only key test is "transform.parent.GetChild(1)", the
            // key's drop-off point, which always exists; GetChild goes through QolExtraButtons.KeyChild,
            // which returns null while no key is inserted.
            int keyChild = 0;
            foreach (var ins in CoroutineMoveNext(module, "IgnitionLogic", "Trigger").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference gc && gc.DeclaringType.Name == "Transform" && gc.Name == "GetChild"
                    && IsI4(ins.Previous, 1) && ins.Previous.Previous.OpCode == OpCodes.Callvirt && ins.Previous.Previous.Operand is MethodReference gp && gp.Name == "get_parent")
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("QolExtraButtons", "KeyChild");
                    keyChild++;
                }
            }
            counts["ExtraButtons.KeyChild"] = keyChild;

            // Walking speed: RigidbodyController.FixedUpdate sets speed = 8 (ldc.i4.8; conv.r4;
            // stfld speed) when standing; the constant becomes a call (conv.r4 on a float is a no-op).
            var walkSpeed = refs.Get("QolExtraButtons", "WalkSpeed");
            int speed = 0;
            var list = FindMethod(module, "RigidbodyController", "FixedUpdate").Body.Instructions.ToList();
            for (int i = 0; i < list.Count - 2; i++)
            {
                if (list[i].OpCode == OpCodes.Ldc_I4_8 && list[i + 1].OpCode == OpCodes.Conv_R4 &&
                    list[i + 2].OpCode == OpCodes.Stfld && ((FieldReference)list[i + 2].Operand).Name == "speed")
                {
                    list[i].OpCode = OpCodes.Call;
                    list[i].Operand = walkSpeed;
                    speed++;
                }
            }
            counts["ExtraButtons.WalkSpeed"] = speed;

            // Drop item: besides assignedInputStrings[18]/[19] the game tests
            // Input.GetButtonDown("Drop"), an input manager button that stays on Q whatever is bound on
            // the key page. Every such call goes through QolExtraButtons.DropButton, which ignores it
            // while Extra key bindings is on. "Pause" and other buttons stay as they are.
            var dropButton = refs.Get("QolExtraButtons", "DropButton");
            int drops = 0;
            var drop = new Stack<TypeDefinition>(module.Types);
            while (drop.Count > 0)
            {
                var t = drop.Pop();
                foreach (var nested in t.NestedTypes) { drop.Push(nested); }
                foreach (var m in t.Methods.Where(m => m.HasBody))
                {
                    foreach (var ins in m.Body.Instructions)
                    {
                        if (ins.OpCode == OpCodes.Call && ins.Operand is MethodReference g && g.FullName == "System.Boolean UnityEngine.Input::GetButtonDown(System.String)"
                            && ins.Previous != null && ins.Previous.OpCode == OpCodes.Ldstr && (string)ins.Previous.Operand == "Drop")
                        {
                            ins.Operand = dropButton;
                            drops++;
                        }
                    }
                }
            }
            counts["ExtraButtons.DropButton"] = drops;
        }

        // Dashboard control class -> action name passed to QolExtraButtons.Down.
        internal static readonly KeyValuePair<string, string>[] ExtraButtonControls =
        {
            new KeyValuePair<string, string>("HandbrakeLogic", "Handbrake"),
            new KeyValuePair<string, string>("HazardsLogic", "HazardLights"),
            new KeyValuePair<string, string>("CarHorn", "Horn"),
            new KeyValuePair<string, string>("IgnitionLogic", "Ignition"),
            new KeyValuePair<string, string>("WindowWipersLogic", "Wipers"),
            new KeyValuePair<string, string>("HeadlightLogic", "Lights"),
            new KeyValuePair<string, string>("RadioFreqLogic", "Radio"),
        };
    }
}
