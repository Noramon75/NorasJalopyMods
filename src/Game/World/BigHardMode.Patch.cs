using System;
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
            ["HardMode.GoodsFine"] = 5,
            ["HardMode.Newspaper"] = 1,
            ["HardMode.FineFunds"] = 2,
            ["HardMode.CheckoutFunds"] = 1,
            ["HardMode.RouteLength"] = 4,
            ["HardMode.StopOffs"] = 3,
            ["HardMode.Notepad"] = 1,
            ["HardMode.NotepadLevel"] = 106,
            ["HardMode.ReturnHome"] = 1,
            ["HardMode.Restart"] = 1,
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
            // PenaltyUp) becomes "call BigHardMode.FinePerOffence()" (same stack: one int pushed).
            var offence = refs.Get("BigHardMode", "FinePerOffence");
            counts["HardMode.FinePerOffence"] = Rate(FindMethod(module, "CarLogic", "TrafficLightPenalty"), OpCodes.Add, offence)
                + Rate(FindMethod(module, "CarLogic", "PenaltyUp"), OpCodes.Add, offence);
            // "goods * 10" (BorderLogic.FinePaid and the four dialogue coroutines) becomes
            // "BigHardMode.GoodsFine(goods, post)".
            var good = refs.Get("BigHardMode", "GoodsFine");
            int goods = GoodsFine(FindMethod(module, "BorderLogic", "FinePaid"), good);
            foreach (string coroutine in new[] { "BannedGoodsFound", "StolenGoodsFound", "StolenAndBannedGoodsFound", "DrivingFine" })
            {
                goods += GoodsFine(CoroutineMoveNext(module, "BorderLogic", coroutine), good);
            }
            counts["HardMode.GoodsFine"] = goods;
            // Prefix BigHardMode.AttachNewspaper(this) in Newspaper.Start (the coroutine starter): the
            // motel newspaper's reader.
            counts["HardMode.Newspaper"] = Prefix(module, "Newspaper", "Start", refs.Get("BigHardMode", "AttachNewspaper"));
            // BorderLogic.FinePaid: the wallet in "if (fine > wallet.totalWealth)" of the goods and the
            // driving fine (the ldfld totalWealth that a conditional branch follows; the reads of the
            // subtraction after it stay) goes through BigHardMode.FineFunds (int in, int out).
            counts["HardMode.FineFunds"] = FineTests(FindMethod(module, "BorderLogic", "FinePaid"), refs.Get("BigHardMode", "FineFunds"));
            counts["HardMode.CheckoutFunds"] = CheckoutTest(module, refs);

            // RouteGenerator.RouteDistances: the four Random.Range(min, max) of the route lengths ->
            // BigHardMode.RouteLength (same arguments and result).
            counts["HardMode.RouteLength"] = Swap(FindMethod(module, "RouteGenerator", "RouteDistances"), IntRange, refs.Get("BigHardMode", "RouteLength"));
            counts["HardMode.StopOffs"] = StopOffs(module, refs, 1) + StopOffs(module, refs, 2) + StopOffs(module, refs, 3);
            counts["HardMode.Notepad"] = NotepadDurability(module, refs);
            counts["HardMode.NotepadLevel"] = NotepadLevels(module, refs);
            // Prefix "if (BigHardMode.ReturnHome(this)) return;" in mainMenu.OpenReturnHome, the click on
            // the pause menu's "Return home": Hard+ refuses it.
            counts["HardMode.ReturnHome"] = SkipPrefix(module, "mainMenu", "OpenReturnHome", refs.Get("BigHardMode", "ReturnHome"));
            // The same prefix in mainMenu.RestartDemo, the travel book's restart, which also ends at
            // home (ReloadLevel1 -> SaveAndReturnHome).
            counts["HardMode.Restart"] = SkipPrefix(module, "mainMenu", "RestartDemo", refs.Get("BigHardMode", "ReturnHome"));
        }

        // DragRigidbody.SetEngineCompUI1: the right-hand label of the notepad's price line
        // ("<ui_pickup_21> : condition/durability", the one set_text after that ldstr) is set through
        // BigHardMode.NotepadDurability(UILabel, string) instead of UILabel.set_text, same stack.
        static int NotepadDurability(ModuleDefinition module, ModReferences refs)
        {
            var method = FindMethod(module, "DragRigidbody", "SetEngineCompUI1");
            var list = method.Body.Instructions.ToList();
            Func<Instruction, bool> isSet = ins => ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == "UILabel" && m.Name == "set_text";
            var sites = new List<Instruction>();
            for (int i = 0; i < list.Count; i++)
            {
                if (!isSet(list[i])) { continue; }
                for (int j = i - 1; j >= 0 && !isSet(list[j]); j--)
                {
                    if (list[j].OpCode == OpCodes.Ldstr && list[j].Operand is string text && text == "ui_pickup_21") { sites.Add(list[i]); break; }
                }
            }
            foreach (var site in sites)
            {
                site.OpCode = OpCodes.Call;
                site.Operand = refs.Get("BigHardMode", "NotepadDurability");
            }
            return sites.Count;
        }

        // DragRigidbody.SetEngineCompUI1 to 5: every label text built with one of these keys (litres of
        // fuel and water, the oil mixes, the charge) is set through BigHardMode.NotepadLevel(UILabel,
        // string) instead of UILabel.set_text, same stack. The litres of a loose tank have a key of their
        // own from the second line on (ui_pickup_52 for 24). The capacities (ui_pickup_23, 41, and 51) stay.
        static readonly string[] LevelKeys =
            { "ui_pickup_22", "ui_pickup_24", "ui_pickup_25", "ui_pickup_26", "ui_pickup_27", "ui_pickup_28", "ui_pickup_42", "ui_pickup_43", "ui_pickup_48", "ui_pickup_50", "ui_pickup_52" };

        static int NotepadLevels(ModuleDefinition module, ModReferences refs)
        {
            int sites = 0;
            for (int column = 1; column <= 5; column++)
            {
                bool level = false;
                foreach (var ins in FindMethod(module, "DragRigidbody", "SetEngineCompUI" + column).Body.Instructions)
                {
                    if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string key && key.StartsWith("ui_pickup_", StringComparison.Ordinal)) { level = LevelKeys.Contains(key); }
                    if (ins.OpCode != OpCodes.Callvirt || !(ins.Operand is MethodReference m) || m.DeclaringType.Name != "UILabel" || m.Name != "set_text") { continue; }
                    if (level) { ins.OpCode = OpCodes.Call; ins.Operand = refs.Get("BigHardMode", "NotepadLevel"); sites++; }
                    level = false;
                }
            }
            return sites;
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

        // The Shop.Trigger coroutine, the wallet handed over at the counter: in
        // "if (!((float)wallet.totalWealth < this.totalPrice))" the wallet as a float (the game's
        // conv.r4, or EcoMoneyCents.Funds, which Money with cents puts there) is followed by
        // "ldarg.0; ldfld $self; ldfld Shop.totalPrice". After it come "ldarg.0; ldfld $self; call
        // BigHardMode.CheckoutFunds(float, Shop)", which returns the float the test compares.
        static int CheckoutTest(ModuleDefinition module, ModReferences refs)
        {
            var method = CoroutineMoveNext(module, "Shop", "Trigger");
            var hook = refs.Get("BigHardMode", "CheckoutFunds");
            var il = method.Body.GetILProcessor();
            var sites = method.Body.Instructions.Where(i => IsField(i, OpCodes.Ldfld, "Wallet", "totalWealth") && i.Next != null
                && (i.Next.OpCode == OpCodes.Conv_R4 || (i.Next.OpCode == OpCodes.Call && i.Next.Operand is MethodReference m && m.DeclaringType.Name == "EcoMoneyCents" && m.Name == "Funds"))
                && i.Next.Next != null && i.Next.Next.OpCode == OpCodes.Ldarg_0
                && i.Next.Next.Next != null && i.Next.Next.Next.OpCode == OpCodes.Ldfld && i.Next.Next.Next.Operand is FieldReference self && self.FieldType.Name == "Shop"
                && i.Next.Next.Next.Next != null && IsField(i.Next.Next.Next.Next, OpCodes.Ldfld, "Shop", "totalPrice")).ToList();
            foreach (var read in sites)
            {
                var self = (FieldReference)read.Next.Next.Next.Operand;
                var seq = new[] { il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, self), il.Create(OpCodes.Call, hook) };
                var after = read.Next;
                foreach (var s in seq) { il.InsertAfter(after, s); after = s; }
            }
            return sites.Count;
        }

        // Every read of Wallet.totalWealth directly followed by a conditional branch gets the hook
        // after it.
        static int FineTests(MethodDefinition method, MethodReference hook)
        {
            var il = method.Body.GetILProcessor();
            var reads = method.Body.Instructions.Where(i => IsField(i, OpCodes.Ldfld, "Wallet", "totalWealth") && i.Next != null && i.Next.OpCode.FlowControl == FlowControl.Cond_Branch).ToList();
            foreach (var read in reads) { il.InsertAfter(read, il.Create(OpCodes.Call, hook)); }
            return reads.Count;
        }

        // The constant 10 directly before the operation op becomes a call of the rate hook.
        // "ldc.i4 10; mul" -> "<post>; call hook(int, BorderLogic)": the post is "this" in a
        // BorderLogic method, and in a coroutine's MoveNext its field that holds the BorderLogic.
        static int GoodsFine(MethodDefinition method, MethodReference hook)
        {
            FieldReference self = null;
            if (method.DeclaringType.Name != "BorderLogic")
            {
                self = method.DeclaringType.Fields.SingleOrDefault(f => f.FieldType.Name == "BorderLogic");
                if (self == null) { throw new PatchException($"{method.DeclaringType.FullName}: no BorderLogic field."); }
            }
            var il = method.Body.GetILProcessor();
            int n = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (!IsI4(ins, 10) || ins.Next == null || ins.Next.OpCode != OpCodes.Mul) { continue; }
                var mul = ins.Next;
                ins.OpCode = OpCodes.Ldarg_0;
                ins.Operand = null;
                if (self != null) { il.InsertAfter(ins, il.Create(OpCodes.Ldfld, self)); }
                mul.OpCode = OpCodes.Call;
                mul.Operand = hook;
                n++;
            }
            return n;
        }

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
