using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace NorasJalopyMods.Core
{
    public sealed class PatchException : Exception
    {
        public PatchException(string message) : base(message) { }
    }

    // Patches the ORIGINAL Assembly-UnityScript.dll of game 1.0 once with the hooks of all mods.
    // Every hook calls into NorasJalopyMods.Game, which decides from mods.ini whether to act, so
    // the result is the same for every mod selection (one known hash, PatchInfo.PatchedHash).
    // Architecture and the hook of each mod: docs/architecture.md.
    public static class GamePatcher
    {
        const string ModNamespace = "NorasJalopyMods.";

        // Expected number of sites per hook in game 1.0; any other count aborts the patch.
        internal static readonly Dictionary<string, int> ExpectedCounts = new Dictionary<string, int>
        {
            ["NoWear"] = 80,
            ["PriceInfo"] = 4,
            ["DoorIcons"] = 1,
            ["OpenDoors"] = 1,
            ["NoBorderSearch"] = 6,
            ["ExtraButtons.Prefix"] = 7,
            ["ExtraButtons.IgnitionHeld"] = 4,
            ["ExtraButtons.IgnitionReleased"] = 2,
            ["ExtraButtons.HornReleased"] = 2,
            ["ExtraButtons.WalkSpeed"] = 1,
        };

        // Dashboard control class -> action name passed to ExtraButtons.Down.
        static readonly KeyValuePair<string, string>[] ExtraButtonControls =
        {
            new KeyValuePair<string, string>("HandbrakeLogic", "Handbrake"),
            new KeyValuePair<string, string>("HazardsLogic", "HazardLights"),
            new KeyValuePair<string, string>("CarHorn", "Horn"),
            new KeyValuePair<string, string>("IgnitionLogic", "Ignition"),
            new KeyValuePair<string, string>("WindowWipersLogic", "Wipers"),
            new KeyValuePair<string, string>("HeadlightLogic", "Lights"),
            new KeyValuePair<string, string>("RadioFreqLogic", "Radio"),
        };

        // Returns the patched DLL. original: bytes of the original DLL (hash checked);
        // modAssemblyPath: NorasJalopyMods.Game.dll, whose method signatures the hooks reference.
        public static byte[] Patch(byte[] original, string modAssemblyPath)
        {
            if (Hashes.Sha256(original) != PatchInfo.OriginalHash) { throw new PatchException("The input is not the original Assembly-UnityScript.dll of Jalopy 1.0."); }
            var counts = new Dictionary<string, int>();
            using (var game = AssemblyDefinition.ReadAssembly(new MemoryStream(original), new ReaderParameters { InMemory = true }))
            using (var mods = AssemblyDefinition.ReadAssembly(modAssemblyPath, new ReaderParameters { InMemory = true }))
            {
                if (mods.Name.Name != PatchInfo.ModAssemblyName) { throw new PatchException("Unexpected mod assembly " + mods.Name.Name + "."); }
                var module = game.MainModule;
                var refs = new ModReferences(module, mods.MainModule, game.Name.Name);

                // No Wear first: its sites are found by the original IL offsets.
                counts["NoWear"] = PatchNoWear(module, refs);
                counts["PriceInfo"] = PatchPriceInfo(module, refs.Get("PriceInfo", "Suffix"));
                counts["DoorIcons"] = Prefix(module, "EnvironmentDoors", "Update", refs.Get("DoorIcons", "Tick"));
                counts["OpenDoors"] = Prefix(module, "EnvironmentDoors", "Trigger", refs.Get("OpenDoors", "Trigger"));
                counts["NoBorderSearch"] = PatchBorderSearch(module, refs.Get("BorderSearch", "Guard"));
                PatchExtraButtons(module, refs, counts);

                foreach (var e in ExpectedCounts)
                {
                    int n;
                    counts.TryGetValue(e.Key, out n);
                    if (n != e.Value) { throw new PatchException($"{e.Key}: {n} sites instead of {e.Value}."); }
                }
                var output = new MemoryStream();
                game.Write(output);
                return output.ToArray();
            }
        }

        // References to methods of the mod assembly. Game types in their signatures (for example
        // ObjectPickup) must point to the game module's own definitions; an imported reference
        // would make the DLL reference itself.
        sealed class ModReferences
        {
            readonly ModuleDefinition module;
            readonly ModuleDefinition mods;
            readonly string gameAssembly;

            public ModReferences(ModuleDefinition module, ModuleDefinition mods, string gameAssembly)
            {
                this.module = module; this.mods = mods; this.gameAssembly = gameAssembly;
            }

            TypeReference Map(TypeReference t)
            {
                if (t.Scope is AssemblyNameReference a && a.Name == gameAssembly) { return module.GetType(t.FullName); }
                return module.ImportReference(t);
            }

            public MethodReference Get(string type, string method)
            {
                var typeDef = mods.GetType(ModNamespace + type) ?? throw new PatchException($"Mod type {type} missing.");
                var def = typeDef.Methods.SingleOrDefault(m => m.Name == method && m.IsPublic && m.IsStatic)
                    ?? throw new PatchException($"Mod method {type}.{method} missing.");
                var r = new MethodReference(def.Name, Map(def.ReturnType), module.ImportReference(def.DeclaringType)) { HasThis = false };
                foreach (var p in def.Parameters) { r.Parameters.Add(new ParameterDefinition(p.Name, p.Attributes, Map(p.ParameterType))); }
                return r;
            }
        }

        // Each site: "sub" (once "add") -> "ldc.i4 <category>; call NoWear.SubF/SubI/AddF". The
        // field stored right after the site gives the type (float or int).
        static int PatchNoWear(ModuleDefinition module, ModReferences refs)
        {
            var subF = refs.Get("NoWear", "SubF");
            var subI = refs.Get("NoWear", "SubI");
            var addF = refs.Get("NoWear", "AddF");
            var found = new List<KeyValuePair<Instruction, NoWearSite>>();
            foreach (var site in NoWearSites.All)
            {
                var method = module.LookupToken(new MetadataToken(TokenType.Method, (uint)site.MethodRid)) as MethodDefinition;
                var ins = method?.Body.Instructions.SingleOrDefault(i => i.Offset == site.ILOffset);
                if (ins == null || ins.OpCode.Value != site.OpCode || !(ins.Next?.Operand is FieldReference))
                {
                    throw new PatchException($"No Wear: unexpected code at method {site.MethodRid} IL {site.ILOffset}.");
                }
                found.Add(new KeyValuePair<Instruction, NoWearSite>(ins, site));
            }
            foreach (var e in found)
            {
                var ins = e.Key;
                bool isFloat = ((FieldReference)ins.Next.Operand).FieldType.MetadataType == MetadataType.Single;
                bool add = ins.OpCode == OpCodes.Add;
                if (add && !isFloat) { throw new PatchException("No Wear: int add site."); }
                var call = add ? addF : isFloat ? subF : subI;
                var method = (MethodDefinition)module.LookupToken(new MetadataToken(TokenType.Method, (uint)e.Value.MethodRid));
                ins.OpCode = OpCodes.Ldc_I4;
                ins.Operand = (int)e.Value.Category;
                method.Body.GetILProcessor().InsertAfter(ins, Instruction.Create(OpCodes.Call, call));
            }
            return found.Count;
        }

        // Notepad text in DragRigidbody: "<pickup>.buyValue/sellValue.ToString() + ..." gets
        // "+ PriceInfo.Suffix(pickup, buy)" right after the value.
        static int PatchPriceInfo(ModuleDefinition module, MethodReference suffix)
        {
            int count = 0;
            foreach (var m in module.GetType("DragRigidbody").Methods.Where(m => m.HasBody))
            {
                var list = m.Body.Instructions.ToList();
                var il = m.Body.GetILProcessor();
                for (int i = 1; i < list.Count - 2; i++)
                {
                    if (list[i].OpCode != OpCodes.Ldflda || !(list[i].Operand is FieldReference f) || f.DeclaringType.Name != "ObjectPickup") { continue; }
                    if (f.Name != "buyValue" && f.Name != "sellValue") { continue; }
                    if (!(list[i + 1].Operand is MethodReference ts) || ts.Name != "ToString") { continue; }
                    if (!(list[i + 2].Operand is MethodReference concat) || concat.Name != "op_Addition") { continue; }
                    var load = list[i - 1];
                    var loadCopy = load.Operand == null ? il.Create(load.OpCode) : il.Create(load.OpCode, (VariableDefinition)load.Operand);
                    var flag = il.Create(f.Name == "buyValue" ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
                    var callSuffix = il.Create(OpCodes.Call, suffix);
                    var concat2 = il.Create(OpCodes.Call, concat);
                    il.InsertAfter(list[i + 2], loadCopy);
                    il.InsertAfter(loadCopy, flag);
                    il.InsertAfter(flag, callSuffix);
                    il.InsertAfter(callSuffix, concat2);
                    count++;
                }
            }
            return count;
        }

        // "ldarg.0; call hook(this)" at the start of a parameterless instance method.
        static int Prefix(ModuleDefinition module, string type, string method, MethodReference hook)
        {
            var target = FindMethod(module, type, method);
            var il = target.Body.GetILProcessor();
            var first = target.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Call, hook));
            return 1;
        }

        // BorderLogic.ReadThroughPapers starts the guard with StartCoroutine("GuardToBoot"); the name
        // goes through BorderSearch.Guard, which returns "NoSearch" when the mod is on.
        static int PatchBorderSearch(ModuleDefinition module, MethodReference guard)
        {
            var moveNext = CoroutineMoveNext(module, "BorderLogic", "ReadThroughPapers");
            var il = moveNext.Body.GetILProcessor();
            var sites = moveNext.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "GuardToBoot").ToList();
            foreach (var ins in sites) { il.InsertAfter(ins, il.Create(OpCodes.Call, guard)); }
            return sites.Count;
        }

        static void PatchExtraButtons(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var down = refs.Get("ExtraButtons", "Down");
            var getGameObject = FindMemberReference(module, "UnityEngine.GameObject UnityEngine.Component::get_gameObject()");
            var sendMessage = FindMemberReference(module, "System.Void UnityEngine.GameObject::SendMessage(System.String)");

            // Prefix in each control's Update(): if (ExtraButtons.Down(action)) gameObject.SendMessage("Trigger").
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

            // Hold and release checks of horn and ignition: Input.GetKey/GetKeyUp(mouse button) is
            // replaced by a method with the same argument that also checks the key.
            const string getKey = "System.Boolean UnityEngine.Input::GetKey(System.String)";
            const string getKeyUp = "System.Boolean UnityEngine.Input::GetKeyUp(System.String)";
            var ignitionUpdate = FindMethod(module, "IgnitionLogic", "Update");
            var ignitionTrigger = CoroutineMoveNext(module, "IgnitionLogic", "Trigger");
            var hornUpdate = FindMethod(module, "CarHorn", "Update");
            counts["ExtraButtons.IgnitionHeld"] = Swap(ignitionUpdate, getKey, refs.Get("ExtraButtons", "IgnitionHeld"))
                + Swap(ignitionTrigger, getKey, refs.Get("ExtraButtons", "IgnitionHeld"));
            counts["ExtraButtons.IgnitionReleased"] = Swap(ignitionUpdate, getKeyUp, refs.Get("ExtraButtons", "IgnitionReleased"));
            counts["ExtraButtons.HornReleased"] = Swap(hornUpdate, getKeyUp, refs.Get("ExtraButtons", "HornReleased"));

            // Walking speed: RigidbodyController.FixedUpdate sets speed = 8 (ldc.i4.8; conv.r4;
            // stfld speed) when standing; the constant becomes a call (conv.r4 on a float is a no-op).
            var walkSpeed = refs.Get("ExtraButtons", "WalkSpeed");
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
        }

        static int Swap(MethodDefinition method, string from, MethodReference to)
        {
            int n = 0;
            foreach (var ins in method.Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Call && ins.Operand is MethodReference m && m.FullName == from) { ins.Operand = to; n++; }
            }
            return n;
        }

        static MethodDefinition FindMethod(ModuleDefinition module, string type, string method)
        {
            var t = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            return t.Methods.SingleOrDefault(m => m.Name == method && !m.HasParameters && m.HasBody)
                ?? throw new PatchException($"Method {type}.{method} not found.");
        }

        // UnityScript compiles a coroutine to a nested type "$<Name>$<n>" with a nested enumerator
        // type whose MoveNext holds the code.
        static MethodDefinition CoroutineMoveNext(ModuleDefinition module, string type, string coroutine)
        {
            var t = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            var moveNext = t.NestedTypes.Where(n => n.Name.StartsWith("$" + coroutine + "$", StringComparison.Ordinal))
                .SelectMany(n => n.NestedTypes).SelectMany(n => n.Methods).Where(m => m.Name == "MoveNext").ToList();
            if (moveNext.Count != 1) { throw new PatchException($"Coroutine {type}.{coroutine} not found."); }
            return moveNext[0];
        }

        static MethodReference FindMemberReference(ModuleDefinition module, string fullName)
        {
            return module.GetMemberReferences().OfType<MethodReference>().FirstOrDefault(m => m.FullName == fullName)
                ?? throw new PatchException($"Reference {fullName} not found.");
        }
    }
}
