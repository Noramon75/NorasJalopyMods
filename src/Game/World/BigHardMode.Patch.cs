using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BigHardMode: patch sites (game side: World/BigHardMode.cs). The reset and the
    // traffic lock start from MenuStart and need no site of their own.
    internal static class BigHardModePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HardMode"] = 1,
            ["HardMode.Crates"] = 3,
            ["HardMode.WreckParts"] = 1,
            ["HardMode.GuestCash"] = 1,
            ["HardMode.MotelPrice"] = 1,
            ["HardMode.FinePerOffence"] = 2,
            ["HardMode.FinePerGood"] = 5,
            ["HardMode.RouteLength"] = 4,
            ["HardMode.StopOffs"] = 3,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Postfix BigHardMode.NewGame(this) at the only ret of MainMenuClickers.EraseSaveData: a
            // new game's money in Hard+.
            counts["HardMode"] = Postfix(module, "MainMenuClickers", "EraseSaveData", refs.Get("BigHardMode", "NewGame"));
            counts["HardMode.Crates"] = CrateCount(module, refs) + CrateItems(module, refs) + CrateGoods(module, refs);
            // abandonCar's start coroutine: the call SpawnBoot() after the seven Spawn<Part> calls
            // becomes BigHardMode.BeforeWreckBoot(this), which calls it.
            counts["HardMode.WreckParts"] = ReplaceCall(CoroutineMoveNext(module, "abandonCar", "Start"), "abandonCar", "SpawnBoot", refs.Get("BigHardMode", "BeforeWreckBoot"));
            // Postfix BigHardMode.AfterCashSlid(this) in doorKnocking.SlideCashUnderDoor: Hard's half of
            // a shady guest's cash.
            counts["HardMode.GuestCash"] = Postfix(module, "doorKnocking", "SlideCashUnderDoor", refs.Get("BigHardMode", "AfterCashSlid"));
            // Postfix BigHardMode.AfterMotelPrice(this) in MotelLogic.SetMotelPrice: Hard+'s room price.
            counts["HardMode.MotelPrice"] = Postfix(module, "MotelLogic", "SetMotelPrice", refs.Get("BigHardMode", "AfterMotelPrice"));

            // Border fines: the constant 10 of "penaltyFare + 10" (CarLogic.TrafficLightPenalty,
            // PenaltyUp) becomes "call BigHardMode.FinePerOffence()", the 10 of "goods * 10"
            // (BorderLogic.FinePaid and the four dialogue coroutines) "call BigHardMode.FinePerGood()".
            // Same stack: one int pushed.
            var offence = refs.Get("BigHardMode", "FinePerOffence");
            counts["HardMode.FinePerOffence"] = Rate(FindMethod(module, "CarLogic", "TrafficLightPenalty"), OpCodes.Add, offence)
                + Rate(FindMethod(module, "CarLogic", "PenaltyUp"), OpCodes.Add, offence);
            var good = refs.Get("BigHardMode", "FinePerGood");
            int goods = Rate(FindMethod(module, "BorderLogic", "FinePaid"), OpCodes.Mul, good);
            foreach (string coroutine in new[] { "BannedGoodsFound", "StolenGoodsFound", "StolenAndBannedGoodsFound", "DrivingFine" })
            {
                goods += Rate(CoroutineMoveNext(module, "BorderLogic", coroutine), OpCodes.Mul, good);
            }
            counts["HardMode.FinePerGood"] = goods;

            // RouteGenerator.RouteDistances: the four Random.Range(min, max) of the route lengths ->
            // BigHardMode.RouteLength (same arguments and result).
            counts["HardMode.RouteLength"] = Swap(FindMethod(module, "RouteGenerator", "RouteDistances"), IntRange, refs.Get("BigHardMode", "RouteLength"));
            counts["HardMode.StopOffs"] = StopOffs(module, refs, 1) + StopOffs(module, refs, 2) + StopOffs(module, refs, 3);
        }

        // RouteGenerator.GetRoute<n>: the stop-off roll (if/else storing routeNStopOffPoint and
        // routeNStopOff) is followed by the gatherer dispatch "ldarg.0; ldfld drivingTowardsHome",
        // where both branches meet. That ldarg.0 stays first (the branches jump to it) and serves as
        // the hook's argument: "ldc.i4 n; call BigHardMode.StopOffs; ldarg.0" follow it.
        static int StopOffs(ModuleDefinition module, ModReferences refs, int route)
        {
            var method = FindMethod(module, "RouteGenerator", "GetRoute" + route);
            var ins = method.Body.Instructions;
            if (ins.Any(i => i.OpCode.OperandType == OperandType.ShortInlineBrTarget)) { throw new PatchException($"RouteGenerator.GetRoute{route}: short branches."); }
            int last = -1;
            for (int i = 0; i < ins.Count; i++) { if (IsField(ins[i], OpCodes.Stfld, "RouteGenerator", "route" + route + "StopOff")) { last = i; } }
            var test = last < 0 ? null : ins.Skip(last).FirstOrDefault(i => IsField(i, OpCodes.Ldfld, "RouteGenerator", "drivingTowardsHome"));
            if (test == null || test.Previous.OpCode != OpCodes.Ldarg_0) { throw new PatchException($"RouteGenerator.GetRoute{route}: gatherer dispatch not found."); }
            var il = method.Body.GetILProcessor();
            var self = test.Previous;
            var number = il.Create(OpCodes.Ldc_I4, route);
            var call = il.Create(OpCodes.Call, refs.Get("BigHardMode", "StopOffs"));
            il.InsertAfter(self, number);
            il.InsertAfter(number, call);
            il.InsertAfter(call, il.Create(OpCodes.Ldarg_0));
            return 1;
        }

        // The constant 10 directly before the operation op becomes a call of the rate hook.
        static int Rate(MethodDefinition method, OpCode op, MethodReference hook)
        {
            int n = 0;
            foreach (var ins in method.Body.Instructions)
            {
                if (IsI4(ins, 10) && ins.Next != null && ins.Next.OpCode == op) { ins.OpCode = OpCodes.Call; ins.Operand = hook; n++; }
            }
            return n;
        }

        // SpawnContinue.SpawnCrates: the per-level branches store the roll to num and meet at the
        // loop's "i = 0" (ldc.i4.0; stloc i; br head, the head "ldloc i; ldloc num; blt"). That
        // ldc.i4.0 becomes "ldloc num", followed by "call CrateCount; stloc num; ldc.i4.0", so the
        // branches that jump to it now run the hook first.
        static int CrateCount(ModuleDefinition module, ModReferences refs)
        {
            var method = FindMethod(module, "SpawnContinue", "SpawnCrates");
            var ins = method.Body.Instructions;
            var blt = ins.Where(i => i.OpCode == OpCodes.Blt || i.OpCode == OpCodes.Blt_S).ToList();
            if (blt.Count != 1) { throw new PatchException("SpawnContinue.SpawnCrates: expected one loop."); }
            int? num = LoadedLocal(blt[0].Previous);
            int? loop = LoadedLocal(blt[0].Previous.Previous);
            var init = ins.SingleOrDefault(i => IsI4(i, 0) && i.Next != null && StoredLocal(i.Next) == loop && loop != null
                && (i.Next.Next.OpCode == OpCodes.Br || i.Next.Next.OpCode == OpCodes.Br_S) && i.Next.Next.Operand == blt[0].Previous.Previous);
            if (num == null || init == null) { throw new PatchException("SpawnContinue.SpawnCrates: loop start not found."); }
            var count = method.Body.Variables[num.Value];
            var il = method.Body.GetILProcessor();
            init.OpCode = OpCodes.Ldloc;
            init.Operand = count;
            var call = il.Create(OpCodes.Call, refs.Get("BigHardMode", "CrateCount"));
            var store = il.Create(OpCodes.Stloc, count);
            il.InsertAfter(init, call);
            il.InsertAfter(call, store);
            il.InsertAfter(store, il.Create(OpCodes.Ldc_I4_0));
            return 1;
        }

        // BoxContents.SpawnContents: in front of "if (rndContents != 0)" (the method's first read of
        // rndContents, "ldarg.0; ldfld rndContents; brfalse"): "this.itemsInBox =
        // BigHardMode.CrateItems(this.itemsInBox, this)". The ldarg.0 the branches jump to stays
        // first and serves the store; a new ldarg.0 is put back before the ldfld.
        static int CrateItems(ModuleDefinition module, ModReferences refs)
        {
            var method = FindMethod(module, "BoxContents", "SpawnContents");
            var read = method.Body.Instructions.FirstOrDefault(i => IsField(i, OpCodes.Ldfld, "BoxContents", "rndContents"));
            var items = module.GetType("BoxContents").Fields.SingleOrDefault(f => f.Name == "itemsInBox");
            if (read == null || read.Previous.OpCode != OpCodes.Ldarg_0 || items == null) { throw new PatchException("BoxContents.SpawnContents: rndContents test not found."); }
            var il = method.Body.GetILProcessor();
            var self = read.Previous;
            var seq = new[]
            {
                il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, items), il.Create(OpCodes.Ldarg_0),
                il.Create(OpCodes.Call, refs.Get("BigHardMode", "CrateItems")), il.Create(OpCodes.Stfld, items), il.Create(OpCodes.Ldarg_0),
            };
            var after = self;
            foreach (var s in seq) { il.InsertAfter(after, s); after = s; }
            return 1;
        }

        // BoxContents.Start: Random.Range(0, 6) of rndContents -> BigHardMode.CrateGoods.
        static int CrateGoods(ModuleDefinition module, ModReferences refs)
        {
            return Swap(FindMethod(module, "BoxContents", "Start"), IntRange, refs.Get("BigHardMode", "CrateGoods"));
        }
    }
}
