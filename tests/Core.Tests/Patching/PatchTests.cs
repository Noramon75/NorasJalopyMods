using System.IO;
using System.Linq;
using Mono.Cecil;

namespace NorasJalopyMods.Core.Tests
{
    // Integration with the original game DLL (local copy, skipped without it).
    public class PatchTests
    {
        [Fact]
        public void Patch_gives_the_known_hash_and_is_deterministic()
        {
            byte[] original = TestData.RequireOriginal();
            byte[] first = GamePatcher.Patch(original, TestData.ModAssembly);
            byte[] second = GamePatcher.Patch(original, TestData.ModAssembly);
            Assert.Equal(Hashes.Sha256(first), Hashes.Sha256(second));
            Assert.Equal(PatchInfo.PatchedHash, Hashes.Sha256(first));
        }

        [Fact]
        public void Patched_dll_references_the_mod_assembly_and_not_itself()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var names = asm.MainModule.AssemblyReferences.Select(r => r.Name).ToList();
            Assert.Contains(PatchInfo.ModAssemblyName, names);
            Assert.DoesNotContain(asm.Name.Name, names);
            var modRef = asm.MainModule.AssemblyReferences.Single(r => r.Name == PatchInfo.ModAssemblyName);
            Assert.Equal("2.0.0.0", modRef.Version.ToString());
        }

