using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class AutoPauseModMenuRulesTests
    {
        static readonly ModCatalog Catalog = ModCatalog.Current;
        static readonly ModView View = new ModView(Catalog);

        static ModSettings With(params string[] keyValues)
        {
            var values = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < keyValues.Length; i += 2) { values[keyValues[i]] = keyValues[i + 1]; }
            return ModSettings.FromValues(values, Catalog);
        }

        [Fact]
        public void Every_mod_of_an_area_but_the_fixes_is_on_its_pages_once_and_no_column_is_too_long()
        {
            foreach (ModViewTab tab in View.Tabs)
            {
                var pages = AutoPauseModMenuRules.Pages(tab, 19, 2);
                Assert.All(pages, p => Assert.InRange(p.Count, 1, 2));
                Assert.All(pages.SelectMany(p => p), c => Assert.InRange(c[c.Count - 1].Row + 1, 1f, 19f));
                var mods = pages.SelectMany(p => p).SelectMany(c => c).Where(i => i.Kind == ModMenuItemKind.Mod).Select(i => i.Mod.Key).ToList();
                Assert.Equal(tab.Categories.SelectMany(c => c.Mods).Where(m => !tab.IsSwitchless(m)).Select(m => m.Key), mods);
            }
        }

        [Fact]
        public void A_column_starts_with_a_header_and_a_slider_follows_its_switch()
        {
            foreach (var column in View.Tabs.SelectMany(t => AutoPauseModMenuRules.Pages(t, 19, 2)).SelectMany(p => p))
            {
                Assert.Equal(ModMenuItemKind.Header, column[0].Kind);
                Assert.NotEqual(ModMenuItemKind.Header, column[column.Count - 1].Kind);
                for (int i = 0; i < column.Count; i++)
                {
                    if (column[i].Kind == ModMenuItemKind.Slider) { Assert.Same(column[i].Mod, column[i - 1].Mod); }
                }
            }
        }

        [Fact]
        public void The_fixes_are_one_category_with_only_their_switch_below_its_header()
        {
            ModViewTab fixes = View.Tabs.Single(t => t.Tab == ModTab.Fix);
            Assert.Equal(Catalog.FixKeys.OrderBy(k => k), fixes.SelectAllKeys.OrderBy(k => k));
            ModViewCategory group = fixes.Categories.Single(c => c.Name == ModView.FixesCategory);
            Assert.Equal(Catalog.FixKeys.OrderBy(k => k), group.Mods.Select(m => m.Key).OrderBy(k => k));
            Assert.Equal(group.Mods.Select(m => m.Key).OrderBy(k => k), group.SelectAllKeys.OrderBy(k => k));
            Assert.DoesNotContain(fixes.Categories.Where(c => c != group).SelectMany(c => c.Mods), m => Catalog.IsBundledFix(m.Key));
            var items = AutoPauseModMenuRules.Pages(fixes, 19, 2).SelectMany(p => p).SelectMany(c => c).ToList();
            int row = items.FindIndex(i => i.Kind == ModMenuItemKind.SelectAll);
            Assert.Equal("BUGS", items[row - 1].Header);
            Assert.Single(items, i => i.Kind == ModMenuItemKind.SelectAll);
            // No row per fix: switching one shows nothing in the game; the app lists them.
            Assert.DoesNotContain(items, i => i.Mod != null && Catalog.IsBundledFix(i.Mod.Key));
            Assert.All(View.Tabs.Where(t => t.Tab != ModTab.Fix), t => Assert.Empty(t.SelectAllKeys));

            ModSettings none = With();
            Assert.Equal("S.C.R.E.W. Bugs: Off", AutoPauseModMenuRules.SelectAllText(fixes, none));
            Assert.Equal("1", AutoPauseModMenuRules.SelectAllNext(fixes, none));
            ModSettings all;
            Assert.Null(none.With(Catalog, fixes.SelectAllKeys[0], "1", out all));
            Assert.Equal("S.C.R.E.W. Bugs: On", AutoPauseModMenuRules.SelectAllText(fixes, all));
            Assert.Equal("0", AutoPauseModMenuRules.SelectAllNext(fixes, all));
            var partly = new ModSettings(new[] { fixes.SelectAllKeys[0] }, false);
            Assert.Equal("S.C.R.E.W. Bugs: Partly", AutoPauseModMenuRules.SelectAllText(fixes, partly));
        }

        [Fact]
        public void A_fix_that_helps_an_achievement_shows_a_green_marker()
        {
            string odometer = AutoPauseModMenuRules.RowText(Catalog.Find(ModKeys.OdometerFix), With(), false);
            Assert.Contains("[70d070](achievement)[-]", odometer);
            string horn = AutoPauseModMenuRules.RowText(Catalog.Find(ModKeys.HornNeverBreaks), With(), false);
            Assert.Contains("[ff7070](achievement)[-]", horn);
        }

        [Fact]
        public void A_header_below_other_rows_has_half_a_row_above_it()
        {
            foreach (var column in View.Tabs.SelectMany(t => AutoPauseModMenuRules.Pages(t, 19, 2)).SelectMany(p => p))
            {
                Assert.Equal(0f, column[0].Row);
                for (int i = 1; i < column.Count; i++)
                {
                    float step = column[i].Kind == ModMenuItemKind.Header ? 1f + AutoPauseModMenuRules.HeaderGap : 1f;
                    Assert.Equal(column[i - 1].Row + step, column[i].Row);
                }
            }
        }

        [Fact]
        public void A_category_longer_than_a_column_goes_on_under_its_header()
        {
            ModViewTab cheats = View.Tabs.Single(t => t.Tab == ModTab.Cheats);
            var columns = AutoPauseModMenuRules.Pages(cheats, 4, 2).SelectMany(p => p).ToList();
            Assert.All(columns, c => Assert.InRange(c[c.Count - 1].Row + 1, 2f, 4f));
            string wear = cheats.Categories.Single(c => c.Mods.Any(m => m.Key == ModKeys.NoWearParts)).Name.ToUpperInvariant();
            Assert.True(columns.Count(c => c[0].Header == wear) >= 2);
        }

        [Fact]
        public void Values_read_like_the_app_shows_them()
        {
            ModSettings none = With();
            Assert.Equal("Off", AutoPauseModMenuRules.Value(Catalog.Find(ModKeys.InsertKey), none));
            Assert.Equal("On", AutoPauseModMenuRules.Value(Catalog.Find(ModKeys.InsertKey), With(ModKeys.InsertKey, "1")));
            // Inverted: the weather switch is on while its key is not set.
            Assert.Equal("On", AutoPauseModMenuRules.Value(Catalog.Find(ModKeys.WeatherNoSun), none));
            Assert.Equal("Off", AutoPauseModMenuRules.Value(Catalog.Find(ModKeys.WeatherNoSun), With(ModKeys.WeatherNoSun, "1")));
            Assert.Equal("Off", AutoPauseModMenuRules.Value(Catalog.Find(ModKeys.FixedTime), none));
            Assert.Equal("18:00", AutoPauseModMenuRules.Value(Catalog.Find(ModKeys.FixedTime), With(ModKeys.FixedTime, "18")));
            ModInfo scrap = Catalog.Find(ModKeys.ScrapyardParts);
            Assert.Equal(scrap.Options[0].Label, AutoPauseModMenuRules.Value(scrap, none));
        }

        [Fact]
        public void A_click_flips_a_switch_cycles_three_positions_and_switches_the_hour()
        {
            Assert.Equal("1", AutoPauseModMenuRules.NextValue(Catalog.Find(ModKeys.InsertKey), With(), 13));
            Assert.Equal("0", AutoPauseModMenuRules.NextValue(Catalog.Find(ModKeys.InsertKey), With(ModKeys.InsertKey, "1"), 13));
            ModInfo scrap = Catalog.Find(ModKeys.ScrapyardParts);
            var seen = new List<string>();
            ModSettings s = With();
            for (int i = 0; i < 3; i++)
            {
                string next = AutoPauseModMenuRules.NextValue(scrap, s, 0);
                seen.Add(next);
                s = With(ModKeys.ScrapyardParts, next);
            }
            Assert.Equal(scrap.Options.OrderBy(o => o.Position).Skip(1).Select(o => o.Value).Concat(new[] { scrap.Options.Single(o => o.Position == 0).Value }), seen);
            ModInfo time = Catalog.Find(ModKeys.FixedTime);
            Assert.Equal("12", AutoPauseModMenuRules.NextValue(time, With(), 13));
            Assert.Equal("game", AutoPauseModMenuRules.NextValue(time, With(ModKeys.FixedTime, "18"), 13));
            Assert.Equal(19, AutoPauseModMenuRules.ListIndex(time, With(ModKeys.FixedTime, "18")));
        }

        [Fact]
        public void Blocked_rows_give_the_app_s_reasons()
        {
            ModSettings slope = With(ModKeys.SlopeAssist, "1");
            Assert.StartsWith("Not possible because ", AutoPauseModMenuRules.Blocked(Catalog, Catalog.Find(ModKeys.HighAcceleration), slope));
            Assert.Null(AutoPauseModMenuRules.Blocked(Catalog, Catalog.Find(ModKeys.SlopeAssist), slope));
            ModSettings wrecks = With(ModKeys.WreckParts, "1", ModKeys.WreckBootFix, "1");
            Assert.StartsWith("Cannot be switched off: required by ", AutoPauseModMenuRules.Blocked(Catalog, Catalog.Find(ModKeys.WreckBootFix), wrecks));
            // Keep-one: with three weathers off, the last one cannot be switched off.
            ModSettings weather = With(ModKeys.WeatherNoSun, "1", ModKeys.WeatherNoLightRain, "1", ModKeys.WeatherNoHeavyRain, "1");
            Assert.StartsWith("Cannot be switched off: ", AutoPauseModMenuRules.Blocked(Catalog, Catalog.Find(ModKeys.WeatherNoFog), weather));
        }

        [Fact]
        public void Only_later_changes_get_a_marker()
        {
            Assert.Null(AutoPauseModMenuRules.AppliesMarker(ModApplies.Now));
            Assert.Equal("(next load)", AutoPauseModMenuRules.AppliesMarker(ModApplies.NextScene));
            Assert.Equal("(new places)", AutoPauseModMenuRules.AppliesMarker(ModApplies.NextGeneration));
        }

        [Fact]
        public void Without_sliders_a_switch_with_a_list_takes_one_row()
        {
            foreach (ModViewTab tab in View.Tabs)
            {
                var items = AutoPauseModMenuRules.Pages(tab, 22, 2, false).SelectMany(p => p).SelectMany(c => c).ToList();
                Assert.DoesNotContain(items, i => i.Kind == ModMenuItemKind.Slider);
                Assert.Equal(tab.Categories.SelectMany(c => c.Mods).Where(m => !tab.IsSwitchless(m)).Select(m => m.Key), items.Where(i => i.Kind == ModMenuItemKind.Mod).Select(i => i.Mod.Key));
            }
        }

        [Fact]
        public void A_list_s_entries_follow_its_options_and_the_game_s_reads_off()
        {
            ModInfo time = Catalog.Find(ModKeys.FixedTime);
            var items = AutoPauseModMenuRules.ListItems(time);
            Assert.Equal(time.Options.Count, items.Count);
            Assert.Equal("Off", items[0]);
            Assert.Equal("18:00", items[AutoPauseModMenuRules.ListIndex(time, With(ModKeys.FixedTime, "18"))]);
        }

        [Fact]
        public void Rows_show_markers_and_the_title_screen_drops_the_next_load_marker()
        {
            ModInfo time = Catalog.Find(ModKeys.FixedTime);
            string pause = AutoPauseModMenuRules.RowText(time, With(ModKeys.FixedTime, "18"), false);
            Assert.StartsWith("Time of day fixed [ffb000](!)[-]: 18:00", pause);
            Assert.Contains("(next load)", pause);
            Assert.DoesNotContain("(next load)", AutoPauseModMenuRules.RowText(time, With(), true));
            ModInfo generated = Catalog.Mods.First(m => m.Applies == ModApplies.NextGeneration);
            Assert.Contains("(new places)", AutoPauseModMenuRules.RowText(generated, With(), true));
            Assert.Contains("started or continued", AutoPauseModMenuRules.TitleAppliesText(ModApplies.Now));
            Assert.Contains("generates", AutoPauseModMenuRules.TitleAppliesText(ModApplies.NextGeneration));
        }

        [Fact]
        public void The_overview_counts_the_mods_set_differently_from_the_game()
        {
            ModViewTab qol = View.Tabs.Single(t => t.Tab == ModTab.QualityOfLife);
            int count = qol.Categories.Sum(c => c.Mods.Count);
            Assert.Equal("QoL: 1 of " + count + " active", AutoPauseModMenuRules.AreaText(qol, With(ModKeys.InsertKey, "1")));
        }

        [Fact]
        public void Switching_time_trial_on_asks_without_listing_the_mods()
        {
            var trial = Catalog.Find(ModKeys.TimeTrial);
            Assert.Empty(AutoPauseModMenuRules.TurnedOff(Catalog, trial, With(), "1"));
            var settings = With(ModKeys.NoWearTyres, "1", ModKeys.PriceInfo, "1");
            var off = AutoPauseModMenuRules.TurnedOff(Catalog, trial, settings, "1");
            Assert.Equal(new[] { ModKeys.NoWearTyres }, off.Select(m => m.Key));
            // It asks while it changes other mods (here also the oil it turns on), and not once nothing changes.
            Assert.True(AutoPauseModMenuRules.Asks(Catalog, trial, With(), "1"));
            Assert.False(AutoPauseModMenuRules.Asks(Catalog, trial, With(ModKeys.RealisticOil, "1"), "1"));
            Assert.True(AutoPauseModMenuRules.Asks(Catalog, trial, settings, "1"));
            Assert.Equal("Time trial may turn off some mods; turn it on? Click it again for yes.", AutoPauseModMenuRules.LockQuestion(trial));
        }

        [Fact]
        public void A_locked_mod_is_struck_through_while_time_trial_is_on()
        {
            var tyres = Catalog.Find(ModKeys.NoWearTyres);
            Assert.StartsWith("[s]Tyres do not wear out[/s]", AutoPauseModMenuRules.RowText(tyres, With(ModKeys.TimeTrial, "1"), false));
            Assert.DoesNotContain("[s]", AutoPauseModMenuRules.RowText(tyres, With(), false));
        }

        [Fact]
        public void A_locked_mod_shows_why_while_time_trial_is_on()
        {
            var tyres = Catalog.Find(ModKeys.NoWearTyres);
            Assert.Equal("Not possible because Time trial is on.", AutoPauseModMenuRules.Blocked(Catalog, tyres, With(ModKeys.TimeTrial, "1")));
            Assert.Null(AutoPauseModMenuRules.Blocked(Catalog, tyres, With()));
        }
    }
}
