using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core
{
    // All mods of this version, in display order. Keys are the mods.ini keys (ModKeys).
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
                foreach (var r in m.Requires)
                {
                    if (!keys.Contains(r)) { throw new ArgumentException($"{m.Key}: unknown requirement {r}"); }
                }
                if (m.Options.Count == 1) { throw new ArgumentException($"{m.Key}: a mod with options needs at least two"); }
                if (m.Options.Any(o => o.Position >= 0) && !(m.Options.Count == 3 && m.Options.Select(o => o.Position).OrderBy(p => p).SequenceEqual(new[] { 0, 1, 2 })))
                {
                    throw new ArgumentException($"{m.Key}: a three-way switch needs exactly the positions 0, 1, and 2");
                }
            }
        }

        public IReadOnlyList<ModInfo> Mods { get; }

        public ModInfo Find(string key) => Mods.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.OrdinalIgnoreCase));

        // Pre-compile game code, named in the app's hint at Start game.
        public ModInfo PreCompile => Find(ModKeys.PreCompile);

        // Why the mod cannot be selected together with the current selection, or null.
        public string BlockReason(string key, ICollection<string> selected)
        {
            var mod = Find(key);
            if (mod == null) { return null; }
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
            return null;
        }

        IEnumerable<ModInfo> KeepOneGroup(ModInfo mod) => Mods.Where(m => m.KeepOne != null && m.Category == mod.Category);

        // Why the mod has to stay on with the current settings ("required by <name>."), or null.
        public string RequiredBy(string key, ModSettings settings)
        {
            foreach (var m in Mods)
            {
                if (!settings.IsActive(m)) { continue; }
                if (m.Requires.Any(r => string.Equals(r, key, StringComparison.OrdinalIgnoreCase))) { return "required by " + m.Name + "."; }
            }
            return null;
        }

        // Every pair of selected mods that conflict, as "<name> + <name>: <reason>", and every
        // keep-one group that is selected completely, as "<category>: <reason>".
        public IList<string> Violations(ICollection<string> selected)
        {
            var result = new List<string>();
            foreach (var first in Mods.Where(m => m.KeepOne != null).GroupBy(m => m.Category).Select(g => g.First()))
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
                foreach (var r in m.Requires)
                {
                    if (!selected.Contains(r)) { result.Add($"{m.Name} needs {Find(r).Name}."); }
                }
            }
            return result;
        }

        // Notes shown at the top of a category box.
        public static IReadOnlyDictionary<string, string> CategoryNotes { get; } = new Dictionary<string, string>
        {
            ["Weather"] = "Choose which weather can occur when the game rolls the weather.",
        };

        // The entries come from the mods' .Patch.cs files (src/Game/<Entity>/X.Patch.cs).
        public static ModCatalog Current { get; } = new ModCatalog(new[]
        {
            FixWreckBootPatch.Info,
            FixPreCompilePatch.Info,
            QolPriceInfoPatch.Infos[0],
            QolPriceInfoPatch.Infos[1],
            QolDoorIconsPatch.Info,
            QolLootMarkersPatch.Info,
            QolInfoTextPatch.Info,
            QolExtraButtonsPatch.Info,
            QolMirrorPositionPatch.Info,
            QolCloseBootAndBonnetPatch.Info,
            QolCloseDoorsPatch.Info,
            QolLaikaDriverPatch.Info,
            QolCloseMapAfterRoutePatch.Info,
            QolInsertKeyPatch.Info,
            QolKeepItemsInCarPatch.Info,
            QolPaintWholeCarPatch.Info,
            QolBatteryWhileEngineRunsPatch.Info,
            QolRepairedPartsValuePatch.Info,
            QolSlopeAssistPatch.Info,
            QolMinUphillSpeedPatch.Info,
            QolAutoIgnitionPatch.Info,
            QolUncleRidesAlongPatch.Info,
            QolOdometerMapKmPatch.Info,
            FixOdometerPatch.Info,
            QolLaikaAllExtrasPatch.Info,
            QolLaikaMorePaintsPatch.Info,
            QolNoDoubleExtrasPatch.Info,
            QolMotelRoom1APatch.Info,
            QolFourTyresPerKindPatch.Info,
            QolBasketCollectsPatch.Info,
            QolAutoPassportPatch.Info,
            QolAutoPayFinesPatch.Info,
            QolAutoRoutePatch.Info,
            QolRouteInfoPatch.Info,
            QolBorderDriveOnPatch.Info,
            CheatInfiniteMoneyPatch.Info,
            CheatShopsBuyEverythingPatch.Info,
            CheatMotelGuestMoneyPatch.Info,
            CheatNoWearAndDrainPatch.Infos[0],
            CheatNoWearAndDrainPatch.Infos[1],
            CheatNoWearAndDrainPatch.Infos[2],
            CheatNoWearAndDrainPatch.Infos[3],
            CheatNoWearAndDrainPatch.Infos[4],
            CheatRepairKitUnlimitedPatch.Info,
            CheatTyreKitUnlimitedPatch.Info,
            CheatSuperRepairKitPatch.Info,
            CheatTyreKitAlwaysRepairsPatch.Info,
            CheatSpongeUnlimitedPatch.Info,
            CheatSuperCleanerPatch.Info,
            CheatCarNeverDirtyPatch.Info,
            CheatScrapyardPartsPatch.Info,
            CheatWreckPartsPatch.Info,
            CheatOpenDoorsPatch.Info,
            CheatScrapyardGatePatch.Info,
            CheatLaikaBerlinPatch.Info,
            CheatNoBorderSearchPatch.Info,
            CheatNoBorderFinesPatch.Info,
            CheatNoIllegalGoodsPatch.Info,
            CheatIgnoreStolenGoodsPatch.Info,
            CheatNoKarmaPatch.Info,
            CheatHighAccelerationPatch.Info,
            CheatNoAirTiltPatch.Info,
            CheatWeightlessItemsPatch.Info,
            CheatWeatherPatch.Infos[0],
            CheatWeatherPatch.Infos[1],
            CheatWeatherPatch.Infos[2],
            CheatWeatherPatch.Infos[3],
            GfxThirdPersonPatch.Info,
            GfxViewDistancePatch.Info,
            GfxNoCarParticlesPatch.Info,
            GfxRemoveBackSeatBundlePatch.Info,
            GfxSilentAlarmClockPatch.Info,
            GfxMotelNeighboursPatch.Info,
            GfxMenuRevvingPatch.Info,
            GfxFixedTimePatch.Info,
        });
    }
}
