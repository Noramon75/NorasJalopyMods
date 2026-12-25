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
    public static partial class GamePatcher
    {
        const string ModNamespace = "NorasJalopyMods.";

        // The mods' patch methods (src/Game/<Entity>/X.Patch.cs, hooks in src/Game/Shared/Hooks) in
        // the order of the edits: the order can change the written DLL, so new steps are appended.
        static readonly Action<ModuleDefinition, ModReferences, Dictionary<string, int>>[] Steps =
        {
            CheatNoWearAndDrainPatch.Patch,
            QolPriceInfoPatch.Patch,
            QolDoorIconsPatch.Patch,
            QolLootMarkersPatch.Patch,
            CheatOpenDoorsPatch.Patch,
            CheatNoBorderSearchPatch.Patch,
            QolExtraButtonsPatch.Patch,
            HelperIndicatorsPatch.Patch,
            QolExtraButtonsPatch.PatchKeys,
            HelperPickUpKeysPatch.Patch,
            CheatSpongeUnlimitedPatch.Patch,
            CheatSuperCleanerPatch.Patch,
            RepairKitSitesPatch.PatchUse,
            CheatTyreKitUnlimitedPatch.Patch,
            CheatTyreKitAlwaysRepairsPatch.Patch,
            CheatWeatherPatch.Patch,
            CheatRoadPatch.Patch,
            AICarSpawnPatch.Patch,
            SceneStartPatch.Patch,
            GfxThirdPersonPatch.Patch,
            MenuStartPatch.Patch,
            LanguagePagePatch.Patch,
            QolStorageFromBackPatch.Patch,
            GfxNoCarParticlesPatch.Patch,
            CheatCarNeverDirtyPatch.Patch,
            CheatNoBorderFinesPatch.Patch,
            CheatNoIllegalGoodsPatch.Patch,
            CheatIgnoreStolenGoodsPatch.Patch,
            CheatNoKarmaPatch.Patch,
            CheatNoIllegalGoodsPatch.PatchSign,
            CheatInfiniteMoneyPatch.Patch,
            EcoMoneyCentsPatch.Patch,
            QolRepairedPartsValuePatch.Patch,
            SfxSilentAlarmClockPatch.Patch,
            GfxRemoveBackSeatBundlePatch.Patch,
            RepairKitSitesPatch.PatchInspect,
            CheatTyreKitAlwaysRepairsPatch.PatchLoose,
            RepairKitSitesPatch.PatchLimit,
            RepairKitSitesPatch.PatchRepaired,
            CheatSuperRepairKitPatch.Patch,
            CheatSuperRepairKitPatch.PatchRack,
            QolMotelRoomPatch.Patch,
            CheatMotelGuestMoneyPatch.Patch,
            SfxMotelNeighboursPatch.Patch,
            CheatScrapyardPartsPatch.Patch,
            CheatScrapyardGatePatch.Patch,
            CheatWreckPartsPatch.Patch,
            CheatFullCratesPatch.Patch,
            FixWreckBootPatch.Patch,
            WheelFixedUpdatePatch.Patch,
            CheatHighAccelerationPatch.Patch,
            FixOdometerPatch.Patch,
            QolOdometerMapKmPatch.Patch,
            CataloguePagePatch.PatchSelect,
            QolLaikaMorePaintsPatch.Patch,
            CataloguePagePatch.PatchGo,
            BorderUpdatePatch.Patch,
            BorderOpenGatePatch.Patch,
            QolAutoRoutePatch.Patch,
            QolShopTyresPatch.Patch,
            QolShopPetrolCansPatch.Patch,
            QolShopRepairKitsPatch.Patch,
            QolShopTyreRepairKitsPatch.Patch,
            QolShopWaterPatch.Patch,
            QolShopOilPatch.Patch,
            QolShopTradeGoodsPatch.Patch,
            CheatShopsBuyEverythingPatch.Patch,
            StoreSpawnSuppliesPatch.Patch,
            CarDrivingGoPatch.Patch,
            QolInsertKeyPatch.Patch,
            QolAutoIgnitionPatch.Patch,
            QolKeepItemsInCarPatch.Patch,
            CheatWeightlessItemsPatch.Patch,
            QolPaintWholeCarPatch.Patch,
            QolBasketCollectsPatch.Patch,
            HelperKeyMenuPatch.Patch,
            QolHornNeverBreaksPatch.Patch,
            QolHeadlightRepairPatch.Patch,
            QolWipersNeverStickPatch.Patch,
            QolNoWindowCracksPatch.Patch,
            QolDurabilityDecimalsPatch.Patch,
            QolFuelDecimalsPatch.Patch,
            QolInfoTextPatch.Patch,
            FixFuelWeightPatch.Patch,
            FixTutorialOilPatch.Patch,
            FixItemStateSavePatch.Patch,
            FixInventorySlotsPatch.Patch,
            FixShopCounterPatch.Patch,
            FixTyreSavePatch.Patch,
            FixFlickerOptionPatch.Patch,
            FixCarburettorPuristPatch.Patch,
            FixWaterTankWarningPatch.Patch,
            FixBatteryWarningPatch.Patch,
            FixBorderRoofSearchPatch.Patch,
            AutoDialogLogPatch.Patch,
            FixBootleggerRoofPatch.Patch,
            QolAutoDialogsPatch.Patch,
            QolNoDialogsPatch.Patch,
            QolRealisticOilPatch.Patch,
            FixRouteCratesPatch.Patch,
            FixBorderWindowPatch.Patch,
            FixStolenGoodsSavePatch.Patch,
            FixKeyInHandPatch.Patch,
            FixUnpaidGoodsPatch.Patch,
            FixEngineRemovedPatch.Patch,
            FixBonnetNoEnginePatch.Patch,
            FixCanOilMixPatch.Patch,
            FixThrottleFuelPatch.Patch,
            FixBulkSellCashPatch.Patch,
            FixWalletDelayPatch.Patch,
            FixParkedGripPatch.Patch,
            FixBorderBasketUnpaidPatch.Patch,
            FixBootleggerFinePatch.Patch,
            FixTradeTrackerPatch.Patch,
            FixNewGameSavePatch.Patch,
            FixRouteWeatherPatch.Patch,
            FixFuelLeakPatch.Patch,
            FixPadItemSwitchPatch.Patch,
            FixPadClickPatch.Patch,
            FixEmptyCratePatch.Patch,
            FixGateOpeningPatch.Patch,
            EcoFuelPricePatch.Patch,
            EcoPartPricesPatch.Patch,
            EcoNarrowTradePatch.Patch,
            EcoMondayEconomyPatch.Patch,
            BigTimeTrialPatch.Patch,
            QolKeepCockpitPatch.Patch,
            BigHardModePatch.Patch,
            FixEconomyState6Patch.Patch,
            FixBannedGoodsPatch.Patch,
            FixPumpReleasePatch.Patch,
            BigBorderAlwaysSearchPatch.Patch,
            BigBorderBarrierSpeedPatch.Patch,
            BorderSearchDonePatch.Patch,
            BorderItemRemovePatch.Patch,
            FixMotelSignPatch.Patch,
            QolStableMotelPricesPatch.Patch,
            BorderGuardArrivedPatch.Patch,
            FixUnpaidItemsPatch.Patch,
            BigHardUnpaidCrowbarPatch.Patch,
            BigHardUnpaidJackPatch.Patch,
            FixEmptyTankPatch.Patch,
            FixTyreCleaningPatch.Patch,
            FixMonitorChoicePatch.Patch,
            // Before Fix: Uncle stuck after a crash: both put a prefix on BedLogic.UncleReadyForNextDay,
            // and the later one runs first, so the crash fix's Reset runs before the story fix may skip.
            FixUncleStoryPatch.Patch,
            FixUncleCrashPatch.Patch,
            FixReturnHomePatch.Patch,
            QolNewspaperLanguagesPatch.Patch,
            QolRadioKeyOffPatch.Patch,
            FixBorderFineSpeechPatch.Patch,
            QolJackOnBricksPatch.Patch,
            FixReturnedGoodsPatch.Patch,
            FixOddDigitsPatch.Patch,
            FixMorningNewspaperPatch.Patch,
            FixUncleShopStopPatch.Patch,
            FixUncleSilentPatch.Patch,
            FixUncleRoomDoorPatch.Patch,
            HandClickPatch.Patch,
            FixFordFencePatch.Patch,
            QolDoorNeverSticksPatch.Patch,
            QolTownMarkersPatch.Patch,
            AutoStoryVignettesPatch.Patch,
            QolPushTurnedPatch.Patch,
        };

        // Expected number of sites per count key in game 1.0; any other count aborts the patch.
        internal static readonly Dictionary<string, int> ExpectedCounts = Collect(
            CheatNoWearAndDrainPatch.Counts,
            QolPriceInfoPatch.Counts,
            QolDoorIconsPatch.Counts,
            QolLootMarkersPatch.Counts,
            CheatOpenDoorsPatch.Counts,
            CheatNoBorderSearchPatch.Counts,
            QolExtraButtonsPatch.Counts,
            HelperIndicatorsPatch.Counts,
            HelperPickUpKeysPatch.Counts,
            CheatSpongeUnlimitedPatch.Counts,
            CheatSuperCleanerPatch.Counts,
            RepairKitSitesPatch.Counts,
            CheatTyreKitUnlimitedPatch.Counts,
            CheatTyreKitAlwaysRepairsPatch.Counts,
            CheatWeatherPatch.Counts,
            CheatRoadPatch.Counts,
            AICarSpawnPatch.Counts,
            SceneStartPatch.Counts,
            GfxThirdPersonPatch.Counts,
            MenuStartPatch.Counts,
            LanguagePagePatch.Counts,
            QolStorageFromBackPatch.Counts,
            GfxNoCarParticlesPatch.Counts,
            CheatCarNeverDirtyPatch.Counts,
            CheatNoBorderFinesPatch.Counts,
            CheatNoIllegalGoodsPatch.Counts,
            CheatIgnoreStolenGoodsPatch.Counts,
            CheatNoKarmaPatch.Counts,
            CheatInfiniteMoneyPatch.Counts,
            EcoMoneyCentsPatch.Counts,
            QolRepairedPartsValuePatch.Counts,
            SfxSilentAlarmClockPatch.Counts,
            GfxRemoveBackSeatBundlePatch.Counts,
            CheatSuperRepairKitPatch.Counts,
            QolMotelRoomPatch.Counts,
            CheatMotelGuestMoneyPatch.Counts,
            SfxMotelNeighboursPatch.Counts,
            CheatScrapyardPartsPatch.Counts,
            CheatScrapyardGatePatch.Counts,
            CheatWreckPartsPatch.Counts,
            CheatFullCratesPatch.Counts,
            FixWreckBootPatch.Counts,
            WheelFixedUpdatePatch.Counts,
            CheatHighAccelerationPatch.Counts,
            FixOdometerPatch.Counts,
            QolOdometerMapKmPatch.Counts,
            CataloguePagePatch.Counts,
            QolLaikaMorePaintsPatch.Counts,
            BorderUpdatePatch.Counts,
            BorderOpenGatePatch.Counts,
            QolAutoRoutePatch.Counts,
            QolShopTyresPatch.Counts,
            QolShopPetrolCansPatch.Counts,
            QolShopRepairKitsPatch.Counts,
            QolShopTyreRepairKitsPatch.Counts,
            QolShopWaterPatch.Counts,
            QolShopOilPatch.Counts,
            QolShopTradeGoodsPatch.Counts,
            CheatShopsBuyEverythingPatch.Counts,
            StoreSpawnSuppliesPatch.Counts,
            CarDrivingGoPatch.Counts,
            QolInsertKeyPatch.Counts,
            QolAutoIgnitionPatch.Counts,
            QolKeepItemsInCarPatch.Counts,
            CheatWeightlessItemsPatch.Counts,
            QolPaintWholeCarPatch.Counts,
            QolBasketCollectsPatch.Counts,
            HelperKeyMenuPatch.Counts,
            QolHornNeverBreaksPatch.Counts,
            QolHeadlightRepairPatch.Counts,
            QolWipersNeverStickPatch.Counts,
            QolNoWindowCracksPatch.Counts,
            QolDurabilityDecimalsPatch.Counts,
            QolFuelDecimalsPatch.Counts,
            QolInfoTextPatch.Counts,
            FixFuelWeightPatch.Counts,
            FixTutorialOilPatch.Counts,
            FixItemStateSavePatch.Counts,
            FixInventorySlotsPatch.Counts,
            FixShopCounterPatch.Counts,
            FixTyreSavePatch.Counts,
            FixFlickerOptionPatch.Counts,
            FixCarburettorPuristPatch.Counts,
            FixWaterTankWarningPatch.Counts,
            FixBatteryWarningPatch.Counts,
            FixBorderRoofSearchPatch.Counts,
            AutoDialogLogPatch.Counts,
            FixBootleggerRoofPatch.Counts,
            QolAutoDialogsPatch.Counts,
            QolNoDialogsPatch.Counts,
            QolRealisticOilPatch.Counts,
            FixRouteCratesPatch.Counts,
            FixBorderWindowPatch.Counts,
            FixStolenGoodsSavePatch.Counts,
            FixKeyInHandPatch.Counts,
            FixUnpaidGoodsPatch.Counts,
            FixEngineRemovedPatch.Counts,
            FixBonnetNoEnginePatch.Counts,
            FixCanOilMixPatch.Counts,
            FixThrottleFuelPatch.Counts,
            FixBulkSellCashPatch.Counts,
            FixWalletDelayPatch.Counts,
            FixParkedGripPatch.Counts,
            FixBorderBasketUnpaidPatch.Counts,
            FixPadItemSwitchPatch.Counts,
            FixPadClickPatch.Counts,
            FixEmptyCratePatch.Counts,
            FixGateOpeningPatch.Counts,
            EcoFuelPricePatch.Counts,
            EcoPartPricesPatch.Counts,
            EcoNarrowTradePatch.Counts,
            EcoMondayEconomyPatch.Counts,
            BigTimeTrialPatch.Counts,
            QolKeepCockpitPatch.Counts,
            BigHardModePatch.Counts,
            FixEconomyState6Patch.Counts,
            FixBannedGoodsPatch.Counts,
            FixPumpReleasePatch.Counts,
            BigBorderAlwaysSearchPatch.Counts,
            BigBorderBarrierSpeedPatch.Counts,
            BorderSearchDonePatch.Counts,
            BorderItemRemovePatch.Counts,
            FixMotelSignPatch.Counts,
            QolStableMotelPricesPatch.Counts,
            BorderGuardArrivedPatch.Counts,
            FixUnpaidItemsPatch.Counts,
            BigHardUnpaidCrowbarPatch.Counts,
            BigHardUnpaidJackPatch.Counts,
            FixEmptyTankPatch.Counts,
            FixTyreCleaningPatch.Counts,
            FixUncleCrashPatch.Counts,
            FixMonitorChoicePatch.Counts,
            FixUncleStoryPatch.Counts,
            FixReturnHomePatch.Counts,
            QolNewspaperLanguagesPatch.Counts,
            QolRadioKeyOffPatch.Counts,
            FixBorderFineSpeechPatch.Counts,
            FixReturnedGoodsPatch.Counts,
            FixOddDigitsPatch.Counts,
            FixMorningNewspaperPatch.Counts,
            FixUncleShopStopPatch.Counts,
            FixUncleSilentPatch.Counts,
            FixUncleRoomDoorPatch.Counts,
            HandClickPatch.Counts,
            FixFordFencePatch.Counts,
            QolDoorNeverSticksPatch.Counts,
            QolTownMarkersPatch.Counts,
            AutoStoryVignettesPatch.Counts,
            QolJackOnBricksPatch.Counts,
            QolPushTurnedPatch.Counts);

        static Dictionary<string, int> Collect(params Dictionary<string, int>[] parts)
        {
            var all = new Dictionary<string, int>();
            foreach (var part in parts)
            {
                foreach (var e in part) { all.Add(e.Key, e.Value); }
            }
            return all;
        }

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

                foreach (var step in Steps) { step(module, refs, counts); }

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
        internal sealed class ModReferences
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
    }
}
