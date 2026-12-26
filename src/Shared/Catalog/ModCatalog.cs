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
        // conflicts, each once with its reason (the app's crossed swords sign). debugBuild false
        // leaves out the mods only the debug console build shows.
        public List<KeyValuePair<ModInfo, string>> ConflictsWith(string key, bool debugBuild = true)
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
            if (!debugBuild) { result.RemoveAll(r => r.Key.DebugOnly); }
            return result;
        }

        // Why the mod cannot be selected together with the current selection, or null. locksLifted:
        // the debug console build's options "Allow all mods in Time trial" and "... in Hard mode"
        // lift the lock rules (ModInfo.Rule), so a locking mod can be tested together with the mods
        // it locks; the same for LockedBy, LockedOn, and Violations. The overloads with a bare
        // selection know no values, so a rule that depends on its mod's value counts at its
        // strictest level; the overloads with ModSettings know the values and lift each rule by its
        // own option (ModSettings.Lifted).
        public string BlockReason(string key, ICollection<string> selected, bool locksLifted = false) =>
            BlockReason(key, selected, null, m => locksLifted, null);

        // others: the selection without this mod; value: the value it would get (a mod with
        // options), checked against the values a rule allows.
        public string BlockReason(string key, ModSettings others, string value = null) =>
            BlockReason(key, others.Selected, others.Choices, others.Lifted, value);

        string BlockReason(string key, ICollection<string> selected, IDictionary<string, string> choices, Func<ModInfo, bool> lifted, string value)
        {
            var mod = Find(key);
            if (mod == null) { return null; }
            if (mod.OnlyWith != null && !selected.Contains(mod.OnlyWith)) { return "only with " + Find(mod.OnlyWith).Name + "."; }
            foreach (var c in mod.Conflicts)
            {
                if (selected.Contains(c.OtherKey)) { return c.Reason; }
            }
            if (mod.KeepOne != null && KeepOneGroup(mod).All(m => m.Key == mod.Key || selected.Contains(m.Key))) { return mod.KeepOne; }
            // A lock comes first: while Hard mode is on, the reason names it and not one of its
            // parts, which only the debug console build shows.
            var locker = LockedBy(key, selected, choices, lifted, value);
            if (locker != null) { return LockReason(locker); }
            foreach (var other in Mods)
            {
                if (other.Key == key || !selected.Contains(other.Key)) { continue; }
                foreach (var c in other.Conflicts)
                {
                    if (string.Equals(c.OtherKey, key, StringComparison.OrdinalIgnoreCase)) { return c.Reason; }
                }
            }
            return null;
        }

        // The selected mod that locks this one (ModInfo.Rule), or null.
        public ModInfo LockedBy(string key, ICollection<string> selected, bool locksLifted = false) =>
            LockedBy(key, selected, null, m => locksLifted, null);

        // value: the value to check (null: the mod's value in the settings).
        public ModInfo LockedBy(string key, ModSettings settings, string value = null) =>
            LockedBy(key, settings.Selected, settings.Choices, settings.Lifted, value ?? ValueIn(key, settings.Choices));

        ModInfo LockedBy(string key, ICollection<string> selected, IDictionary<string, string> choices, Func<ModInfo, bool> lifted, string value) =>
            Mods.FirstOrDefault(m => !SameKey(m.Key, key) && Locking(m, selected, lifted) && LocksValue(m, Level(m, choices), key, value));

        // The active mod that allows only some values of this mod with options (Laika shop in Berlin
        // in Hard mode), or null; the app's sign shows it while the mod is still free.
        public ModInfo LimitedBy(string key, ModSettings settings)
        {
            var mod = Find(key);
            if (mod == null || !mod.HasOptions) { return null; }
            return Mods.FirstOrDefault(m => !SameKey(m.Key, key) && Locking(m, settings.Selected, settings.Lifted) && m.Rule.AllowsValue != null
                && mod.Options.Skip(1).Any(o => !m.Rule.AllowsValue(Level(m, settings.Choices), mod.Key, o.Value)));
        }

        // Whether any mod's rule can lock this one, limit its values, or require it at any of its
        // levels (the app gives the mod a lock sign).
        public bool MayLock(string key)
        {
            var mod = Find(key);
            if (mod == null) { return false; }
            foreach (var m in Mods)
            {
                var rule = m.Rule;
                if (rule == null || SameKey(m.Key, key)) { continue; }
                foreach (string level in Levels(m))
                {
                    if (rule.Locks(level, key) || rule.Requires(level).Contains(key, StringComparer.OrdinalIgnoreCase)) { return true; }
                    if (rule.AllowsValue != null && mod.Options.Skip(1).Any(o => !rule.AllowsValue(level, key, o.Value))) { return true; }
                }
            }
            return false;
        }

        static IEnumerable<string> Levels(ModInfo m) => m.HasOptions ? m.Options.Skip(1).Select(o => o.Value) : new[] { "1" };

        static bool SameKey(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        static bool Locking(ModInfo m, ICollection<string> selected, Func<ModInfo, bool> lifted) => m.Rule != null && selected.Contains(m.Key) && !lifted(m);

        // A locking mod's level: "1" for an on/off mod, the chosen value of a mod with options, null
        // when it is unknown (the strictest level).
        static string Level(ModInfo m, IDictionary<string, string> choices) => m.HasOptions ? ValueIn(m.Key, choices) : "1";

        static string ValueIn(string key, IDictionary<string, string> choices)
        {
            string v;
            return choices != null && choices.TryGetValue(key, out v) ? v : null;
        }

        // Whether the locker's rule at this level locks the mod, or does not allow the value (null:
        // only the lock counts; the game's value of a mod with options is always allowed).
        bool LocksValue(ModInfo locker, string level, string key, string value)
        {
            var rule = locker.Rule;
            if (rule.Locks(level, key)) { return true; }
            if (value == null || rule.AllowsValue == null) { return false; }
            var mod = Find(key);
            if (mod == null || !mod.HasOptions || SameKey(value, mod.Options[0].Value)) { return false; }
            return !rule.AllowsValue(level, mod.Key, value);
        }

        static string LockReason(ModInfo locker) => locker.Name + " is on.";

        // The selected mods that switching this one on turns off (its lock rule), in the catalog's
        // order: the locked ones and those at a value the rule does not allow.
        public List<ModInfo> LockedOn(string key, ICollection<string> selected, bool locksLifted = false) =>
            LockedOn(key, selected, null, m => locksLifted, null);

        // level: the value the mod is switched to (null: its value in the settings).
        public List<ModInfo> LockedOn(string key, ModSettings settings, string level = null)
        {
            var mod = Find(key);
            return LockedOn(key, settings.Selected, settings.Choices, settings.Lifted, level ?? (mod != null ? Level(mod, settings.Choices) : null));
        }

        List<ModInfo> LockedOn(string key, ICollection<string> selected, IDictionary<string, string> choices, Func<ModInfo, bool> lifted, string level)
        {
            var mod = Find(key);
            if (mod == null || mod.Rule == null || lifted(mod)) { return new List<ModInfo>(); }
            if (level == null && !mod.HasOptions) { level = "1"; }
            return Mods.Where(m => !SameKey(m.Key, mod.Key) && selected.Contains(m.Key) && LocksValue(mod, level, m.Key, ValueIn(m.Key, choices))).ToList();
        }

        // The mods this one needs on (its rule's Requires) that are not on yet, in the order the
        // rule names them; none when the locks are lifted.
        public List<ModInfo> LockRequiresOff(string key, ICollection<string> selected, bool locksLifted = false) =>
            LockRequiresOff(key, selected, m => locksLifted, null);

        public List<ModInfo> LockRequiresOff(string key, ModSettings settings, string level = null)
        {
            var mod = Find(key);
            return LockRequiresOff(key, settings.Selected, settings.Lifted, level ?? (mod != null ? Level(mod, settings.Choices) : null));
        }

        List<ModInfo> LockRequiresOff(string key, ICollection<string> selected, Func<ModInfo, bool> lifted, string level)
        {
            var mod = Find(key);
            if (mod == null || mod.Rule == null || lifted(mod)) { return new List<ModInfo>(); }
            if (level == null && !mod.HasOptions) { level = "1"; }
            return mod.Rule.Requires(level).Where(r => !selected.Contains(r)).Select(Find).ToList();
        }

        // Switching the mod on changes other mods (turns off locked ones that are on, turns on
        // required ones): the case for LockQuestion.
        public bool ChangesOthers(string key, ICollection<string> selected, bool locksLifted = false) =>
            LockedOn(key, selected, locksLifted).Count > 0 || LockRequiresOff(key, selected, locksLifted).Count > 0;

        public bool ChangesOthers(string key, ModSettings settings, string level = null) =>
            LockedOn(key, settings, level).Count > 0 || LockRequiresOff(key, settings, level).Count > 0;

        // Whether switching the mod on asks first (the app's dialog, the in-game menus' second
        // click): it changes other mods, or its rule always asks (ModLockRule.AlwaysAsks).
        public bool AsksOnSwitchOn(string key, ModSettings settings, string level = null)
        {
            var mod = Find(key);
            if (mod == null || mod.Rule == null) { return false; }
            return (mod.Rule.AlwaysAsks && !settings.Lifted(mod)) || ChangesOthers(key, settings, level);
        }

        // The question before such a switch-on (the app's dialog and the in-game menu's status
        // line); it does not list the mods.
        public static string LockQuestion(ModInfo mod) => mod.Rule?.Question ?? mod.Name + " may turn off some mods; turn it on?";

        IEnumerable<ModInfo> KeepOneGroup(ModInfo mod) => Mods.Where(m => m.KeepOne != null && m.Category == mod.Category && m.KeepOne == mod.KeepOne);

        // Why the mod has to stay on with the current settings ("required by <name>."), or null.
        public string RequiredBy(string key, ModSettings settings)
        {
            foreach (var m in Mods)
            {
                if (!settings.IsActive(m)) { continue; }
                if (m.Requires.Any(r => SameKey(r, key))) { return "required by " + m.Name + "."; }
                if (m.Rule != null && !settings.Lifted(m) && m.Rule.Requires(Level(m, settings.Choices)).Any(r => SameKey(r, key))) { return "required by " + m.Name + "."; }
            }
            return null;
        }

        // The active mod whose rule keeps this one on, or null (the app's green sign).
        public ModInfo LockRequiredBy(string key, ModSettings settings) =>
            Mods.FirstOrDefault(m => m.Rule != null && settings.IsActive(m) && !settings.Lifted(m) && m.Rule.Requires(Level(m, settings.Choices)).Any(r => SameKey(r, key)));

        // Every pair of selected mods that conflict or of which one locks the other, as
        // "<name> + <name>: <reason>", and every
        // keep-one group that is selected completely, as "<category>: <reason>".
        public IList<string> Violations(ICollection<string> selected, bool locksLifted = false) => Violations(selected, null, m => locksLifted);

        public IList<string> Violations(ModSettings settings) => Violations(settings.Selected, settings.Choices, settings.Lifted);

        IList<string> Violations(ICollection<string> selected, IDictionary<string, string> choices, Func<ModInfo, bool> lifted)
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
                bool ruled = Locking(m, selected, lifted);
                string level = Level(m, choices);
                if (ruled)
                {
                    foreach (var other in Mods)
                    {
                        if (SameKey(other.Key, m.Key) || !selected.Contains(other.Key)) { continue; }
                        if (m.Rule.Locks(level, other.Key)) { result.Add($"{m.Name} + {other.Name}: {other.Name} has to be off while {m.Name} is on."); }
                        else if (LocksValue(m, level, other.Key, ValueIn(other.Key, choices)))
                        {
                            var option = other.Options.FirstOrDefault(o => SameKey(o.Value, ValueIn(other.Key, choices)));
                            result.Add($"{m.Name} + {other.Name}: {other.Name} \"{(option != null ? option.Label : ValueIn(other.Key, choices))}\" is not allowed while {m.Name} is on.");
                        }
                    }
                }
                foreach (var r in ruled ? m.Requires.Concat(m.Rule.Requires(level)).ToList() : m.Requires)
                {
                    if (!selected.Contains(r)) { result.Add($"{m.Name} needs {Find(r).Name}."); }
                }
            }
            return result;
        }

        // The game's runtime check of a hand-edited mods.ini: while a mod whose rule is enforced
        // (ModLockRule.Enforced, Hard mode) is on and not lifted, the mods it locks and those at a
        // value it does not allow are set to the game's value in values, and the mods it requires
        // to on (their default option). Returns the changed keys.
        public List<string> Enforce(Dictionary<string, string> values, bool devOptions)
        {
            var changed = new List<string>();
            var settings = ModSettings.FromValues(values, this, devOptions);
            foreach (var m in Mods)
            {
                var rule = m.Rule;
                if (rule == null || !rule.Enforced || !settings.IsActive(m) || settings.Lifted(m)) { continue; }
                string level = Level(m, settings.Choices);
                foreach (var other in Mods)
                {
                    if (SameKey(other.Key, m.Key) || !settings.Selected.Contains(other.Key)) { continue; }
                    if (!LocksValue(m, level, other.Key, ValueIn(other.Key, settings.Choices))) { continue; }
                    values[other.Key] = other.HasOptions ? other.Options[0].Value : "0";
                    changed.Add(other.Key);
                }
                foreach (string r in rule.Requires(level))
                {
                    var required = Find(r);
                    if (settings.IsActive(required)) { continue; }
                    values[required.Key] = required.HasOptions ? required.Options[required.DefaultIndex].Value : "1";
                    changed.Add(required.Key);
                }
            }
            // A mod usable only with a mod whose rule is enforced (ModInfo.OnlyWith) is off while that
            // mod is off, also when the debug option lifts the rule.
            foreach (var m in Mods)
            {
                var with = m.OnlyWith != null ? Find(m.OnlyWith) : null;
                if (with == null || with.Rule == null || !with.Rule.Enforced || settings.IsActive(with) || !settings.IsActive(m)) { continue; }
                values[m.Key] = m.HasOptions ? m.Options[0].Value : "0";
                changed.Add(m.Key);
            }
            return changed;
        }

        // The entries come from the mods' .Info.cs files (src/Game/<Entity>/X.Info.cs).
        public static ModCatalog Current { get; } = new ModCatalog(new[]
        {
            FixWreckBootInfo.Info,
            FixPreCompileInfo.Info,
            QolPriceInfoInfo.Infos[0],
            QolPriceInfoInfo.Infos[1],
            QolDoorIconsInfo.Info,
            QolTownMarkersInfo.Info,
            QolLootMarkersInfo.Info,
            QolInfoTextInfo.Info,
            QolWeekdaysInfo.Info,
            QolExtraButtonsInfo.Info,
            QolRunInBackgroundInfo.Info,
            QolAutoLanguageInfo.Info,
            QolNoMinimizeInfo.Info,
            QolStorageFromBackInfo.Info,
            QolKeepCockpitInfo.Info,
            QolCloseBootAndBonnetInfo.Info,
            QolCloseDoorsInfo.Info,
            QolLaikaDriverInfo.Info,
            QolCloseMapAfterRouteInfo.Info,
            QolInsertKeyInfo.Info,
            QolKeepItemsInCarInfo.Info,
            QolTorchInfo.Info,
            QolPaintWholeCarInfo.Info,
            QolBatteryWhileEngineRunsInfo.Info,
            QolHornNeverBreaksInfo.Info,
            QolHeadlightRepairInfo.Info,
            QolWipersNeverStickInfo.Info,
            QolDoorNeverSticksInfo.Info,
            QolNoWindowCracksInfo.Info,
            QolJackOnBricksInfo.Info,
            QolPushTurnedInfo.Info,
            QolDurabilityDecimalsInfo.Info,
            QolFuelDecimalsInfo.Info,
            QolRefillPetrolInfo.Info,
            QolRefillWaterInfo.Info,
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
            FixFordFenceInfo.Info,
            FixBorderWindowInfo.Info,
            FixStolenGoodsSaveInfo.Info,
            FixKeyInHandInfo.Info,
            FixUnpaidGoodsInfo.Info,
            FixReturnedGoodsInfo.Info,
            FixOddDigitsInfo.Info,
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
            FixEconomyState6Info.Info,
            FixBannedGoodsInfo.Info,
            FixMotelSignInfo.Info,
            FixMorningNewspaperInfo.Info,
            FixUnpaidItemsInfo.Info,
            FixEmptyTankInfo.Info,
            FixTyreCleaningInfo.Info,
            FixMenuClicksInfo.Info,
            FixFreeMouseInfo.Info,
            FixMonitorChoiceInfo.Info,
            FixUncleHeadInfo.Info,
            FixUncleCrashInfo.Info,
            FixUncleStoryInfo.Info,
            FixUncleShopStopInfo.Info,
            FixUncleSilentInfo.Info,
            FixUncleRoomDoorInfo.Info,
            FixReturnHomeInfo.Info,
            FixBorderFineSpeechInfo.Info,
            FixBorderEverySlotInfo.Info,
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
            BigHardModeInfo.Info,
            BigBorderAlwaysSearchInfo.Info,
            BigBorderGroundSearchInfo.Info,
            BigBorderBarrierSpeedInfo.Info,
            BigBorderCloseBehindInfo.Info,
            BigBorderZoneInfo.Info,
            BigBorderBoxesInfo.Info,
            BigHardUnpaidCrowbarInfo.Info,
            BigHardUnpaidJackInfo.Info,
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
