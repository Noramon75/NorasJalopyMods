using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // Hard mode's mod rules per level (BigHardModeRules) through the catalog's lock rule.
    public class BigHardModeRulesTests
    {
        static ModCatalog Catalog => ModCatalog.Current;

        static ModSettings At(string level, IEnumerable<string> selected = null, IDictionary<string, string> choices = null, bool allowAll = false)
        {
            var c = new Dictionary<string, string>(choices ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            if (level != null) { c[ModKeys.HardMode] = level; }
            return new ModSettings(selected ?? new string[0], false, c, hardModeAllowAll: allowAll);
        }

        static ModSettings On(string level)
        {
            ModSettings result;
            Assert.Null(At(null).WithLockedOff(Catalog, ModKeys.HardMode, level, out result));
            return result;
        }

        [Fact]
        public void Every_mod_not_allowed_is_locked_in_both_levels()
        {
            foreach (string level in new[] { BigHardModeRules.Hard, BigHardModeRules.HardPlus })
            {
                var settings = At(level);
                foreach (var mod in Catalog.Mods.Where(m => m.Key != ModKeys.HardMode))
                {
                    bool allowed = BigHardModeRules.AllowedKeys.Contains(mod.Key) || BigHardModeRules.Required(level).Contains(mod.Key) || Catalog.IsBundledFix(mod.Key)
                        || (level == BigHardModeRules.Hard && BigHardModeRules.HardOnlyKeys.Contains(mod.Key));
                    Assert.True(allowed == (Catalog.LockedBy(mod.Key, settings) == null), level + " " + mod.Key);
                }
            }
        }

        [Fact]
        public void Time_trial_and_the_cheats_are_locked()
        {
            var settings = At(BigHardModeRules.Hard);
            Assert.Equal("Hard mode is on.", Catalog.BlockReason(ModKeys.TimeTrial, settings));
            Assert.Equal("Hard mode is on.", Catalog.BlockReason(ModKeys.InfiniteMoney, settings));
            Assert.Null(Catalog.BlockReason(ModKeys.PreCompile, settings));
            Assert.Null(Catalog.BlockReason(ModKeys.SuperCleaner, settings));
            Assert.Null(Catalog.BlockReason(Catalog.FixKeys[0], settings));
        }

        [Fact]
        public void Hard_only_mods_are_locked_in_Hard_plus()
        {
            Assert.Null(Catalog.LockedBy(ModKeys.HeadlightRepair, At(BigHardModeRules.Hard)));
            Assert.Equal(ModKeys.HardMode, Catalog.LockedBy(ModKeys.HeadlightRepair, At(BigHardModeRules.HardPlus)).Key);
            Assert.Equal(ModKeys.HardMode, Catalog.LockedBy(ModKeys.CameraHud, At(BigHardModeRules.HardPlus)).Key);
        }

        [Fact]
        public void Switching_on_turns_locked_mods_off_and_required_ones_on()
        {
            var start = At(null, new[] { ModKeys.InfiniteMoney, ModKeys.TimeTrial, ModKeys.RealisticOil, ModKeys.SuperCleaner });
            ModSettings hard;
            Assert.Null(start.WithLockedOff(Catalog, ModKeys.HardMode, BigHardModeRules.Hard, out hard));
            Assert.DoesNotContain(ModKeys.InfiniteMoney, hard.Selected);
            Assert.DoesNotContain(ModKeys.TimeTrial, hard.Selected);
            Assert.Contains(ModKeys.SuperCleaner, hard.Selected);
            Assert.All(BigHardModeRules.RequiredKeys, k => Assert.Contains(k, hard.Selected));
            Assert.False(hard.IsActive(Catalog.Find(ModKeys.AutoRoute)));
            Assert.Equal("required by Hard mode.", Catalog.RequiredBy(ModKeys.NarrowTrade, hard));
            Assert.Empty(Catalog.Violations(hard));
        }

        // S.C.R.E.W. Bugs is required in both levels: every bundled fix goes on and stays on.
        [Fact]
        public void The_bundled_fixes_are_required_in_both_levels()
        {
            foreach (string level in new[] { BigHardModeRules.Hard, BigHardModeRules.HardPlus })
            {
                var on = On(level);
                Assert.All(Catalog.FixKeys, k => Assert.Contains(k, on.Selected));
                Assert.All(Catalog.FixKeys, k => Assert.Equal("required by Hard mode.", Catalog.RequiredBy(k, on)));
                // Among them the fix that keeps the uncle's story from being skipped.
                Assert.Equal("required by Hard mode.", Catalog.RequiredBy(ModKeys.UncleStoryFix, on));
                Assert.DoesNotContain(ModKeys.PreCompile, on.Selected);
                Assert.Null(Catalog.RequiredBy(ModKeys.PreCompile, on));
                // The bundle cannot be switched off (the in-game menus say "Not changed: ..."); Pre-compile can.
                ModSettings off;
                Assert.Equal("required by Hard mode.", on.With(Catalog, Catalog.FixKeys[0], "0", out off));
                Assert.Null(on.With(Catalog, ModKeys.PreCompile, "1", out off));
            }
        }

        [Fact]
        public void Route_reroll_is_allowed_and_automatic_route_selection_locked_in_both_levels()
        {
            foreach (string level in new[] { BigHardModeRules.Hard, BigHardModeRules.HardPlus })
            {
                var on = On(level);
                Assert.Null(Catalog.LockedBy(ModKeys.RerollRoutes, on));
                Assert.Null(Catalog.RequiredBy(ModKeys.RerollRoutes, on));
                Assert.Equal(ModKeys.HardMode, Catalog.LockedBy(ModKeys.AutoRoute, on).Key);
                Assert.Null(Catalog.RequiredBy(ModKeys.AutoRoute, on));
            }
        }

        [Fact]
        public void Hard_to_Hard_plus_turns_off_the_hard_only_mods()
        {
            ModSettings withLights, plus;
            Assert.Null(On(BigHardModeRules.Hard).With(Catalog, ModKeys.HeadlightRepair, "1", out withLights));
            Assert.NotNull(withLights.With(Catalog, ModKeys.HardMode, BigHardModeRules.HardPlus, out _));
            Assert.Null(withLights.WithLockedOff(Catalog, ModKeys.HardMode, BigHardModeRules.HardPlus, out plus));
            Assert.DoesNotContain(ModKeys.HeadlightRepair, plus.Selected);
            Assert.Empty(Catalog.Violations(plus));
        }

        [Fact]
        public void Hard_plus_to_Hard_directly()
        {
            ModSettings hard;
            // The Hard+ parts are locked in Hard: a plain switch is refused, the switch that turns locked mods off goes through.
            Assert.NotNull(On(BigHardModeRules.HardPlus).With(Catalog, ModKeys.HardMode, BigHardModeRules.Hard, out _));
            Assert.Null(On(BigHardModeRules.HardPlus).WithLockedOff(Catalog, ModKeys.HardMode, BigHardModeRules.Hard, out hard));
            Assert.Equal(BigHardModeRules.Hard, hard.Choices[ModKeys.HardMode]);
            Assert.All(BigHardModeRules.HardPlusRequiredKeys, k => Assert.DoesNotContain(k, hard.Selected));
            Assert.Empty(Catalog.Violations(hard));
        }

        [Fact]
        public void Laika_shop_in_Berlin_only_closed_or_after_Turkey()
        {
            var hard = On(BigHardModeRules.Hard);
            ModSettings result;
            Assert.Null(hard.With(Catalog, ModKeys.LaikaBerlin, "turkey", out result));
            Assert.Equal("Hard mode is on.", hard.With(Catalog, ModKeys.LaikaBerlin, "always", out _));
            Assert.Equal(ModKeys.HardMode, Catalog.LimitedBy(ModKeys.LaikaBerlin, hard).Key);
            Assert.Null(Catalog.LockedBy(ModKeys.LaikaBerlin, result));

            var open = At(null, null, new Dictionary<string, string> { [ModKeys.LaikaBerlin] = "always" });
            Assert.Equal(new[] { ModKeys.LaikaBerlin }, Catalog.LockedOn(ModKeys.HardMode, open, BigHardModeRules.Hard).Select(m => m.Key));
            Assert.Null(open.WithLockedOff(Catalog, ModKeys.HardMode, BigHardModeRules.Hard, out result));
            Assert.Equal("game", result.Choice(Catalog.Find(ModKeys.LaikaBerlin)));
            Assert.Contains(Catalog.Violations(At(BigHardModeRules.Hard, BigHardModeRules.RequiredKeys, new Dictionary<string, string> { [ModKeys.LaikaBerlin] = "always" })),
                v => v.Contains("is not allowed while Hard mode is on"));
        }

        [Fact]
        public void Switching_on_always_asks_but_a_level_change_does_not()
        {
            var off = At(null, BigHardModeRules.RequiredKeys.Concat(Catalog.FixKeys));
            Assert.False(Catalog.ChangesOthers(ModKeys.HardMode, off, BigHardModeRules.Hard));
            Assert.True(Catalog.AsksOnSwitchOn(ModKeys.HardMode, off, BigHardModeRules.Hard));
            Assert.True(AutoPauseModMenuRules.Asks(Catalog, Catalog.Find(ModKeys.HardMode), off, BigHardModeRules.Hard));
            Assert.False(AutoPauseModMenuRules.Asks(Catalog, Catalog.Find(ModKeys.HardMode), On(BigHardModeRules.Hard), BigHardModeRules.HardPlus));
            Assert.StartsWith("Hard mode resets the Laika, its cargo, your money and home storage, and the story", ModCatalog.LockQuestion(Catalog.Find(ModKeys.HardMode)));
        }

        // The in-game menus never change Hard mode, in any direction; the app does.
        [Fact]
        public void The_in_game_menus_cannot_change_Hard_mode()
        {
            var mod = Catalog.Find(ModKeys.HardMode);
            Assert.True(mod.AppSetOnly);
            Assert.Equal(AutoPauseModMenuRules.AppSetOnlyText, AutoPauseModMenuRules.Blocked(Catalog, mod, At(null, BigHardModeRules.RequiredKeys)));
            Assert.Equal(AutoPauseModMenuRules.AppSetOnlyText, AutoPauseModMenuRules.Blocked(Catalog, mod, On(BigHardModeRules.Hard)));
            Assert.Equal(AutoPauseModMenuRules.AppSetOnlyText, AutoPauseModMenuRules.Blocked(Catalog, mod, On(BigHardModeRules.HardPlus)));
            Assert.False(Catalog.Find(ModKeys.TimeTrial).AppSetOnly);
            Assert.DoesNotContain(Catalog.Mods, m => m.AppSetOnly && m.Key != ModKeys.HardMode);
        }

        [Fact]
        public void The_debug_option_lifts_only_Hard_mode()
        {
            var lifted = At(BigHardModeRules.HardPlus, new[] { ModKeys.InfiniteMoney }, allowAll: true);
            Assert.Null(Catalog.LockedBy(ModKeys.InfiniteMoney, lifted));
            Assert.Empty(Catalog.Violations(lifted));
            Assert.False(Catalog.AsksOnSwitchOn(ModKeys.HardMode, At(null, allowAll: true), BigHardModeRules.Hard));
            var trial = new ModSettings(new[] { ModKeys.TimeTrial, ModKeys.RealisticOil }, false, hardModeAllowAll: true);
            Assert.Equal("Time trial is on.", Catalog.BlockReason(ModKeys.InfiniteMoney, trial));
            var values = SettingsFormat.Parse(new[] { ModKeys.HardModeAllowAll + "=1" });
            Assert.False(ModSettings.FromValues(values, Catalog).HardModeAllowAll);
            Assert.True(ModSettings.FromValues(values, Catalog, devOptions: true).HardModeAllowAll);
            Assert.DoesNotContain(ModKeys.HardModeAllowAll, At(null).Format(Catalog));
        }

        [Fact]
        public void Time_trial_keeps_its_own_rules()
        {
            var trial = new ModSettings(new[] { ModKeys.TimeTrial, ModKeys.RealisticOil }, false);
            Assert.Equal("Time trial is on.", Catalog.BlockReason(ModKeys.InfiniteMoney, trial));
            Assert.Null(Catalog.BlockReason(ModKeys.HardMode, trial));
            Assert.Null(Catalog.BlockReason(ModKeys.ViewDistance, trial));
            Assert.False(Catalog.Find(ModKeys.TimeTrial).Rule.Enforced);
        }

        [Fact]
        public void A_hand_edited_file_is_enforced()
        {
            var values = SettingsFormat.Parse(new[] { ModKeys.HardMode + "=hardplus", ModKeys.InfiniteMoney + "=1", ModKeys.LaikaBerlin + "=always", ModKeys.HeadlightRepair + "=1", ModKeys.SuperCleaner + "=1" });
            var changed = Catalog.Enforce(values, false);
            var s = ModSettings.FromValues(values, Catalog);
            Assert.DoesNotContain(ModKeys.InfiniteMoney, s.Selected);
            Assert.DoesNotContain(ModKeys.HeadlightRepair, s.Selected);
            Assert.Contains(ModKeys.SuperCleaner, s.Selected);
            Assert.Equal("game", s.Choice(Catalog.Find(ModKeys.LaikaBerlin)));
            Assert.False(s.IsActive(Catalog.Find(ModKeys.AutoRoute)));
            Assert.All(BigHardModeRules.RequiredKeys, k => Assert.Contains(k, s.Selected));
            Assert.Contains(ModKeys.InfiniteMoney, changed);
            Assert.Empty(Catalog.Violations(s));

            var trial = SettingsFormat.Parse(new[] { ModKeys.TimeTrial + "=1", ModKeys.InfiniteMoney + "=1" });
            Assert.Empty(Catalog.Enforce(trial, false));
            var lifted = SettingsFormat.Parse(new[] { ModKeys.HardMode + "=hard", ModKeys.InfiniteMoney + "=1", ModKeys.HardModeAllowAll + "=1" });
            Assert.Empty(Catalog.Enforce(lifted, true));
            Assert.NotEmpty(Catalog.Enforce(lifted, false));
        }

        [Fact]
        public void Every_listed_key_is_a_mod()
        {
            foreach (string k in BigHardModeRules.AllowedKeys.Concat(BigHardModeRules.HardOnlyKeys).Concat(BigHardModeRules.RequiredKeys).Concat(BigHardModeRules.HardPlusRequiredKeys))
            {
                Assert.NotNull(Catalog.Find(k));
            }
            // The app's sign: on every mod Hard mode can lock, limit, or require, not on the free ones.
            Assert.True(Catalog.MayLock(ModKeys.InfiniteMoney));
            Assert.True(Catalog.MayLock(ModKeys.HeadlightRepair));
            Assert.True(Catalog.MayLock(ModKeys.LaikaBerlin));
            Assert.True(Catalog.MayLock(ModKeys.MoneyCents));
            Assert.False(Catalog.MayLock(ModKeys.LaikaDriver));
        }

        static readonly string[] BorderKeys =
        {
            ModKeys.BorderAlwaysSearch, ModKeys.BorderGroundSearch, ModKeys.BorderBarrierSpeed, ModKeys.BorderCloseBehind, ModKeys.BorderZone,
        };

        static readonly string[] DebugKeys = BorderKeys.Concat(BigHardModeRules.HardPlusRequiredKeys).Concat(new[] { ModKeys.BorderBoxes }).ToArray();

        // The parts of the border control and of Hard+: mods of their own, usable only with Hard mode, required (the border parts in
        // both levels, the Hard+ parts in Hard+), shown only in the debug console build (the tab Debug).
        [Fact]
        public void The_border_control_parts_go_with_Hard_mode_and_only_the_debug_build_shows_them()
        {
            foreach (string key in DebugKeys)
            {
                var mod = Catalog.Find(key);
                Assert.Equal(ModTab.Debug, mod.Tab);
                Assert.Equal("Hard mode", mod.Category);
                Assert.Equal(ModKeys.HardMode, mod.OnlyWith);
                Assert.True(mod.DebugOnly);
                Assert.False(mod.HasOptions);
                Assert.False(string.IsNullOrEmpty(mod.Help));
                Assert.Equal("only with Hard mode.", Catalog.BlockReason(key, At(null)));
                // The display of the boxes is only usable with Hard mode; Hard mode neither requires nor locks it.
                Assert.Equal(key != ModKeys.BorderBoxes, Catalog.MayLock(key));
            }
            Assert.Equal(new[] { ModKeys.HardMode }, Catalog.Mods.Where(m => m.DebugOnly).Select(m => m.OnlyWith).Distinct());
            foreach (bool inGame in new[] { false, true })
            {
                var release = new ModView(Catalog, inGame).Tabs.SelectMany(t => t.Categories).SelectMany(c => c.Mods).Select(m => m.Key).ToList();
                Assert.Empty(release.Intersect(DebugKeys));
                var view = new ModView(Catalog, inGame, debugBuild: true);
                var big = view.Tabs.Single(t => t.Tab == ModTab.BigMods);
                var debug = view.Tabs.Single(t => t.Tab == ModTab.Debug).Categories.Single();
                Assert.Equal(DebugKeys.OrderBy(k => Catalog.Find(k).Name, StringComparer.OrdinalIgnoreCase), debug.Mods.Select(m => m.Key));
                var world = big.Categories.Single(c => c.Name == "World");
                Assert.Contains(world.Mods, m => m.Key == ModKeys.HardMode);
                Assert.Empty(debug.SelectAllKeys);
                Assert.Empty(world.SelectAllKeys.Intersect(DebugKeys));
                Assert.DoesNotContain(big.Categories.SelectMany(c => c.Mods), m => DebugKeys.Contains(m.Key));
            }
        }

        [Fact]
        public void Autobahn_traffic_is_free_in_both_levels()
        {
            foreach (string level in new[] { BigHardModeRules.Hard, BigHardModeRules.HardPlus })
            {
                var s = At(level, BigHardModeRules.Required(level).Concat(Catalog.FixKeys));
                Assert.DoesNotContain(ModKeys.AutobahnTraffic, s.Selected);
                Assert.Null(Catalog.RequiredBy(ModKeys.AutobahnTraffic, s));
                Assert.Null(Catalog.LockedBy(ModKeys.AutobahnTraffic, s));
                Assert.Empty(Catalog.Violations(s));
            }
        }

        [Fact]
        public void The_Hard_plus_parts_are_on_and_kept_in_Hard_plus_and_locked_in_Hard()
        {
            var plus = On(BigHardModeRules.HardPlus);
            var hard = On(BigHardModeRules.Hard);
            foreach (string key in BigHardModeRules.HardPlusRequiredKeys)
            {
                Assert.Contains(key, plus.Selected);
                Assert.Equal("required by Hard mode.", Catalog.RequiredBy(key, plus));
                Assert.DoesNotContain(key, hard.Selected);
                Assert.Equal(ModKeys.HardMode, Catalog.LockedBy(key, hard).Key);
                Assert.Null(Catalog.RequiredBy(key, hard));
                Assert.Empty(Catalog.Violations(plus));
            }
        }

        [Fact]
        public void The_border_control_parts_are_on_with_Hard_mode_and_off_without_it()
        {
            foreach (string level in new[] { BigHardModeRules.Hard, BigHardModeRules.HardPlus })
            {
                var on = On(level);
                Assert.All(BorderKeys, k => Assert.Contains(k, on.Selected));
                Assert.All(BorderKeys, k => Assert.Equal("required by Hard mode.", Catalog.RequiredBy(k, on)));
                ModSettings off;
                Assert.Null(on.With(Catalog, ModKeys.HardMode, "game", out off));
                Assert.Empty(off.Selected.Intersect(BorderKeys));
                Assert.Empty(Catalog.Violations(off));
            }
            // With the debug option the rule is lifted: they can be switched off, but only with Hard mode on.
            var lifted = At(BigHardModeRules.Hard, BorderKeys, allowAll: true);
            ModSettings one;
            Assert.Null(lifted.With(Catalog, ModKeys.BorderZone, "0", out one));
            Assert.DoesNotContain(ModKeys.BorderZone, one.Selected);
            Assert.Null(Catalog.RequiredBy(ModKeys.BorderZone, lifted));
        }

        [Fact]
        public void A_hand_edited_file_gets_the_border_control_parts_right()
        {
            var hard = SettingsFormat.Parse(new[] { ModKeys.HardMode + "=hard", ModKeys.BorderZone + "=0" });
            Assert.Contains(ModKeys.BorderZone, Catalog.Enforce(hard, false));
            Assert.All(BorderKeys, k => Assert.Contains(k, ModSettings.FromValues(hard, Catalog).Selected));
            foreach (bool allowAll in new[] { false, true })
            {
                var off = SettingsFormat.Parse(new[] { ModKeys.BorderZone + "=1", ModKeys.BorderAlwaysSearch + "=1", ModKeys.HardModeAllowAll + "=" + (allowAll ? "1" : "0") });
                var changed = Catalog.Enforce(off, true);
                Assert.Equal(new[] { ModKeys.BorderAlwaysSearch, ModKeys.BorderZone }, changed.OrderBy(k => k));
                Assert.Empty(ModSettings.FromValues(off, Catalog, true).Selected.Intersect(BorderKeys));
            }
            // Other mods usable only with another one are left to their own checks (Uncle knows it all).
            var radio = SettingsFormat.Parse(new[] { ModKeys.RadioUncle + "=1" });
            Assert.Empty(Catalog.Enforce(radio, false));
        }

        [Fact]
        public void The_searches_conflict_with_No_border_search_and_Hard_mode_names_Bootlegger()
        {
            Assert.Contains(Catalog.ConflictsWith(ModKeys.BorderAlwaysSearch), c => c.Key.Key == ModKeys.NoBorderSearch);
            Assert.Contains(Catalog.ConflictsWith(ModKeys.BorderGroundSearch), c => c.Key.Key == ModKeys.NoBorderSearch);
            // A release build shows neither search, so Car search is skipped names no conflict there.
            Assert.Equal(2, Catalog.ConflictsWith(ModKeys.NoBorderSearch).Count);
            Assert.Empty(Catalog.ConflictsWith(ModKeys.NoBorderSearch, false));
            // With Hard mode and its searches on, the reason names Hard mode.
            Assert.Contains("Hard mode", Catalog.BlockReason(ModKeys.NoBorderSearch, new[] { ModKeys.HardMode, ModKeys.BorderAlwaysSearch }));
            Assert.Equal("Prevents: Bootlegger", Catalog.Find(ModKeys.HardMode).Achievements);
            Assert.Equal("Prevents: Bootlegger", Catalog.Find(ModKeys.BorderAlwaysSearch).Achievements);
        }
    }
}
