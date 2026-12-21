using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods
{
    // All mods of this version (the display order is ModView's). Keys are the mods.ini keys (ModKeys).
    public sealed class ModCatalog
    {
        public ModCatalog(IEnumerable<ModInfo> mods)
        {
            Mods = mods.ToList();
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in Mods)
            {
                if (!keys.Add(m.Key)) { throw new ArgumentException("Duplicate mod key " + m.Key); }
            }
            // Conflicts are symmetric: "A conflicts with B" also blocks A while B is selected.
            foreach (var m in Mods)
            {
                foreach (var c in m.Conflicts)
                {
                    if (!keys.Contains(c.OtherKey)) { throw new ArgumentException($"{m.Key}: unknown conflict {c.OtherKey}"); }
                }
                foreach (var l in m.Locks)
                {
                    if (!keys.Contains(l)) { throw new ArgumentException($"{m.Key}: unknown locked mod {l}"); }
                }
                foreach (var r in m.Requires)
                {
                    if (!keys.Contains(r)) { throw new ArgumentException($"{m.Key}: unknown requirement {r}"); }
                }
                foreach (var r in m.LockRequires)
                {
                    if (!keys.Contains(r)) { throw new ArgumentException($"{m.Key}: unknown requirement {r}"); }
                }
                if (m.OnlyWith != null && !keys.Contains(m.OnlyWith)) { throw new ArgumentException($"{m.Key}: unknown mod {m.OnlyWith}"); }
                if (m.Options.Count == 1) { throw new ArgumentException($"{m.Key}: a mod with options needs at least two"); }
                if (m.Options.Any(o => o.Position >= 0) && !(m.Options.Count == 3 && m.Options.Select(o => o.Position).OrderBy(p => p).SequenceEqual(new[] { 0, 1, 2 })))
                {
                    throw new ArgumentException($"{m.Key}: a three-way switch needs exactly the positions 0, 1, and 2");
                }
            }
            // Every bundled fix is listed under one area of the game; no other mod has one.
            foreach (var m in Mods)
            {
                bool bundled = IsBundledFix(m.Key);
                if (bundled && m.Group == FixGroup.None) { throw new ArgumentException($"{m.Key}: a fix needs its group"); }
                if (!bundled && m.Group != FixGroup.None) { throw new ArgumentException($"{m.Key}: only the bundled fixes have a group"); }
            }
        }

        public IList<ModInfo> Mods { get; }

        // The fixes are switched all together, all or nothing: every on/off mod of the tab Fix,
        // except Pre-compile, a speed option with a cost of its own (a longer game start).
        static readonly string[] SeparateFixes = { ModKeys.PreCompile };

        IList<string> fixKeys;

        // The keys of the fixes switched together, in the catalog's order.
        public IList<string> FixKeys => fixKeys ?? (fixKeys = Mods
            .Where(m => m.Tab == ModTab.Fix && !m.HasOptions && !m.Inverted && !SeparateFixes.Contains(m.Key, StringComparer.OrdinalIgnoreCase))
            .Select(m => m.Key).ToList());

        public bool IsBundledFix(string key) => FixKeys.Contains(key, StringComparer.OrdinalIgnoreCase);

        public ModInfo Find(string key) => Mods.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.OrdinalIgnoreCase));

        // The mods this one cannot be selected together with, in both directions of the declared
        // conflicts, each once with its reason (the app's crossed swords sign).
        public List<KeyValuePair<ModInfo, string>> ConflictsWith(string key)
        {
            var result = new List<KeyValuePair<ModInfo, string>>();
            var mod = Find(key);
            if (mod == null) { return result; }
            foreach (var c in mod.Conflicts) { result.Add(new KeyValuePair<ModInfo, string>(Find(c.OtherKey), c.Reason)); }
            foreach (var other in Mods)
            {
                if (other.Key == mod.Key || result.Any(r => r.Key.Key == other.Key)) { continue; }
                foreach (var c in other.Conflicts)
                {
                    if (string.Equals(c.OtherKey, key, StringComparison.OrdinalIgnoreCase)) { result.Add(new KeyValuePair<ModInfo, string>(other, c.Reason)); break; }
                }
            }
            return result;
        }

        // Why the mod cannot be selected together with the current selection, or null. locksLifted:
        // the debug console build's option "Allow all mods in Time trial" (ModSettings.LocksLifted)
        // lifts every ModInfo.Locks, so a locking mod can be tested together with the mods it
        // locks; the same for LockedBy, LockedOn, and Violations.
        public string BlockReason(string key, ICollection<string> selected, bool locksLifted = false)
        {
            var mod = Find(key);
            if (mod == null) { return null; }
            if (mod.OnlyWith != null && !selected.Contains(mod.OnlyWith)) { return "only with " + Find(mod.OnlyWith).Name + "."; }
            foreach (var c in mod.Conflicts)
            {
                if (selected.Contains(c.OtherKey)) { return c.Reason; }
            }
            if (mod.KeepOne != null && KeepOneGroup(mod).All(m => m.Key == mod.Key || selected.Contains(m.Key))) { return mod.KeepOne; }
            foreach (var other in Mods)
            {
                if (other.Key == key || !selected.Contains(other.Key)) { continue; }
                foreach (var c in other.Conflicts)
                {
                    if (string.Equals(c.OtherKey, key, StringComparison.OrdinalIgnoreCase)) { return c.Reason; }
                }
            }
            var locker = LockedBy(key, selected, locksLifted);
            if (locker != null) { return LockReason(locker); }
            return null;
        }

        // The selected mod that locks this one (ModInfo.Locks), or null.
        public ModInfo LockedBy(string key, ICollection<string> selected, bool locksLifted = false) =>
            locksLifted ? null : Mods.FirstOrDefault(m => selected.Contains(m.Key) && m.Locks.Contains(key, StringComparer.OrdinalIgnoreCase));

        static string LockReason(ModInfo locker) => locker.Name + " is on.";

        // The selected mods that switching this one on turns off (its ModInfo.Locks), in the
        // catalog's order.
        public List<ModInfo> LockedOn(string key, ICollection<string> selected, bool locksLifted = false)
        {
            var mod = Find(key);
            if (mod == null || locksLifted) { return new List<ModInfo>(); }
            return Mods.Where(m => selected.Contains(m.Key) && mod.Locks.Contains(m.Key, StringComparer.OrdinalIgnoreCase)).ToList();
        }

        // The mods this one needs on (ModInfo.LockRequires) that are not on yet, in the catalog's
        // order; none when the locks are lifted.
        public List<ModInfo> LockRequiresOff(string key, ICollection<string> selected, bool locksLifted = false)
        {
            var mod = Find(key);
            if (mod == null || locksLifted) { return new List<ModInfo>(); }
            return mod.LockRequires.Where(r => !selected.Contains(r)).Select(Find).ToList();
        }

        // Switching the mod on changes other mods (turns off locked ones that are on, turns on
        // required ones): the case for LockQuestion.
        public bool ChangesOthers(string key, ICollection<string> selected, bool locksLifted = false) =>
            LockedOn(key, selected, locksLifted).Count > 0 || LockRequiresOff(key, selected, locksLifted).Count > 0;

        // The question before such a switch-on (the app's dialog and the in-game menu's status
        // line); it does not list the mods.
        public static string LockQuestion(ModInfo mod) => mod.Name + " may turn off some mods; turn it on?";

        IEnumerable<ModInfo> KeepOneGroup(ModInfo mod) => Mods.Where(m => m.KeepOne != null && m.Category == mod.Category && m.KeepOne == mod.KeepOne);

        // Why the mod has to stay on with the current settings ("required by <name>."), or null.
        public string RequiredBy(string key, ModSettings settings)
        {
            foreach (var m in Mods)
            {
                if (!settings.IsActive(m)) { continue; }
                if (m.Requires.Any(r => string.Equals(r, key, StringComparison.OrdinalIgnoreCase))) { return "required by " + m.Name + "."; }
                if (!settings.LocksLifted && m.LockRequires.Any(r => string.Equals(r, key, StringComparison.OrdinalIgnoreCase))) { return "required by " + m.Name + "."; }
            }
            return null;
        }

        // Every pair of selected mods that conflict or of which one locks the other, as
        // "<name> + <name>: <reason>", and every
        // keep-one group that is selected completely, as "<category>: <reason>".
        public IList<string> Violations(ICollection<string> selected, bool locksLifted = false)
        {
            var result = new List<string>();
            foreach (var first in Mods.Where(m => m.KeepOne != null).GroupBy(m => m.Category + "\n" + m.KeepOne).Select(g => g.First()))
            {
                if (KeepOneGroup(first).All(m => selected.Contains(m.Key))) { result.Add(first.Category + ": " + first.KeepOne); }
            }
            foreach (var m in Mods)
            {
                if (!selected.Contains(m.Key)) { continue; }
                foreach (var c in m.Conflicts)
                {
                    if (selected.Contains(c.OtherKey)) { result.Add($"{m.Name} + {Find(c.OtherKey).Name}: {c.Reason}"); }
                }
                foreach (var l in locksLifted ? new List<string>() : m.Locks)
                {
                    if (selected.Contains(l)) { result.Add($"{m.Name} + {Find(l).Name}: {Find(l).Name} has to be off while {m.Name} is on."); }
                }
                foreach (var r in locksLifted ? m.Requires : m.Requires.Concat(m.LockRequires).ToList())
                {
                    if (!selected.Contains(r)) { result.Add($"{m.Name} needs {Find(r).Name}."); }
                }
            }
            return result;
        }

        // The entries come from the mods' .Info.cs files (src/Game/<Entity>/X.Info.cs).
        public static ModCatalog Current { get; } = new ModCatalog(new[]
        {
            FixWreckBootInfo.Info,
            FixPreCompileInfo.Info,
            QolPriceInfoInfo.Infos[0],
            QolPriceInfoInfo.Infos[1],
            QolDoorIconsInfo.Info,
            QolLootMarkersInfo.Info,
            QolInfoTextInfo.Info,
            QolWeekdaysInfo.Info,
            QolExtraButtonsInfo.Info,
            QolKeepCockpitInfo.Info,
            QolCloseBootAndBonnetInfo.Info,
            QolCloseDoorsInfo.Info,
            QolLaikaDriverInfo.Info,
            QolCloseMapAfterRouteInfo.Info,
            QolInsertKeyInfo.Info,
            QolKeepItemsInCarInfo.Info,
            QolPaintWholeCarInfo.Info,
            QolBatteryWhileEngineRunsInfo.Info,
            QolHornNeverBreaksInfo.Info,
            QolHeadlightRepairInfo.Info,
            QolWipersNeverStickInfo.Info,
            QolNoWindowCracksInfo.Info,
            QolJackOnBricksInfo.Info,
            QolDurabilityDecimalsInfo.Info,
            FixFuelWeightInfo.Info,
            FixTutorialOilInfo.Info,
            FixItemStateSaveInfo.Info,
            FixInventorySlotsInfo.Info,
            FixShopCounterInfo.Info,
            FixTyreSaveInfo.Info,
            FixFlickerOptionInfo.Info,
            FixCarburettorPuristInfo.Info,
            FixWaterTankWarningInfo.Info,
            FixBatteryWarningInfo.Info,
            FixBorderRoofSearchInfo.Info,
            FixBootleggerRoofInfo.Info,
            FixRouteCratesInfo.Info,
            FixBorderWindowInfo.Info,
            FixStolenGoodsSaveInfo.Info,
            FixKeyInHandInfo.Info,
            FixUnpaidGoodsInfo.Info,
            FixEngineRemovedInfo.Info,
            FixBonnetNoEngineInfo.Info,
            FixCanOilMixInfo.Info,
            FixThrottleFuelInfo.Info,
            FixBulkSellCashInfo.Info,
            FixWalletDelayInfo.Info,
            FixParkedGripInfo.Info,
            FixBorderBasketUnpaidInfo.Info,
            FixBootleggerFineInfo.Info,
            FixTradeTrackerInfo.Info,
            FixNewGameSaveInfo.Info,
            FixRouteWeatherInfo.Info,
            FixLowTrafficInfo.Info,
            FixFuelLeakInfo.Info,
            FixPumpReleaseInfo.Info,
            FixPadItemSwitchInfo.Info,
            FixPadClickInfo.Info,
            FixEmptyCrateInfo.Info,
            FixGateOpeningInfo.Info,
            FixUncleHomeInfo.Info,
            FixBerlinWallInfo.Info,
            FixBannedGoodsInfo.Info,
            FixEconomyState6Info.Info,
            FixMotelSignInfo.Info,
            FixUnpaidItemsInfo.Info,
            FixEmptyTankInfo.Info,
            FixTyreCleaningInfo.Info,
            FixMenuClicksInfo.Info,
            FixUncleHeadInfo.Info,
            FixUncleCrashInfo.Info,
            FixUncleStoryInfo.Info,
            FixReturnHomeInfo.Info,
            FixBorderFineSpeechInfo.Info,
            QolAutoDialogsInfo.Info,
            QolNoDialogsInfo.Infos[0],
            QolNoDialogsInfo.Infos[1],
            QolNoDialogsInfo.Infos[2],
            QolNoDialogsInfo.Infos[3],
            QolNoDialogsInfo.Infos[4],
            QolNoDialogsInfo.Infos[5],
            QolRealisticOilInfo.Info,
            QolRepairedPartsValueInfo.Info,
            QolSlopeAssistInfo.Info,
            QolMinUphillSpeedInfo.Info,
            QolLessTippingInfo.Info,
            QolNoTippingInfo.Info,
            QolNoHandbrakeStoppieInfo.Info,
            QolAutoIgnitionInfo.Info,
            QolUncleRidesAlongInfo.Info,
            QolOdometerMapKmInfo.Info,
            FixOdometerInfo.Info,
            QolLaikaAllExtrasInfo.Info,
            QolLaikaMorePaintsInfo.Info,
            QolNoDoubleExtrasInfo.Info,
            QolMotelRoomInfo.Info,
            QolNewspaperLanguagesInfo.Info,
            QolStableMotelPricesInfo.Info,
            QolRadioKeyOffInfo.Info,
            QolShopTyresInfo.Info,
            QolShopPetrolCansInfo.Info,
            QolShopRepairKitsInfo.Info,
            QolShopTyreRepairKitsInfo.Info,
            QolShopWaterInfo.Info,
            QolShopOilInfo.Info,
            QolShopTradeGoodsInfo.Info,
            QolBasketCollectsInfo.Info,
            QolAutoPassportInfo.Info,
            QolAutoPayFinesInfo.Info,
            QolAutoRouteInfo.Info,
            QolRouteInfoInfo.Info,
            QolRerollRoutesInfo.Info,
            BigTimeTrialInfo.Info,
            QolAutobahnTrafficInfo.Info,
            QolStuckTrafficInfo.Info,
            QolBorderDriveOnInfo.Info,
            EcoMoneyCentsInfo.Info,
            EcoFuelPriceInfo.Info,
            EcoPartPricesInfo.Info,
            EcoNarrowTradeInfo.Info,
            EcoMondayEconomyInfo.Info,
            EcoLaikaFanInfo.Info,
            CheatInfiniteMoneyInfo.Info,
            CheatShopsBuyEverythingInfo.Info,
            CheatMotelGuestMoneyInfo.Info,
            CheatNoWearAndDrainInfo.Infos[0],
            CheatNoWearAndDrainInfo.Infos[1],
            CheatNoWearAndDrainInfo.Infos[2],
            CheatNoWearAndDrainInfo.Infos[3],
            CheatNoWearAndDrainInfo.Infos[4],
            CheatRepairKitUnlimitedInfo.Info,
            CheatTyreKitUnlimitedInfo.Info,
            CheatSuperRepairKitInfo.Info,
            CheatTyreKitAlwaysRepairsInfo.Info,
            CheatSpongeUnlimitedInfo.Info,
            CheatSuperCleanerInfo.Info,
            CheatCarNeverDirtyInfo.Info,
            CheatScrapyardPartsInfo.Info,
            CheatWreckPartsInfo.Info,
            CheatFullCratesInfo.Info,
            CheatOpenDoorsInfo.Info,
            CheatScrapyardGateInfo.Info,
            CheatLaikaBerlinInfo.Info,
            CheatNoBorderSearchInfo.Info,
            CheatNoBorderFinesInfo.Info,
            CheatNoIllegalGoodsInfo.Info,
            CheatIgnoreStolenGoodsInfo.Info,
            CheatNoKarmaInfo.Info,
            CheatHighAccelerationInfo.Info,
            CheatNoAirTiltInfo.Info,
            CheatWeightlessItemsInfo.Info,
            CheatWeatherInfo.Infos[0],
            CheatWeatherInfo.Infos[1],
            CheatWeatherInfo.Infos[2],
            CheatWeatherInfo.Infos[3],
            CheatRoadInfo.Infos[0],
            CheatRoadInfo.Infos[1],
            CheatRoadInfo.Infos[2],
            GfxThirdPersonInfo.Info,
            GfxCameraHudInfo.Info,
            GfxViewDistanceInfo.Info,
            GfxNoCarParticlesInfo.Info,
            GfxRemoveBackSeatBundleInfo.Info,
            GfxCentredRouteMarksInfo.Info,
            SfxSilentAlarmClockInfo.Info,
            SfxMotelNeighboursInfo.Info,
            SfxMenuRevvingInfo.Info,
            SfxRadioMusicInfo.Info,
            SfxRadioUncleInfo.Info,
            GfxFixedTimeInfo.Info,
        });
    }
}
