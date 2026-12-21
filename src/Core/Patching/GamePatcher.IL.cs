using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace NorasJalopyMods.Core
{
    // IL helpers of the patcher: finding methods and inserting or swapping hook calls.
    public static partial class GamePatcher
    {
        // "ldarg.0; call hook(this)" at the start of a parameterless instance method.
        internal static int Prefix(ModuleDefinition module, string type, string method, MethodReference hook)
        {
            var target = FindMethod(module, type, method);
            var il = target.Body.GetILProcessor();
            var first = target.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Call, hook));
            return 1;
        }

        internal const string IntRange = "System.Int32 UnityEngine.Random::Range(System.Int32,System.Int32)";

        internal static bool IsR4(Instruction ins, float value) => ins.OpCode == OpCodes.Ldc_R4 && (float)ins.Operand == value;
        internal static readonly OpCode[] ShortI4 = { OpCodes.Ldc_I4_0, OpCodes.Ldc_I4_1, OpCodes.Ldc_I4_2, OpCodes.Ldc_I4_3, OpCodes.Ldc_I4_4, OpCodes.Ldc_I4_5, OpCodes.Ldc_I4_6, OpCodes.Ldc_I4_7, OpCodes.Ldc_I4_8 };
        internal static bool IsI4(Instruction ins, int value) =>
            ins != null && ((ins.OpCode == OpCodes.Ldc_I4_S && (sbyte)ins.Operand == value) || (ins.OpCode == OpCodes.Ldc_I4 && (int)ins.Operand == value)
            || (value >= 0 && value < ShortI4.Length && ins.OpCode == ShortI4[value]));
        internal static bool IsCall(Instruction ins, string fullName) => ins.OpCode == OpCodes.Call && ins.Operand is MethodReference m && m.FullName == fullName;
        internal static bool IsBle(Instruction ins) => ins.OpCode == OpCodes.Ble || ins.OpCode == OpCodes.Ble_S || ins.OpCode == OpCodes.Ble_Un || ins.OpCode == OpCodes.Ble_Un_S;
        internal static bool IsBge(Instruction ins) => ins.OpCode == OpCodes.Bge || ins.OpCode == OpCodes.Bge_S || ins.OpCode == OpCodes.Bge_Un || ins.OpCode == OpCodes.Bge_Un_S;
        internal static bool IsLdloc(Instruction ins, int index) =>
            (index == 1 && ins.OpCode == OpCodes.Ldloc_1) || (index == 2 && ins.OpCode == OpCodes.Ldloc_2)
            || ((ins.OpCode == OpCodes.Ldloc_S || ins.OpCode == OpCodes.Ldloc) && ins.Operand is VariableDefinition v && v.Index == index);

        // "this" passed to a hook at the end of a parameterless instance method. The method's only
        // ret becomes "ldarg.0" (branches to it stay valid) and "call hook; ret" follow it.
        internal static int Postfix(ModuleDefinition module, string type, string method, MethodReference hook)
        {
            return Postfix(FindMethod(module, type, method), hook);
        }

        // The same for any void instance method (its parameters are not passed to the hook).
        internal static int Postfix(MethodDefinition target, MethodReference hook)
        {
            if (target.IsStatic || target.ReturnType.MetadataType != MetadataType.Void) { throw new PatchException($"{target.FullName}: unexpected signature."); }
            var rets = target.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToList();
            if (rets.Count != 1 || target.Body.HasExceptionHandlers) { throw new PatchException($"{target.DeclaringType.Name}.{target.Name}: expected one ret and no handlers."); }
            var il = target.Body.GetILProcessor();
            var ret = rets[0];
            var call = il.Create(OpCodes.Call, hook);
            ret.OpCode = OpCodes.Ldarg_0;
            il.InsertAfter(ret, call);
            il.InsertAfter(call, il.Create(OpCodes.Ret));
            return 1;
        }

        // "if (hook(this)) return;" at the start of a parameterless void instance method (the same
        // shape as the CheatCarNeverDirty.Skip prefix, with "this" passed).
        internal static int SkipPrefix(ModuleDefinition module, string type, string method, MethodReference hook)
        {
            var target = FindMethod(module, type, method);
            if (target.ReturnType.MetadataType != MetadataType.Void) { throw new PatchException($"{type}.{method}: unexpected signature."); }
            var il = target.Body.GetILProcessor();
            var first = target.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Call, hook));
            il.InsertBefore(first, il.Create(OpCodes.Brfalse, first));
            il.InsertBefore(first, il.Create(OpCodes.Ret));
            return 1;
        }

        // "var r = hook(this); if (r != null) return r;" at the start of a parameterless instance
        // method returning IEnumerator (a UnityScript coroutine starter): the hook returns null to
        // run the original and an enumerator to refuse.
        internal static int SkipPrefixEnumerator(ModuleDefinition module, string type, string method, MethodReference hook)
        {
            var target = FindMethod(module, type, method);
            if (target.ReturnType.FullName != "System.Collections.IEnumerator") { throw new PatchException($"{type}.{method}: unexpected signature."); }
            var il = target.Body.GetILProcessor();
            var first = target.Body.Instructions[0];
            var drop = il.Create(OpCodes.Pop);
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Call, hook));
            il.InsertBefore(first, il.Create(OpCodes.Dup));
            il.InsertBefore(first, il.Create(OpCodes.Brfalse, drop));
            il.InsertBefore(first, il.Create(OpCodes.Ret));
            il.InsertBefore(first, drop);
            return 1;
        }

        // Every read of the float field owner.field in the type and its nested types (UnityScript
        // coroutines) goes through the static hook taking the owner: "ldfld" becomes "call hook",
        // same stack. An "ldfld" for which skip returns true stays. "ldflda" (the storage manual and
        // the notepad call ToString() on the field's address) becomes "call hook; stloc tmp;
        // ldloca tmp", so the call still has an address to work on; one new local per method.
        internal static int SwapFloatField(ModuleDefinition module, string type, string owner, string field, MethodReference hook, Func<Instruction, bool> skip)
        {
            var root = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            int n = 0;
            var pending = new Stack<TypeDefinition>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                var t = pending.Pop();
                foreach (var nested in t.NestedTypes) { pending.Push(nested); }
                foreach (var m in t.Methods.Where(m => m.HasBody))
                {
                    VariableDefinition temp = null;
                    foreach (var ins in m.Body.Instructions.ToList())
                    {
                        if (IsField(ins, OpCodes.Ldflda, owner, field))
                        {
                            if (temp == null) { temp = new VariableDefinition(module.TypeSystem.Single); m.Body.Variables.Add(temp); }
                            var il = m.Body.GetILProcessor();
                            ins.OpCode = OpCodes.Call; ins.Operand = hook;
                            var store = il.Create(OpCodes.Stloc, temp);
                            il.InsertAfter(ins, store);
                            il.InsertAfter(store, il.Create(OpCodes.Ldloca, temp));
                            n++;
                            continue;
                        }
                        if (!IsField(ins, OpCodes.Ldfld, owner, field)) { continue; }
                        if (skip != null && skip(ins)) { continue; }
                        ins.OpCode = OpCodes.Call;
                        ins.Operand = hook;
                        n++;
                    }
                }
            }
            return n;
        }

        // Every "stfld owner::field" directly after "ldc.i4.0; conv.r4" (UnityScript's float zero) in
        // the type and its nested types (coroutines) becomes "call hook": the hook takes the owner and
        // the value, so the stack before it is the same as before the store.
        internal static int ZeroStoreToHook(ModuleDefinition module, string type, string owner, string field, MethodReference hook)
        {
            var root = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            int n = 0;
            var pending = new Stack<TypeDefinition>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                var t = pending.Pop();
                foreach (var nested in t.NestedTypes) { pending.Push(nested); }
                foreach (var m in t.Methods.Where(m => m.HasBody))
                {
                    foreach (var ins in m.Body.Instructions)
                    {
                        if (!IsField(ins, OpCodes.Stfld, owner, field) || ins.Previous == null || ins.Previous.OpCode != OpCodes.Conv_R4 || !IsI4(ins.Previous.Previous, 0)) { continue; }
                        ins.OpCode = OpCodes.Call;
                        ins.Operand = hook;
                        n++;
                    }
                }
            }
            return n;
        }

        // Every "stfld owner::field" in the type and its nested types becomes "call hook": the hook
        // takes the owner and the value, so the stack stays the same.
        internal static int FieldStoreToHook(ModuleDefinition module, string type, string owner, string field, MethodReference hook)
        {
            var root = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            int n = 0;
            var pending = new Stack<TypeDefinition>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                var t = pending.Pop();
                foreach (var nested in t.NestedTypes) { pending.Push(nested); }
                foreach (var m in t.Methods.Where(m => m.HasBody))
                {
                    foreach (var ins in m.Body.Instructions)
                    {
                        if (!IsField(ins, OpCodes.Stfld, owner, field)) { continue; }
                        ins.OpCode = OpCodes.Call;
                        ins.Operand = hook;
                        n++;
                    }
                }
            }
            return n;
        }

        // Replaces every "callvirt Type::Method" (an instance method without arguments) in a method
        // by a static hook taking the instance; the stack stays the same.
        internal static int ReplaceCall(MethodDefinition method, string type, string name, MethodReference hook)
        {
            int n = 0;
            foreach (var ins in method.Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == type && m.Name == name && !m.HasParameters)
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = hook;
                    n++;
                }
            }
            return n;
        }

        internal static MethodDefinition FindMethodByName(ModuleDefinition module, string type, string method)
        {
            var t = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            var found = t.Methods.Where(m => m.Name == method && m.HasBody).ToList();
            if (found.Count != 1) { throw new PatchException($"Method {type}.{method} not found."); }
            return found[0];
        }

        // Index of the local an stloc instruction stores to, or null.
        internal static int? StoredLocal(Instruction ins)
        {
            if (ins.OpCode == OpCodes.Stloc_0) { return 0; }
            if (ins.OpCode == OpCodes.Stloc_1) { return 1; }
            if (ins.OpCode == OpCodes.Stloc_2) { return 2; }
            if (ins.OpCode == OpCodes.Stloc_3) { return 3; }
            if ((ins.OpCode == OpCodes.Stloc_S || ins.OpCode == OpCodes.Stloc) && ins.Operand is VariableDefinition v) { return v.Index; }
            return null;
        }

        // Index of the local an ldloc instruction loads, or null.
        internal static int? LoadedLocal(Instruction ins)
        {
            if (ins.OpCode == OpCodes.Ldloc_0) { return 0; }
            if (ins.OpCode == OpCodes.Ldloc_1) { return 1; }
            if (ins.OpCode == OpCodes.Ldloc_2) { return 2; }
            if (ins.OpCode == OpCodes.Ldloc_3) { return 3; }
            if ((ins.OpCode == OpCodes.Ldloc_S || ins.OpCode == OpCodes.Ldloc) && ins.Operand is VariableDefinition v) { return v.Index; }
            return null;
        }

        internal static bool IsField(Instruction ins, OpCode op, string type, string field) =>
            ins.OpCode == op && ins.Operand is FieldReference f && f.DeclaringType.Name == type && f.Name == field;

        internal static int Swap(MethodDefinition method, string from, MethodReference to)
        {
            int n = 0;
            foreach (var ins in method.Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Call && ins.Operand is MethodReference m && m.FullName == from) { ins.Operand = to; n++; }
            }
            return n;
        }

        internal static MethodDefinition FindMethod(ModuleDefinition module, string type, string method)
        {
            var t = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            return t.Methods.SingleOrDefault(m => m.Name == method && !m.HasParameters && m.HasBody)
                ?? throw new PatchException($"Method {type}.{method} not found.");
        }

        // UnityScript compiles a coroutine to a nested type "$<Name>$<n>" with a nested enumerator
        // type whose MoveNext holds the code.
        internal static MethodDefinition CoroutineMoveNext(ModuleDefinition module, string type, string coroutine)
        {
            var t = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            var moveNext = t.NestedTypes.Where(n => n.Name.StartsWith("$" + coroutine + "$", StringComparison.Ordinal))
                .SelectMany(n => n.NestedTypes).SelectMany(n => n.Methods).Where(m => m.Name == "MoveNext").ToList();
            if (moveNext.Count != 1) { throw new PatchException($"Coroutine {type}.{coroutine} not found."); }
            return moveNext[0];
        }

        internal static MethodReference FindMemberReference(ModuleDefinition module, string fullName)
        {
            return module.GetMemberReferences().OfType<MethodReference>().FirstOrDefault(m => m.FullName == fullName)
                ?? throw new PatchException($"Reference {fullName} not found.");
        }
    }
}