        [Fact]
        public void Every_hook_resolves_to_a_method_of_the_mod_assembly()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(TestData.ModAssembly));
            resolver.AddSearchDirectory(TestData.GameManaged);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched), new ReaderParameters { AssemblyResolver = resolver });
            var hooks = asm.MainModule.GetMemberReferences().OfType<MethodReference>()
                .Where(m => m.DeclaringType.Scope.Name == PatchInfo.ModAssemblyName).ToList();
            var expected = new[]
            {
                "AICarSpawn.Spawn", "AutoDialogLog.Line", "AutoStoryVignettes.Saved", "BigBorderAlwaysSearch.Coroutine", "BigBorderBarrierSpeed.Seconds", "BigHardMode.AfterCashSlid", "BigHardMode.AfterMotelPrice", "BigHardMode.AttachNewspaper", "BigHardMode.BeforeWreckBoot", "BigHardMode.CheckoutFunds", "BigHardMode.CrateCount", "BigHardMode.CrateGoods", "BigHardMode.CrateItems", "BigHardMode.FineFunds", "BigHardMode.FinePerOffence", "BigHardMode.GoodsFine", "BigHardMode.NewGame", "BigHardMode.NotepadDurability", "BigHardMode.NotepadLevel", "BigHardMode.ReturnHome", "BigHardMode.RouteLength", "BigHardMode.StopOffs", "BigHardUnpaidCrowbar.Refuse", "BigHardUnpaidJack.Refuse", "BigTimeTrial.PageTurn", "BorderGuardArrived.Arrived", "BorderItemRemove.Before", "BorderOpenGate.EnsureRoute", "BorderSearchDone.Search", "BorderUpdate.Tick", "CarDrivingGo.DrivingGo", "CataloguePage.AfterExtrasGo", "CataloguePage.AfterPaintDecalsGo", "CataloguePage.AfterSelectExtras", "CataloguePage.AfterSpawnGo",
                "CataloguePage.BeforeComponentGo", "CheatCarNeverDirty.Level", "CheatCarNeverDirty.Rate", "CheatCarNeverDirty.Skip", "CheatFullCrates.ItemCount", "CheatHighAcceleration.PushPower",
                "CheatIgnoreStolenGoods.Purchased", "CheatInfiniteMoney.Add", "CheatMotelGuestMoney.GuestRoll", "CheatNoBorderFines.Penalty", "CheatNoBorderSearch.Guard",
                "CheatNoIllegalGoods.IsBanned", "CheatNoIllegalGoods.Signage", "CheatNoKarma.SavingStolenGoods", "CheatNoWearAndDrain.AddF", "CheatNoWearAndDrain.SubI", "CheatNoWearAndDrain.SubState", "CheatOpenDoors.Trigger", "CheatRoad.Roll",
                "CheatScrapyardGate.GateLock", "CheatScrapyardParts.ScrapCount", "CheatShopsBuyEverything.SellValue", "CheatSpongeUnlimited.SpongeCost", "CheatSuperCleaner.Alpha",
                "CheatSuperRepairKit.RackLevel", "CheatSuperRepairKit.RepairCap", "CheatTyreKitAlwaysRepairs.InEngine", "CheatTyreKitAlwaysRepairs.PopCondition", "CheatTyreKitUnlimited.TyreKitDone",
                "CheatWeather.Roll", "CheatWeightlessItems.Weight", "CheatWreckParts.WreckRoll", "CheatWreckParts.WreckTyres", "EcoFuelPrice.Limit", "EcoFuelPrice.Litre", "EcoFuelPrice.LogPrice", "EcoFuelPrice.TillText", "EcoFuelPrice.Wheels", "EcoMondayEconomy.LoadLevel", "EcoMondayEconomy.NewDay", "EcoMoneyCents.Charge", "EcoMoneyCents.Funds", "EcoMoneyCents.LoadAndUpdate", "EcoMoneyCents.SaveWhole", "EcoMoneyCents.Show", "EcoNarrowTrade.BaseRange", "EcoPartPrices.Price", "EcoPartPrices.RelayPrice", "FixBannedGoods.Set", "FixBatteryWarning.Dash", "FixBonnetNoEngine.NoEngine", "FixBootleggerFine.Reset", "FixBootleggerRoof.Inventory", "FixBorderBasketUnpaid.On", "FixBorderFineSpeech.Refuse", "FixBorderRoofSearch.Inventory", "FixBorderWindow.HeldName", "FixBulkSellCash.Short", "FixCanOilMix.Reset", "FixCarburettorPurist.Key", "FixEconomyState6.NewspaperState", "FixEconomyState6.RollEnd", "FixEmptyCrate.After", "FixEmptyCrate.Before", "FixEmptyCrate.Opened", "FixEmptyTank.Clamp", "FixEmptyTank.Empty", "FixEngineRemoved.NoEngine", "FixFlickerOption.Key", "FixFordFence.Piece", "FixFuelLeak.Seconds", "FixFuelWeight.WeightFactor", "FixGateOpening.Keep", "FixInventorySlots.BeforePlace", "FixItemStateSave.BeforeSave", "FixKeyInHand.After", "FixKeyInHand.Before", "FixMonitorChoice.Load", "FixMorningNewspaper.Appears", "FixMorningNewspaper.WakeUp", "FixMotelSign.AfterMotelPrice", "FixNewGameSave.Erase", "FixOddDigits.Number", "FixOddDigits.Price", "FixOdometer.Add", "FixPadClick.Down", "FixPadItemSwitch.Left", "FixParkedGrip.After", "FixParkedGrip.Before", "FixPumpRelease.CanLookup", "FixReturnHome.Home", "FixReturnHome.Restart", "FixReturnedGoods.Returned", "FixRouteCrates.AfterDelete", "FixRouteWeather.HeavyRain", "FixRouteWeather.Route2Own", "FixShopCounter.Build", "FixStolenGoodsSave.KeepHome", "FixThrottleFuel.Amount", "FixTradeTracker.Add", "FixTutorialOil.OilMix", "FixTyreCleaning.FitFL", "FixTyreCleaning.FitFR", "FixTyreCleaning.FitRL", "FixTyreCleaning.FitRR", "FixTyreCleaning.FrontRightDirt", "FixTyreSave.BeforeLoad", "FixTyreSave.SaveMissing", "FixUncleCrash.Collision", "FixUncleCrash.Reset", "FixUncleCrash.Route", "FixUncleRoomDoor.Target", "FixUncleShopStop.AtMotel", "FixUncleSilent.SecondCheck", "FixUncleStory.Arrived", "FixUncleStory.CarAtMotel", "FixUncleStory.Erase", "FixUncleStory.Home", "FixUncleStory.Loaded", "FixUncleStory.Morning", "FixUncleStory.ReturnsHome", "FixUncleStory.Saved", "FixUncleStory.WokeInTown", "FixUnpaidGoods.Remove", "FixUnpaidItems.Refuse", "FixWalletDelay.Settle", "FixWaterTankWarning.Base", "FixWreckBoot.BootLength",
                "GfxNoCarParticles.Play", "GfxRemoveBackSeatBundle.Tick", "GfxThirdPerson.Attach", "GfxThirdPerson.Saved", "HandClick.Raycast", "HelperIndicators.Tick",
                "HelperKeyMenu.DiscardPause", "HelperKeyMenu.DiscardTitle", "HelperKeyMenu.OpenedPause", "HelperKeyMenu.OpenedTitle", "HelperKeyMenu.ResetPause", "HelperKeyMenu.ResetTitle",
                "HelperKeyMenu.SavePause", "HelperKeyMenu.SaveTitle", "HelperPickUpKeys.Press", "LanguagePage.Attach", "MenuStart.Attach", "PadInput.Axis", "QolAutoDialogs.Click", "QolAutoIgnition.Tick", "QolAutoRoute.Approach", "QolBasketCollects.BeforePickUp",
                "QolBasketCollects.Tick", "QolDoorIcons.Tick", "QolDoorNeverSticks.DoorChance", "QolDoorNeverSticks.WindowChance", "QolDurabilityDecimals.KitLine", "QolDurabilityDecimals.Round", "QolDurabilityDecimals.Text", "QolExtraButtons.Down", "QolExtraButtons.DriverDoor", "QolExtraButtons.DriverWindow", "QolExtraButtons.DropButton",
                "QolExtraButtons.GetOut", "QolExtraButtons.HornReleased", "QolExtraButtons.IgnitionHeld", "QolExtraButtons.IgnitionHovered", "QolExtraButtons.IgnitionReleased",
                "QolExtraButtons.InsertKeyPressed", "QolExtraButtons.KeyChild", "QolExtraButtons.WalkSpeed", "QolExtraButtons.WiperSpray", "QolFuelDecimals.Round", "QolFuelDecimals.Text", "QolHeadlightRepair.Flicker", "QolHornNeverBreaks.BreakSeconds", "QolInfoText.BeforeLock",
                "QolInsertKey.Seated", "QolJackOnBricks.Down", "QolJackOnBricks.Left", "QolJackOnBricks.Right", "QolKeepCockpit.Erase", "QolKeepCockpit.Mirror", "QolKeepCockpit.Saved", "QolKeepCockpit.Window", "QolKeepItemsInCar.Start", "QolLaikaMorePaints.AfterSelectPaintDecals", "QolLootMarkers.Crate", "QolLootMarkers.LockedCrate", "QolLootMarkers.Wreck",
                "QolMotelRoom.Room", "QolNewspaperLanguages.Fit", "QolNewspaperLanguages.Headline", "QolNewspaperLanguages.Keep", "QolNoDialogs.BeforeFinePaid", "QolNoDialogs.BorderLine", "QolNoDialogs.Bubble", "QolNoDialogs.MuteUncle", "QolNoDialogs.ShopLine", "QolNoDialogs.Voice", "QolNoDoubleExtras.Ordered", "QolNoWindowCracks.Clear", "QolOdometerMapKm.Divisor", "QolPaintWholeCar.Apply", "QolPriceInfo.Notepad", "QolPriceInfo.NotepadPart", "QolPriceInfo.NotepadRight", "QolPushTurned.Start", "QolPushTurned.Stop", "QolRadioKeyOff.TurnOff", "QolRealisticOil.AfterAcceleration", "QolRealisticOil.AfterFuelEconomy", "QolRealisticOil.AfterTopSpeed", "QolRealisticOil.RichMix", "QolRepairedPartsValue.Repaired",
                "QolShopOil.Count", "QolShopPetrolCans.Count", "QolShopRepairKits.Count", "QolShopTradeGoods.Count", "QolShopTyreRepairKits.Count", "QolShopTyres.TyreCount", "QolShopTyres.Tyres", "QolShopWater.Count", "QolStableMotelPrices.BeforeMotelPrice", "QolStorageFromBack.Turn", "QolTownMarkers.Town", "QolWipersNeverStick.FailChance",
                "RepairKitSites.Inspect", "RepairKitSites.TyreLimit", "RepairKitSites.TyreRepaired", "RepairKitSites.Use", "SceneStart.Attach", "SfxMotelNeighbours.BeforeKnock", "SfxSilentAlarmClock.Alarm", "StoreSpawnSupplies.AfterSupplies", "WearSites.SubF",
                "WheelFixedUpdate.After",
            };
            Assert.Equal(expected, hooks.Select(h => h.DeclaringType.Name + "." + h.Name).Distinct().OrderBy(n => n, System.StringComparer.Ordinal));
            Assert.All(hooks, h => Assert.NotNull(h.Resolve()));
        }

        [Fact]
        public void Horn_break_limit_goes_through_the_mod()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var update = asm.MainModule.GetType("CarHorn").Methods.Single(m => m.Name == "Update");
            var limits = update.Body.Instructions.Where(i => i.OpCode == Mono.Cecil.Cil.OpCodes.Ldc_R4 && (float)i.Operand == 15f).ToList();
            var limit = Assert.Single(limits);
            var call = Assert.IsAssignableFrom<MethodReference>(limit.Next.Operand);
            Assert.Equal("QolHornNeverBreaks.BreakSeconds", call.DeclaringType.Name + "." + call.Name);
            // The compare that decides BreakHorn follows the hook directly.
            Assert.StartsWith("blt", limit.Next.Next.OpCode.Name);
        }

        [Fact]
        public void Border_search_roll_goes_through_the_mods()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var moveNext = asm.MainModule.GetType("BorderLogic").NestedTypes.Where(t => t.Name.StartsWith("$ReadThroughPapers$", System.StringComparison.Ordinal))
                .SelectMany(t => t.NestedTypes).SelectMany(t => t.Methods).Single(m => m.Name == "MoveNext");
            var names = moveNext.Body.Instructions.Where(i => i.OpCode == Mono.Cecil.Cil.OpCodes.Ldstr && ((string)i.Operand == "NoSearch" || (string)i.Operand == "GuardToBoot")).ToList();
            Assert.Equal(9, names.Count);
            // Every coroutine name of the roll passes its mod: "NoSearch" Always searched, "GuardToBoot" Car search is skipped.
            Assert.All(names, n =>
            {
                var call = Assert.IsAssignableFrom<MethodReference>(n.Next.Operand);
                Assert.Equal((string)n.Operand == "NoSearch" ? "BigBorderAlwaysSearch.Coroutine" : "CheatNoBorderSearch.Guard", call.DeclaringType.Name + "." + call.Name);
            });
        }

        [Fact]
        public void Economy_roll_end_goes_through_the_mod()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var roll = asm.MainModule.GetType("RouteGenerator").Methods.Single(m => m.Name == "GenerateMarketEconomies");
            var hook = Assert.Single(roll.Body.Instructions, i => i.Operand is MethodReference m && m.DeclaringType.Name == "FixEconomyState6");
            Assert.Equal("RollEnd", ((MethodReference)hook.Operand).Name);
            // ldc.i4.1; ldc.i4.6; call RollEnd; call Random.Range: the hook passes the roll's upper bound.
            Assert.Equal(Mono.Cecil.Cil.OpCodes.Ldc_I4_6, hook.Previous.OpCode);
            Assert.Equal(Mono.Cecil.Cil.OpCodes.Ldc_I4_1, hook.Previous.Previous.OpCode);
            Assert.Equal("Range", Assert.IsAssignableFrom<MethodReference>(hook.Next.Operand).Name);
        }

        [Fact]
        public void Banned_good_hook_runs_in_front_of_the_border_sign()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var moveNext = asm.MainModule.GetType("BorderLogic").NestedTypes.Single(n => n.Name.StartsWith("$Start$"))
                .NestedTypes.SelectMany(n => n.Methods).Single(m => m.Name == "MoveNext");
            var hook = Assert.Single(moveNext.Body.Instructions, i => i.Operand is MethodReference m && m.DeclaringType.Name == "FixBannedGoods");
            // dup (the post); ldarg.0; ldfld $routeLvl (the game's slot); call Set; then the sign call takes the post.
            Assert.StartsWith("$routeLvl$", Assert.IsAssignableFrom<FieldReference>(hook.Previous.Operand).Name);
            Assert.Equal(Mono.Cecil.Cil.OpCodes.Dup, hook.Previous.Previous.Previous.OpCode);
            Assert.Equal("CheatNoIllegalGoods.Signage", ((MethodReference)hook.Next.Operand).DeclaringType.Name + "." + ((MethodReference)hook.Next.Operand).Name);
        }

        [Fact]
        public void Hard_mode_crate_hooks_sit_before_the_loop_and_the_goods_test()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var crates = asm.MainModule.GetType("SpawnContinue").Methods.Single(m => m.Name == "SpawnCrates");
            var count = Assert.Single(crates.Body.Instructions, i => i.Operand is MethodReference m && m.Name == "CrateCount");
            // ldloc num; call CrateCount; stloc num; ldc.i4.0; stloc i (the loop's start).
            Assert.Equal(GamePatcher.LoadedLocal(count.Previous), GamePatcher.StoredLocal(count.Next));
            Assert.True(GamePatcher.IsI4(count.Next.Next, 0));
            Assert.NotNull(GamePatcher.StoredLocal(count.Next.Next.Next));

            var contents = asm.MainModule.GetType("BoxContents").Methods.Single(m => m.Name == "SpawnContents");
            var items = Assert.Single(contents.Body.Instructions, i => i.Operand is MethodReference m && m.Name == "CrateItems");
            Assert.Equal("itemsInBox", Assert.IsAssignableFrom<FieldReference>(items.Next.Operand).Name);
            Assert.Equal("rndContents", Assert.IsAssignableFrom<FieldReference>(items.Next.Next.Next.Operand).Name);

            var start = asm.MainModule.GetType("BoxContents").Methods.Single(m => m.Name == "Start");
            var goods = Assert.Single(start.Body.Instructions, i => i.Operand is MethodReference m && m.Name == "CrateGoods");
            Assert.Equal("rndContents", Assert.IsAssignableFrom<FieldReference>(goods.Next.Operand).Name);
        }

        [Fact]
        public void Hard_mode_stop_off_hook_runs_after_the_roll_and_before_the_gatherers()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var generator = asm.MainModule.GetType("RouteGenerator");
            for (int route = 1; route <= 3; route++)
            {
                var ins = generator.Methods.Single(m => m.Name == "GetRoute" + route).Body.Instructions;
                var hook = Assert.Single(ins, i => i.Operand is MethodReference m && m.DeclaringType.Name == "BigHardMode");
                Assert.Equal("StopOffs", ((MethodReference)hook.Operand).Name);
                // ldarg.0; ldc.i4 n; call StopOffs; ldarg.0; ldfld drivingTowardsHome.
                Assert.True(GamePatcher.IsI4(hook.Previous, route));
                Assert.Equal(Mono.Cecil.Cil.OpCodes.Ldarg_0, hook.Previous.Previous.OpCode);
                Assert.Equal("drivingTowardsHome", Assert.IsAssignableFrom<FieldReference>(hook.Next.Next.Operand).Name);
                int at = ins.IndexOf(hook);
                Assert.All(ins.Skip(at), i => Assert.False(i.Operand is FieldReference f && f.Name == "route" + route + "StopOff" && i.OpCode == Mono.Cecil.Cil.OpCodes.Stfld));
            }
        }

        [Fact]
        public void Banned_good_compares_go_through_the_mod()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var border = asm.MainModule.GetType("BorderLogic");
            var calls = new[] { "PerformBootSearch", "PerformCrateSearch" }.SelectMany(n => border.Methods.Single(m => m.Name == n).Body.Instructions)
                .Where(i => i.Operand is MethodReference m && m.Name == "IsBanned").ToList();
            Assert.Equal(6, calls.Count);
            // ldfld bannedNumber; ldarg.0; call IsBanned; brfalse (the game's bne.un target).
            Assert.All(calls, c =>
            {
                Assert.Equal(Mono.Cecil.Cil.OpCodes.Ldarg_0, c.Previous.OpCode);
                Assert.Equal("bannedNumber", Assert.IsAssignableFrom<FieldReference>(c.Previous.Previous.Operand).Name);
                Assert.StartsWith("brfalse", c.Next.OpCode.Name);
            });
            // The basket fix still finds both basket loops through the new compare (its count is checked by the patcher).
            Assert.DoesNotContain(border.Methods.Single(m => m.Name == "WineAchievementCheck").Body.Instructions, i => i.Operand is MethodReference m && m.Name == "IsBanned");
        }

        [Fact]
        public void Pump_release_lid_test_goes_through_the_mod()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var update = asm.MainModule.GetType("RefuelLogic").Methods.Single(m => m.Name == "Update");
            var hook = Assert.Single(update.Body.Instructions, i => i.Operand is MethodReference m && m.Name == "CanLookup");
            // ldfld fuelTarget; ldtoken; call GetTypeFromHandle; call CanLookup; castclass PortableFuel; call op_Implicit: the lid test
            // right after the RigidbodyController is enabled again.
            Assert.Equal("fuelTarget", Assert.IsAssignableFrom<FieldReference>(hook.Previous.Previous.Previous.Operand).Name);
            Assert.Equal("op_Implicit", Assert.IsAssignableFrom<MethodReference>(hook.Next.Next.Operand).Name);
            Assert.Equal("set_enabled", Assert.IsAssignableFrom<MethodReference>(hook.Previous.Previous.Previous.Previous.Previous.Operand).Name);
        }

        [Fact]
        public void Patch_refuses_anything_but_the_original()
        {
            byte[] original = TestData.RequireOriginal();
            byte[] other = (byte[])original.Clone();
            other[other.Length - 1] ^= 1;
            Assert.Throws<PatchException>(() => GamePatcher.Patch(other, TestData.ModAssembly));
        }

        [Fact]
        public void Old_no_wear_byte_patch_is_undone()
        {
            byte[] original = TestData.RequireOriginal();
            byte[] bytes = (byte[])original.Clone();
            foreach (var site in CheatNoWearAndDrainPatch.All) { bytes[site.FileOffset] = 0x26; }
            Assert.Equal(PatchInfo.NoWearBytePatchHash, Hashes.Sha256(bytes));
            using var dir = new TempDir();
            string file = dir.Sub("old.dll");
            File.WriteAllBytes(file, bytes);
            Assert.Equal(original, GameFolder.RecoverOriginal(file));
        }
    }
}
