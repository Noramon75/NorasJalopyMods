using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace NorasJalopyMods.Core
{
    // The patch sites of the mods, in groups that Patch calls in a fixed order (the order of the
    // edits can change the written DLL, so new groups are appended at the end of Patch).
    public static partial class GamePatcher
    {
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

        // Each site: "sub" (once "add") -> "ldc.i4 <category>; call NoWear.SubF/SubI/AddF". The
        // field stored right after the site gives the type (float or int).
        static int PatchNoWear(ModuleDefinition module, ModReferences refs)
        {
            var subF = refs.Get("NoWear", "SubF");
            var subI = refs.Get("NoWear", "SubI");
            var addF = refs.Get("NoWear", "AddF");
            var found = new List<KeyValuePair<Instruction, NoWearSite>>();
            foreach (var site in NoWearSites.All.Concat(NoWearSites.Added))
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

        // The notepad price line in DragRigidbody.Update: the two "label.text = <text with
        // pickup.buyValue>" (purchased: sell value and buy value in brackets; in a shop: buy value)
        // become "PriceInfo.Notepad(label, text, pickup)", which sets the text itself.
        static int PatchPriceInfo(ModuleDefinition module, MethodReference notepad)
        {
            var method = FindMethod(module, "DragRigidbody", "Update");
            var list = method.Body.Instructions.ToList();
            var il = method.Body.GetILProcessor();
            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].OpCode != OpCodes.Callvirt || !(list[i].Operand is MethodReference set) || set.DeclaringType.Name != "UILabel" || set.Name != "set_text") { continue; }
                for (int j = i - 1; j >= Math.Max(1, i - 6); j--)
                {
                    if (!IsField(list[j], OpCodes.Ldflda, "ObjectPickup", "buyValue")) { continue; }
                    var load = list[j - 1];
                    il.InsertBefore(list[i], load.Operand == null ? il.Create(load.OpCode) : il.Create(load.OpCode, (VariableDefinition)load.Operand));
                    list[i].OpCode = OpCodes.Call;
                    list[i].Operand = notepad;
                    count++;
                    break;
                }
            }
            return count;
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

            // Key actions of controls the game has several of or that need an object: the hook gets
            // the control (this) and picks the player's own instance.
            counts["ExtraButtons.WiperSpray"] = Prefix(module, "WindowWiperSprayLogic", "Update", refs.Get("ExtraButtons", "WiperSpray"));
            counts["ExtraButtons.DriverDoor"] = Prefix(module, "DoorLogic", "Update", refs.Get("ExtraButtons", "DriverDoor"));
            counts["ExtraButtons.DriverWindow"] = Prefix(module, "WindowLogic", "Update", refs.Get("ExtraButtons", "DriverWindow"));
            counts["ExtraButtons.GetOut"] = Prefix(module, "DoorExitLogic", "Update", refs.Get("ExtraButtons", "GetOut"));
            counts["ExtraButtons.InsertKey"] = Prefix(module, "IgnitionLogic", "Update", refs.Get("ExtraButtons", "InsertKeyPressed"));

            // Indicators: Indicators.Tick(this) in HazardsLogic.Update blinks one
            // side's lamps. Inserted after the loop above, so it goes in front of the hazard key's
            // prefix, whose branch skips to the original first instruction; the tick runs every frame.
            counts["ExtraButtons.Indicators"] = Prefix(module, "HazardsLogic", "Update", refs.Get("Indicators", "Tick"));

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

            // Cranking in IgnitionLogic.Update needs "isTriggered && isGlowing" (cursor on the key);
            // the isGlowing read right after the isTriggered check goes through IgnitionHovered.
            var hovered = refs.Get("ExtraButtons", "IgnitionHovered");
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
            // key's drop-off point, which always exists; GetChild goes through ExtraButtons.KeyChild,
            // which returns null while no key is inserted.
            int keyChild = 0;
            foreach (var ins in CoroutineMoveNext(module, "IgnitionLogic", "Trigger").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference gc && gc.DeclaringType.Name == "Transform" && gc.Name == "GetChild"
                    && IsI4(ins.Previous, 1) && ins.Previous.Previous.OpCode == OpCodes.Callvirt && ins.Previous.Previous.Operand is MethodReference gp && gp.Name == "get_parent")
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("ExtraButtons", "KeyChild");
                    keyChild++;
                }
            }
            counts["ExtraButtons.KeyChild"] = keyChild;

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

            // Drop item: besides assignedInputStrings[18]/[19] the game tests
            // Input.GetButtonDown("Drop"), an input manager button that stays on Q whatever is bound on
            // the key page. Every such call goes through ExtraButtons.DropButton, which ignores it
            // while Extra key bindings is on. "Pause" and other buttons stay as they are.
            var dropButton = refs.Get("ExtraButtons", "DropButton");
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

            // Travel book, Laika manual, passport, wallet: PickUpKeys.Press(this) in
            // DragRigidbody.Update sends the item in the car "PickUp" as a click on it does.
            counts["ExtraButtons.PickUps"] = Prefix(module, "DragRigidbody", "Update", refs.Get("PickUpKeys", "Press"));
        }

        static void PatchCleaningAndRepairs(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Sponge.Dirty: "cleanness = cleanness - 1"; the constant becomes Cleaning.SpongeCost().
            int sponge = 0;
            var dirty = FindMethod(module, "Sponge", "Dirty").Body.Instructions.ToList();
            for (int i = 1; i < dirty.Count - 2; i++)
            {
                if (IsField(dirty[i - 1], OpCodes.Ldfld, "Sponge", "cleanness") && dirty[i].OpCode == OpCodes.Ldc_I4_1 &&
                    dirty[i + 1].OpCode == OpCodes.Sub && IsField(dirty[i + 2], OpCodes.Stfld, "Sponge", "cleanness"))
                {
                    dirty[i].OpCode = OpCodes.Call;
                    dirty[i].Operand = refs.Get("Cleaning", "SpongeCost");
                    sponge++;
                }
            }
            counts["SpongeUnlimited"] = sponge;

            // Director.<Part>DirtDown: "alpha - 0.33" goes through Cleaning.Alpha.
            var alpha = refs.Get("Cleaning", "Alpha");
            int cleaner = 0;
            foreach (var m in module.GetType("Director").Methods.Where(m => m.HasBody && m.Name.EndsWith("DirtDown", StringComparison.Ordinal)))
            {
                var il = m.Body.GetILProcessor();
                var list = m.Body.Instructions.ToList();
                for (int i = 0; i < list.Count - 1; i++)
                {
                    if (list[i].OpCode == OpCodes.Ldc_R4 && (float)list[i].Operand == 0.33f && list[i + 1].OpCode == OpCodes.Sub)
                    {
                        il.InsertAfter(list[i + 1], il.Create(OpCodes.Call, alpha));
                        cleaner++;
                    }
                }
            }
            counts["SuperCleaner"] = cleaner;

            // RepairKit.SpannerRot: "spannerDamageLvl + used" (the used repair budget) -> RepairKits.Use.
            int kit = 0;
            var rot = FindMethod(module, "RepairKit", "SpannerRot").Body.Instructions.ToList();
            for (int i = 2; i < rot.Count - 1; i++)
            {
                if (IsField(rot[i - 2], OpCodes.Ldfld, "RepairKit", "spannerDamageLvl") && rot[i].OpCode == OpCodes.Add &&
                    IsField(rot[i + 1], OpCodes.Stfld, "RepairKit", "spannerDamageLvl"))
                {
                    rot[i].OpCode = OpCodes.Call;
                    rot[i].Operand = refs.Get("RepairKits", "Use");
                    kit++;
                }
            }
            counts["RepairKitUnlimited"] = kit;

            // RepairKit.TyreRepairKitRot: kit.Destroy() -> RepairKits.TyreKitDone(kit) (same stack).
            int tyreKit = 0;
            foreach (var ins in FindMethod(module, "RepairKit", "TyreRepairKitRot").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == "RepairKit" && m.Name == "Destroy")
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("RepairKits", "TyreKitDone");
                    tyreKit++;
                }
            }
            counts["TyreKitUnlimited"] = tyreKit;

            // EngineComponent.TyreRepairKitActions: tyrePopCondition = Random.Range(0, 0.5) -> RepairKits.PopCondition.
            counts["TyreKitAlwaysRepairs"] = Swap(FindMethod(module, "EngineComponent", "TyreRepairKitActions"),
                "System.Single UnityEngine.Random::Range(System.Single,System.Single)", refs.Get("RepairKits", "PopCondition"));
        }

        static void PatchWeatherAndDirt(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RouteGenerator.GetPrecipitation ends with this.GetRoute1() (the roll); Weather.Roll(this)
            // sets the thresholds first and then calls it. Operand-only change, same stack.
            int weather = 0;
            foreach (var ins in FindMethod(module, "RouteGenerator", "GetPrecipitation").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == "RouteGenerator" && m.Name == "GetRoute1")
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("Weather", "Roll");
                    weather++;
                }
            }
            counts["Weather"] = weather;
            counts["ViewDistance"] = Prefix(module, "RouteGenerator", "Start", refs.Get("ViewDistance", "Attach"));
            counts["ThirdPerson"] = Prefix(module, "RouteGenerator", "Start", refs.Get("ThirdPerson", "Attach"));
            // Inserted last, so it runs first: the code is compiled before the other mods start.
            counts["PreCompile"] = Prefix(module, "MainMenuBook", "Start", refs.Get("Stability", "Menu"));

            // SkiddingScript.Update: "skidMudSmoke/skidGrassSmoke.GetComponent<ParticleSystem>().Play()"
            // (dust on dirt roads, smoke on grass) -> Dust.Play(particleSystem).
            int dust = 0;
            foreach (var ins in FindMethod(module, "SkiddingScript", "Update").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference play && play.DeclaringType.Name == "ParticleSystem" && play.Name == "Play"
                    && !play.HasParameters && (IsField(ins.Previous.Previous, OpCodes.Ldfld, "SkiddingScript", "skidMudSmoke")
                    || IsField(ins.Previous.Previous, OpCodes.Ldfld, "SkiddingScript", "skidGrassSmoke")))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("Dust", "Play");
                    dust++;
                }
            }
            counts["NoDustClouds"] = dust;

            // CarLogic.Update: the dirt rates "c * deltaTime" stored into locals 1-4 (dirt road and
            // grass, body and wheels) go through Dirt.Rate. Rain washing uses other locals.
            var rate = refs.Get("Dirt", "Rate");
            var update = FindMethod(module, "CarLogic", "Update");
            var il = update.Body.GetILProcessor();
            var list = update.Body.Instructions.ToList();
            int rates = 0;
            for (int i = 0; i < list.Count - 3; i++)
            {
                if (list[i].OpCode == OpCodes.Ldc_R4 && list[i + 1].OpCode == OpCodes.Call && list[i + 1].Operand is MethodReference dt &&
                    dt.Name == "get_deltaTime" && list[i + 2].OpCode == OpCodes.Mul && StoredLocal(list[i + 3]) is int local && local >= 1 && local <= 4)
                {
                    il.InsertAfter(list[i + 2], il.Create(OpCodes.Call, rate));
                    rates++;
                }
            }
            counts["CarNeverDirty.Rate"] = rates;

            // Director.<Wheel>PuddleSplash/Glide only fade dirt up: "if (Dirt.Skip()) return;" in front.
            var skip = refs.Get("Dirt", "Skip");
            int puddles = 0;
            foreach (var m in module.GetType("Director").Methods.Where(m => m.HasBody &&
                (m.Name.EndsWith("PuddleSplash", StringComparison.Ordinal) || m.Name.EndsWith("PuddleGlide", StringComparison.Ordinal))))
            {
                if (m.ReturnType.MetadataType != MetadataType.Void || m.HasParameters) { throw new PatchException($"Director.{m.Name}: unexpected signature."); }
                var pil = m.Body.GetILProcessor();
                var first = m.Body.Instructions[0];
                pil.InsertBefore(first, pil.Create(OpCodes.Call, skip));
                pil.InsertBefore(first, pil.Create(OpCodes.Brfalse, first));
                pil.InsertBefore(first, pil.Create(OpCodes.Ret));
                puddles++;
            }
            counts["CarNeverDirty.Puddle"] = puddles;

            // Loading a save: every ES2.Load<float>("...dirt...") of the car's start coroutine and of
            // CarPerformance.LoadTyreComponents goes through Dirt.Level.
            var level = refs.Get("Dirt", "Level");
            int loads = 0;
            foreach (var m in new[] { CoroutineMoveNext(module, "CarLogic", "Start"), FindMethod(module, "CarPerformance", "LoadTyreComponents") })
            {
                var lil = m.Body.GetILProcessor();
                var ins = m.Body.Instructions.ToList();
                for (int i = 1; i < ins.Count; i++)
                {
                    if (ins[i].OpCode == OpCodes.Call && ins[i].Operand is GenericInstanceMethod g && g.ElementMethod.Name == "Load" &&
                        g.DeclaringType.Name == "ES2" && g.GenericArguments.Count == 1 && g.GenericArguments[0].MetadataType == MetadataType.Single &&
                        ins[i - 1].OpCode == OpCodes.Ldstr && ((string)ins[i - 1].Operand).IndexOf("dirt", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lil.InsertAfter(ins[i], lil.Create(OpCodes.Call, level));
                        loads++;
                    }
                }
            }
            counts["CarNeverDirty.Load"] = loads;
        }

        static void PatchBorderMoneyAndComfort(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarLogic.TrafficLightPenalty and PenaltyUp: "penaltyFare + 10" goes through Border.Penalty.
            var penalty = refs.Get("Border", "Penalty");
            int driving = 0;
            foreach (var name in new[] { "TrafficLightPenalty", "PenaltyUp" })
            {
                var m = FindMethod(module, "CarLogic", name);
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (ins.OpCode == OpCodes.Add && IsField(ins.Next, OpCodes.Stfld, "CarLogic", "penaltyFare"))
                    {
                        il.InsertAfter(ins, il.Create(OpCodes.Call, penalty));
                        driving++;
                    }
                }
            }
            counts["NoBorderFines.Driving"] = driving;
            counts["NoBorderFines.Goods"] = Prefix(module, "BorderLogic", "BannedGoodsSearch", refs.Get("Border", "Search"));

            // Boot and crate search: "good.supplyNumber != bannedNumber" with bannedNumber through
            // Border.BannedNumber. WineAchievementCheck (the smuggler achievement) is left as it is.
            var banned = refs.Get("Border", "BannedNumber");
            int compares = 0;
            foreach (var name in new[] { "PerformBootSearch", "PerformCrateSearch" })
            {
                var m = FindMethodByName(module, "BorderLogic", name);
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (IsField(ins, OpCodes.Ldfld, "BorderLogic", "bannedNumber") && ins.Next.OpCode == OpCodes.Bne_Un)
                    {
                        il.InsertAfter(ins, il.Create(OpCodes.Call, banned));
                        compares++;
                    }
                }
            }
            counts["NoIllegalGoods.Compare"] = compares;

            // The same searches: "item.isPurchased" (unpaid non-trade item = stolen) through
            // Border.Purchased.
            var purchased = refs.Get("Border", "Purchased");
            int stolen = 0;
            foreach (var name in new[] { "PerformBootSearch", "PerformCrateSearch" })
            {
                var m = FindMethodByName(module, "BorderLogic", name);
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (IsField(ins, OpCodes.Ldfld, "ObjectPickup", "isPurchased"))
                    {
                        il.InsertAfter(ins, il.Create(OpCodes.Call, purchased));
                        stolen++;
                    }
                }
            }
            counts["IgnoreStolenGoods"] = stolen;
            // mainMenu.SaveInventory: "this.SavingStolenGoods()" (the karma roll) -> Border.SavingStolenGoods(this).
            counts["NoKarma"] = ReplaceCall(FindMethod(module, "mainMenu", "SaveInventory"), "mainMenu", "SavingStolenGoods", refs.Get("Border", "SavingStolenGoods"));
            counts["NoIllegalGoods.Sign"] = ReplaceCall(CoroutineMoveNext(module, "BorderLogic", "Start"), "BorderLogic", "SpawnSignage", refs.Get("Border", "Signage"));

            // Wallet.ChangeMoneyPart2: "totalWealth + incomingFunds" -> Money.Add.
            int money = 0;
            foreach (var ins in FindMethod(module, "Wallet", "ChangeMoneyPart2").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Add && IsField(ins.Previous, OpCodes.Ldfld, "Wallet", "incomingFunds") && IsField(ins.Next, OpCodes.Stfld, "Wallet", "totalWealth"))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("Money", "Add");
                    money++;
                }
            }
            counts["InfiniteMoney"] = money;

            var repaired = refs.Get("Comfort", "Repaired");
            counts["RepairedPartsValue"] = ReplaceCall(FindMethod(module, "RepairKit", "SpannerRot"), "EngineComponent", "ReEnableFunctionality", repaired)
                + ReplaceCall(FindMethod(module, "RepairKit", "ToolRackSpannerRot"), "EngineComponent", "ReEnableFunctionality", repaired);
            counts["SilentAlarmClock"] = ReplaceCall(FindMethod(module, "AlarmClock", "Start"), "AlarmClock", "AlarmGo", refs.Get("Comfort", "Alarm"));
            counts["RemoveBackSeatBundle"] = Prefix(module, "CarLogic", "Update", refs.Get("Comfort", "Tick"));
            counts["MirrorPosition"] = Prefix(module, "MirrorLogic", "Start", refs.Get("Comfort", "Mirror"));

            // RepairKit.Action(target): prefix "RepairKits.Inspect(this, target)" (diagnostics).
            var action0 = FindMethodByName(module, "RepairKit", "Action");
            var first0 = action0.Body.Instructions[0];
            var il0 = action0.Body.GetILProcessor();
            il0.InsertBefore(first0, il0.Create(OpCodes.Ldarg_0));
            il0.InsertBefore(first0, il0.Create(OpCodes.Ldarg_1));
            il0.InsertBefore(first0, il0.Create(OpCodes.Call, refs.Get("RepairKits", "Inspect")));
            counts["RepairKits.Inspect"] = 1;

            // RepairKit.Action: the tyre repair kit refuses unless "tyre.isInEngine == 1"; the value
            // goes through RepairKits.InEngine.
            var inEngine = refs.Get("RepairKits", "InEngine");
            var action = FindMethodByName(module, "RepairKit", "Action");
            var ail = action.Body.GetILProcessor();
            int loose = 0;
            foreach (var ins in action.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "ObjectPickup", "isInEngine") && ins.Next.OpCode == OpCodes.Ldc_I4_1 && ins.Next.Next.OpCode == OpCodes.Bne_Un)
                {
                    ail.InsertAfter(ins, ail.Create(OpCodes.Call, inEngine));
                    loose++;
                }
            }
            counts["TyreKitAlwaysRepairs.Loose"] = loose;
        }

        static void PatchDriving(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // WheelScriptPC.FixedUpdate: after "this.TorqueControle()" -> SlopeAssist.After(this).
            var wheel = FindMethod(module, "WheelScriptPC", "FixedUpdate");
            var wil = wheel.Body.GetILProcessor();
            int slope = 0;
            foreach (var ins in wheel.Body.Instructions.ToList())
            {
                if ((ins.OpCode == OpCodes.Callvirt || ins.OpCode == OpCodes.Call) && ins.Operand is MethodReference m && m.DeclaringType.Name == "WheelScriptPC" && m.Name == "TorqueControle")
                {
                    var load = wil.Create(OpCodes.Ldarg_0);
                    wil.InsertAfter(ins, load);
                    wil.InsertAfter(load, wil.Create(OpCodes.Call, refs.Get("SlopeAssist", "After")));
                    slope++;
                }
            }
            counts["SlopeAssist"] = slope;

            // High acceleration also when pushing the car by hand: prefix SlopeAssist.PushPower(this)
            // in DragRigidbody.Start raises the force of a push (pushPower; the scene data sets it to
            // 2,000,000, over the constructor's 500).
            counts["HighAcceleration.Push"] = Prefix(module, "DragRigidbody", "Start", refs.Get("SlopeAssist", "PushPower"));

            // CarControleScript.CalculateOdometer: "totalDistance + step" -> Odometer.Add (same stack).
            var calc = FindMethod(module, "CarControleScript", "CalculateOdometer");
            int add = 0;
            foreach (var ins in calc.Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Add && IsField(ins.Next, OpCodes.Stfld, "CarControleScript", "totalDistance"))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("Odometer", "Add");
                    add++;
                }
            }
            counts["OdometerFix"] = add;

            // The 32 units per odometer km: "total / 32" in CarLogic.UpdateOdometer and SetOdometer
            // (ldc.i4.s 32; conv.r4) and "total + 32" in CarControleScript.CalculateOdometer and the
            // OdometerGo coroutine (ldc.r4 32); each goes through Odometer.Divisor.
            var divisor = refs.Get("Odometer", "Divisor");
            int map = 0;
            foreach (var m in new[] { FindMethodByName(module, "CarLogic", "UpdateOdometer"), FindMethodByName(module, "CarLogic", "SetOdometer"), calc,
                CoroutineMoveNext(module, "CarControleScript", "OdometerGo") })
            {
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (IsR4(ins, 32f)) { il.InsertAfter(ins, il.Create(OpCodes.Call, divisor)); map++; }
                    else if (IsI4(ins, 32) && ins.Next.OpCode == OpCodes.Conv_R4) { il.InsertAfter(ins.Next, il.Create(OpCodes.Call, divisor)); map++; }
                }
            }
            counts["OdometerMapKm"] = map;
        }

        // Laika catalogue postfixes and border automation prefixes.
        static void PatchLaikaAndBorderAuto(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["Laika.SelectExtras"] = Postfix(module, "EngineComponentsCataloguePage", "SelectExtras", refs.Get("Laika", "AfterSelectExtras"));
            counts["Laika.SelectPaintDecals"] = Postfix(module, "EngineComponentsCataloguePage", "SelectPaintDecals", refs.Get("Laika", "AfterSelectPaintDecals"));
            counts["Laika.ExtrasGo"] = Postfix(module, "EngineComponentsCataloguePage", "ExtrasGo", refs.Get("Laika", "AfterExtrasGo"));
            counts["Laika.PaintDecalsGo"] = Postfix(module, "EngineComponentsCataloguePage", "PaintDecalsGo", refs.Get("Laika", "AfterPaintDecalsGo"));
            // ComponentGo(int) takes the category; the prefix passes only the page (ldarg.0).
            var componentGo = FindMethodByName(module, "EngineComponentsCataloguePage", "ComponentGo");
            var cil = componentGo.Body.GetILProcessor();
            var cfirst = componentGo.Body.Instructions[0];
            cil.InsertBefore(cfirst, cil.Create(OpCodes.Ldarg_0));
            cil.InsertBefore(cfirst, cil.Create(OpCodes.Call, refs.Get("Laika", "BeforeComponentGo")));
            counts["Laika.ComponentGo"] = 1;
            counts["BorderAuto.Tick"] = Prefix(module, "BorderLogic", "Update", refs.Get("BorderAuto", "Tick"));
            counts["BorderAuto.EnsureRoute"] = Prefix(module, "BorderLogic", "OpenGate", refs.Get("BorderAuto", "EnsureRoute"));
            counts["BorderAuto.Approach"] = Prefix(module, "CarLogic", "Update", refs.Get("BorderAuto", "Approach"));
        }

        static void PatchRepairsAndLoot(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RepairKit.Action: the tyre repair kit refuses "condition >= 1.0"; the limit goes through
            // RepairKits.TyreLimit.
            var action = FindMethodByName(module, "RepairKit", "Action");
            var ail = action.Body.GetILProcessor();
            int limit = 0;
            foreach (var ins in action.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "EngineComponent", "condition") && IsR4(ins.Next, 1f) && IsBge(ins.Next.Next))
                {
                    ail.InsertAfter(ins.Next, ail.Create(OpCodes.Call, refs.Get("RepairKits", "TyreLimit")));
                    limit++;
                }
            }
            counts["TyreKitAlwaysRepairs.Limit"] = limit;

            // EngineComponent.TyreRepairKitActions: "condition = 1.0" -> RepairKits.TyreRepaired(1.0, this).
            var tyreActions = FindMethod(module, "EngineComponent", "TyreRepairKitActions");
            var til = tyreActions.Body.GetILProcessor();
            int repaired = 0;
            foreach (var ins in tyreActions.Body.Instructions.ToList())
            {
                if (IsR4(ins, 1f) && IsField(ins.Next, OpCodes.Stfld, "EngineComponent", "condition"))
                {
                    var load = til.Create(OpCodes.Ldarg_0);
                    til.InsertAfter(ins, load);
                    til.InsertAfter(load, til.Create(OpCodes.Call, refs.Get("RepairKits", "TyreRepaired")));
                    repaired++;
                }
            }
            counts["TyreKitAlwaysRepairs.Repaired"] = repaired;

            // RepairKit.SpannerRot: "if (missing > 1.0) missing = 1.0"; the compared 1.0 goes through
            // RepairKits.RepairCap (infinity = no cap).
            var rot = FindMethod(module, "RepairKit", "SpannerRot");
            var ril = rot.Body.GetILProcessor();
            int cap = 0;
            foreach (var ins in rot.Body.Instructions.ToList())
            {
                if (IsLdloc(ins, 2) && IsR4(ins.Next, 1f) && IsBle(ins.Next.Next))
                {
                    ril.InsertAfter(ins.Next, ril.Create(OpCodes.Call, refs.Get("RepairKits", "RepairCap")));
                    cap++;
                }
            }
            counts["SuperRepairKit"] = cap;

            // RepairKit.ToolRackSpannerRot: "limit = durability * spannerDamageLvl" (the rack's level
            // through RepairKits.RackLevel) and "condition + 1.0" (the step through RepairKits.RepairCap).
            var rack = FindMethod(module, "RepairKit", "ToolRackSpannerRot");
            var kil = rack.Body.GetILProcessor();
            int rackLevel = 0, rackStep = 0;
            foreach (var ins in rack.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "RepairKit", "spannerDamageLvl") && ins.Next.OpCode == OpCodes.Mul)
                {
                    kil.InsertAfter(ins, kil.Create(OpCodes.Call, refs.Get("RepairKits", "RackLevel")));
                    rackLevel++;
                }
                else if (IsField(ins, OpCodes.Ldfld, "EngineComponent", "condition") && IsR4(ins.Next, 1f) && ins.Next.Next.OpCode == OpCodes.Add)
                {
                    kil.InsertAfter(ins.Next, kil.Create(OpCodes.Call, refs.Get("RepairKits", "RepairCap")));
                    rackStep++;
                }
            }
            counts["SuperRepairKit.RackLevel"] = rackLevel;
            counts["SuperRepairKit.RackStep"] = rackStep;

            // Motel: roomNumber = Random.Range(0, roomKey.Length) in the start coroutine, and the
            // fallback Random.Range(0, roomBeds.Length) in WakeUpInTown -> Motel.Room.
            var room = refs.Get("Motel", "Room");
            int rooms = 0;
            foreach (var ins in CoroutineMoveNext(module, "MotelLogic", "Start").Body.Instructions)
            {
                if (IsCall(ins, IntRange) && IsField(ins.Next, OpCodes.Stfld, "MotelLogic", "roomNumber")) { ins.Operand = room; rooms++; }
            }
            foreach (var ins in FindMethod(module, "MotelLogic", "WakeUpInTown").Body.Instructions)
            {
                if (IsCall(ins, IntRange) && ins.Previous.Previous != null && IsField(ins.Previous.Previous, OpCodes.Ldfld, "MotelLogic", "roomBeds")) { ins.Operand = room; rooms++; }
            }
            counts["MotelRoom1A"] = rooms;

            // MotelLogic.SetGuests: Random.Range(0, 100) per door -> Motel.GuestRoll.
            int guests = 0;
            foreach (var ins in FindMethod(module, "MotelLogic", "SetGuests").Body.Instructions)
            {
                if (IsCall(ins, IntRange) && IsI4(ins.Previous, 100) && IsI4(ins.Previous.Previous, 0)) { ins.Operand = refs.Get("Motel", "GuestRoll"); guests++; }
            }
            counts["MotelGuestMoney"] = guests;

            // "???" (MotelNeighbours): prefix MotelNeighbours.BeforeKnock(this) in doorKnocking.Trigger.
            counts["MotelNeighbours"] = Prefix(module, "doorKnocking", "Trigger", refs.Get("MotelNeighbours", "BeforeKnock"));

            // ScrapYard.SpawnJunk: the part count Random.Range(2, 4) -> Loot.ScrapCount(2, 4, this).
            var junk = FindMethod(module, "ScrapYard", "SpawnJunk");
            var jil = junk.Body.GetILProcessor();
            int scrap = 0;
            foreach (var ins in junk.Body.Instructions.ToList())
            {
                if (IsCall(ins, IntRange) && IsI4(ins.Previous, 4) && IsI4(ins.Previous.Previous, 2))
                {
                    jil.InsertBefore(ins, jil.Create(OpCodes.Ldarg_0));
                    ins.Operand = refs.Get("Loot", "ScrapCount");
                    scrap++;
                }
            }
            counts["ScrapyardParts"] = scrap;

            // ScrapYard.DefineLockSystem: the broken-part roll Random.Range(0, 8) -> Loot.GateLock(0, 8, this).
            var lockSystem = FindMethod(module, "ScrapYard", "DefineLockSystem");
            var lil = lockSystem.Body.GetILProcessor();
            int gate = 0;
            foreach (var ins in lockSystem.Body.Instructions.ToList())
            {
                if (IsCall(ins, IntRange) && IsI4(ins.Previous, 8) && IsI4(ins.Previous.Previous, 0))
                {
                    lil.InsertBefore(ins, lil.Create(OpCodes.Ldarg_0));
                    ins.Operand = refs.Get("Loot", "GateLock");
                    gate++;
                }
            }
            counts["ScrapyardGate"] = gate;

            // abandonCar.Spawn<Part>: the roll Random.Range(0, 101) -> Loot.WreckRoll (spawned above 75).
            int wreck = 0;
            foreach (string part in new[] { "SpawnEngine", "SpawnAirFilter", "SpawnCarburettor", "SpawnIgnitionCoil", "SpawnFuelTank", "SpawnBattery", "SpawnWaterTank" })
            {
                foreach (var ins in FindMethod(module, "abandonCar", part).Body.Instructions)
                {
                    if (IsCall(ins, IntRange) && IsI4(ins.Previous, 101) && IsI4(ins.Previous.Previous, 0)) { ins.Operand = refs.Get("Loot", "WreckRoll"); wreck++; }
                }
            }
            counts["WreckParts.Roll"] = wreck;

            // abandonCar.SpawnTyre: the first compare "roll <= 25" reads the roll from local 1; after
            // that load "call Loot.WreckTyres; dup; stloc.1" so every later compare sees the result.
            var tyres = FindMethod(module, "abandonCar", "SpawnTyre");
            var wil = tyres.Body.GetILProcessor();
            int tyreRolls = 0;
            foreach (var ins in tyres.Body.Instructions.ToList())
            {
                if (IsLdloc(ins, 1) && IsI4(ins.Next, 25) && IsBle(ins.Next.Next))
                {
                    var call = wil.Create(OpCodes.Call, refs.Get("Loot", "WreckTyres"));
                    var dup = wil.Create(OpCodes.Dup);
                    wil.InsertAfter(ins, call);
                    wil.InsertAfter(call, dup);
                    wil.InsertAfter(dup, wil.Create(OpCodes.Stloc_1));
                    tyreRolls++;
                }
            }
            counts["WreckParts.Tyres"] = tyreRolls;
            counts["WreckBootFix"] = PatchBootLength(FindMethod(module, "abandonCar", "SpawnBoot"), refs.Get("Loot", "BootLength"));
        }

        static void PatchShops(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.Spawn{OnRoad,Wet,OffRoad}Tyres: prefix Shops.Tyres(this, kind), and the first
            // Random.Range (the tyre count, before the loop) becomes Shops.TyreCount.
            var kinds = new[] { "SpawnOnRoadTyres", "SpawnWetTyres", "SpawnOffRoadTyres" };
            int prefixes = 0, ranges = 0;
            for (int kind = 0; kind < kinds.Length; kind++)
            {
                var spawn = FindMethod(module, "Store", kinds[kind]);
                var il = spawn.Body.GetILProcessor();
                var first = spawn.Body.Instructions[0];
                var range = spawn.Body.Instructions.FirstOrDefault(i => IsCall(i, IntRange)) ?? throw new PatchException($"Store.{kinds[kind]}: no Random.Range.");
                range.Operand = refs.Get("Shops", "TyreCount");
                ranges++;
                il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(first, il.Create(OpCodes.Ldc_I4, kind));
                il.InsertBefore(first, il.Create(OpCodes.Call, refs.Get("Shops", "Tyres")));
                prefixes++;
            }
            counts["FourTyresPerKind.Prefix"] = prefixes;
            counts["FourTyresPerKind.Count"] = ranges;

            // Every read of ObjectPickup.sellValue in Shop, in DragRigidbody (notepad), and in the
            // Director's sold-goods log goes through Shops.SellValue(pickup): "ldfld sellValue" becomes
            // "call Shops.SellValue", the stack (an ObjectPickup in, a float out) stays the same.
            var sell = refs.Get("Shops", "SellValue");
            counts["ShopsBuyEverything.Shop"] = SwapFloatField(module, "Shop", "ObjectPickup", "sellValue", sell, null);
            counts["ShopsBuyEverything.Notepad"] = SwapFloatField(module, "DragRigidbody", "ObjectPickup", "sellValue", sell, null);
            counts["ShopsBuyEverything.Director"] = SwapFloatField(module, "Director", "ObjectPickup", "sellValue", sell, null);
            // Store.SpawnSupplies hangs the "(X)" card (saleSigns[0], BannedCard) on the good without
            // stock; postfix Shops.AfterSupplies(this) hides it.
            counts["ShopsBuyEverything.BannedCard"] = Postfix(module, "Store", "SpawnSupplies", refs.Get("Shops", "AfterSupplies"));
        }

        // CarLogic.DrivingGo (handbrake lever and key both end in it): prefix CarAutomation.DrivingGo(this).
        // PaintCan.Update: "call PaintCar.Apply(this)" right after the only "stfld ammo", which is
        // reached only on frames that paint; the game's own colour writes come before it.
        static void PatchCarAutomation(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["CloseOnDrivingOff"] = Prefix(module, "CarLogic", "DrivingGo", refs.Get("CarAutomation", "DrivingGo"));
            // SeatLogic.Trigger (click on the driver's seat): postfix InsertKey.Seated(this).
            counts["InsertKey"] = Postfix(module, "SeatLogic", "Trigger", refs.Get("InsertKey", "Seated"));
            // IgnitionLogic.Update: prefix AutoIgnition.Tick(this) (Automatic ignition); it goes in
            // front of the Extra key bindings prefixes. Holding and releasing go through the
            // ignition hooks of Extra key bindings (ExtraButtons.IgnitionHeld/Released/Hovered).
            counts["AutoIgnition"] = Prefix(module, "IgnitionLogic", "Update", refs.Get("AutoIgnition", "Tick"));
            // The same method starts the coroutine "DropAllItems" by name (ldstr, callvirt
            // StartCoroutine(string)); the call becomes KeepItems.Start(this, name), same stack.
            counts["KeepItemsInCar"] = ReplaceDropAllItems(FindMethod(module, "SeatLogic", "Trigger"), refs.Get("KeepItems", "Start"));
            // Every read of ObjectPickup.rigidMass that goes into a weight sum becomes
            // Weightless.Weight(pickup) (same stack: an ObjectPickup in, a float out); the reads that
            // set Rigidbody.mass (DragRigidbody, Shop) keep the item's physics mass.
            var weight = refs.Get("Weightless", "Weight");
            counts["WeightlessItems.Load"] = SwapFloatField(module, "mainMenu", "ObjectPickup", "rigidMass", weight, SetsMass);
            counts["WeightlessItems.Inventory"] = SwapFloatField(module, "InventoryLogic", "ObjectPickup", "rigidMass", weight, SetsMass);
            counts["WeightlessItems.Pickup"] = SwapFloatField(module, "ObjectPickup", "ObjectPickup", "rigidMass", weight, SetsMass);
            counts["WeightlessItems.Manual"] = SwapFloatField(module, "ManualStorage", "ObjectPickup", "rigidMass", weight, SetsMass);
            var update = FindMethod(module, "PaintCan", "Update");
            var il = update.Body.GetILProcessor();
            int n = 0;
            foreach (var ins in update.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Stfld, "PaintCan", "ammo"))
                {
                    var load = il.Create(OpCodes.Ldarg_0);
                    il.InsertAfter(ins, load);
                    il.InsertAfter(load, il.Create(OpCodes.Call, refs.Get("PaintCar", "Apply")));
                    n++;
                }
            }
            counts["PaintWholeCar"] = n;
            // Basket collects: prefix BasketCollect.BeforePickUp(this) in ObjectPickup.PickUp (the
            // coroutine method the click sends "PickUp" to; the prefix runs when it is called) and
            // BasketCollect.Tick(this) in DragRigidbody.Update, which places the item after the pick-up.
            counts["BasketCollects.PickUp"] = Prefix(module, "ObjectPickup", "PickUp", refs.Get("BasketCollect", "BeforePickUp"));
            counts["BasketCollects.Tick"] = Prefix(module, "DragRigidbody", "Update", refs.Get("BasketCollect", "Tick"));
        }

        // Extra key bindings pages on the game's key binding page, title menu (MainMenuBook) and pause
        // menu (mainMenu): postfix on the open methods, prefix on SaveKeyBindings (Accept) and
        // ResetKeyBindingsToPrevSetting (Back), "if (KeyMenu.Reset*(this)) return;" in front of
        // ResetKeyInputToDefault (Reset to default on the mod's pages resets only the mod's keys).
        static void PatchKeyMenu(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["KeyMenu.Opened"] = Postfix(module, "MainMenuBook", "OpenOptionsKeyInput", refs.Get("KeyMenu", "OpenedTitle"))
                + Postfix(module, "mainMenu", "OpenOptionsSetKeyBindings", refs.Get("KeyMenu", "OpenedPause"));
            counts["KeyMenu.Save"] = Prefix(module, "MainMenuBook", "SaveKeyBindings", refs.Get("KeyMenu", "SaveTitle"))
                + Prefix(module, "mainMenu", "SaveKeyBindings", refs.Get("KeyMenu", "SavePause"));
            counts["KeyMenu.Discard"] = Prefix(module, "MainMenuBook", "ResetKeyBindingsToPrevSetting", refs.Get("KeyMenu", "DiscardTitle"))
                + Prefix(module, "mainMenu", "ResetKeyBindingsToPrevSetting", refs.Get("KeyMenu", "DiscardPause"));
            counts["KeyMenu.Reset"] = SkipPrefix(module, "MainMenuBook", "ResetKeyInputToDefault", refs.Get("KeyMenu", "ResetTitle"))
                + SkipPrefix(module, "mainMenu", "ResetKeyInputToDefault", refs.Get("KeyMenu", "ResetPause"));
        }

        // abandonCar.SpawnBoot: "bootSpawns.Length" (ldfld bootSpawns; ldlen; conv.i4, or a
        // get_Length call) directly before a "ble" goes through Loot.BootLength (int in, int out);
        // the one compare the game already writes as "blt" is left alone.
        static int PatchBootLength(MethodDefinition method, MethodReference hook)
        {
            int n = 0;
            var il = method.Body.GetILProcessor();
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (!IsField(ins, OpCodes.Ldfld, "abandonCar", "bootSpawns")) { continue; }
                Instruction last = ins.Next;
                if (last == null) { continue; }
                if (last.OpCode == OpCodes.Ldlen && last.Next != null && last.Next.OpCode == OpCodes.Conv_I4) { last = last.Next; }
                else if (!((last.OpCode == OpCodes.Call || last.OpCode == OpCodes.Callvirt) && last.Operand is MethodReference m && m.Name.Equals("get_Length", StringComparison.OrdinalIgnoreCase))) { continue; }
                var branch = last.Next;
                if (branch == null || (branch.OpCode != OpCodes.Ble && branch.OpCode != OpCodes.Ble_S)) { continue; }
                il.InsertAfter(last, il.Create(OpCodes.Call, hook));
                n++;
            }
            return n;
        }

        // A read of ObjectPickup.rigidMass that sets Rigidbody.mass (it keeps the physics mass).
        static bool SetsMass(Instruction ins) =>
            ins.Next != null && (ins.Next.OpCode == OpCodes.Callvirt || ins.Next.OpCode == OpCodes.Call)
            && ins.Next.Operand is MethodReference next && next.Name == "set_mass";

        static int ReplaceDropAllItems(MethodDefinition method, MethodReference hook)
        {
            int n = 0;
            var code = method.Body.Instructions;
            for (int i = 1; i < code.Count; i++)
            {
                var ins = code[i];
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.Name == "StartCoroutine" && m.Parameters.Count == 1
                    && m.Parameters[0].ParameterType.FullName == "System.String"
                    && code.Skip(Math.Max(0, i - 3)).Take(3).Any(x => x.OpCode == OpCodes.Ldstr && (string)x.Operand == "DropAllItems"))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = hook;
                    n++;
                }
            }
            return n;
        }
    }
}
