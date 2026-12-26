using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace NorasJalopyMods.Core.Tests
{
    public class ModViewTests
    {
        static readonly ModView View = new ModView(ModCatalog.Current);

        [Fact]
        public void Shows_every_mod_once_in_tab_order()
        {
            // The release view leaves out the mods of the debug console build (ModInfo.DebugOnly).
            var shown = View.Tabs.SelectMany(t => t.Categories).SelectMany(c => c.Mods).Select(m => m.Key).ToList();
            var release = ModCatalog.Current.Mods.Where(m => !m.DebugOnly).ToList();
            Assert.Equal(release.Count, shown.Count);
            Assert.Equal(release.Select(m => m.Key).OrderBy(k => k), shown.OrderBy(k => k));
            var debug = new ModView(ModCatalog.Current, debugBuild: true).Tabs.SelectMany(t => t.Categories).SelectMany(c => c.Mods).Select(m => m.Key).ToList();
            Assert.Equal(ModCatalog.Current.Mods.Select(m => m.Key).OrderBy(k => k), debug.OrderBy(k => k));
            Assert.Equal(new[] { ModTab.BigMods, ModTab.Fix, ModTab.QualityOfLife, ModTab.Economy, ModTab.Cheats, ModTab.Graphics, ModTab.Sound }, View.Tabs.Select(t => t.Tab));
            Assert.Equal(new[] { "Big Mods", "Stability & Fix", "QoL", "Economy", "Cheat", "Graphics", "Sound" }, View.Tabs.Select(t => t.Title));
        }

        [Fact]
        public void A_debug_only_mod_is_shown_only_in_the_debug_build()
        {
            var catalog = new ModCatalog(new[]
            {
                new ModInfo { Key = "Normal", Name = "Normal", Tab = ModTab.Sound, Category = "Radio" },
                new ModInfo { Key = "Hidden", Name = "Hidden", Tab = ModTab.Sound, Category = "Radio", DebugOnly = true },
            });
            foreach (bool inGame in new[] { false, true })
            {
                Assert.Equal(new[] { "Normal" }, new ModView(catalog, inGame).Tabs.Single().Categories.Single().Mods.Select(m => m.Key));
                Assert.Equal(new[] { "Hidden", "Normal" }, new ModView(catalog, inGame, debugBuild: true).Tabs.Single().Categories.Single().Mods.Select(m => m.Key));
            }
        }

        [Theory]
        [InlineData(new[] { 0, 0, 0 }, 0)]
        [InlineData(new[] { 2, 2, 2 }, 2)]
        [InlineData(new[] { 1, 1, 1 }, 1)]
        [InlineData(new[] { 0, 2, 2 }, 1)]
        [InlineData(new[] { 0, 1, 0 }, 1)]
        [InlineData(new int[0], 1)]
        public void Three_way_select_all_shows_left_or_right_only_when_all_agree(int[] positions, int shown)
        {
            Assert.Equal(shown, ModView.SelectAllPosition(positions));
        }

        [Fact]
        public void Shop_stock_has_a_three_way_select_all()
        {
            var categories = View.Tabs.SelectMany(t => t.Categories).ToList();
            ModViewCategory shops = categories.Single(c => c.Mods.Any(m => m.Key == ModKeys.ShopTyres));
            Assert.True(shops.ThreeWayAll);
            foreach (ModInfo mod in shops.Mods)
            {
                Assert.Equal(new[] { 0, 1, 2 }, new[] { 0, 1, 2 }.Select(p => mod.Options[ModView.PositionIndex(mod, p)].Position));
            }
            // A category with plain switches keeps its two-state "Select all".
            Assert.All(categories.Where(c => c.SelectAllKeys.Count > 0 && c.Mods.Any(m => !m.HasOptions)), c => Assert.False(c.ThreeWayAll));
        }

        [Fact]
        public void Pre_compile_comes_first_in_its_tab()
        {
            ModViewTab fix = View.Tabs.Single(t => t.Tab == ModTab.Fix);
            Assert.Equal(ModKeys.PreCompile, fix.Categories[0].Mods[0].Key);
        }

        [Fact]
        public void Categories_and_mods_are_alphabetical_apart_from_the_pinned_one_and_the_groups()
        {
            foreach (ModViewTab tab in View.Tabs)
            {
                var categories = tab.Categories.Where(c => c.Mods.All(m => m.Key != ModKeys.PreCompile)).Select(c => c.Name).ToList();
                Assert.Equal(categories.OrderBy(c => c, StringComparer.OrdinalIgnoreCase), categories);
                foreach (ModViewCategory category in tab.Categories)
                {
                    var names = category.Mods.Where(m => m.Key != ModKeys.PreCompile && m.KeepOne == null).Select(m => m.Name).ToList();
                    Assert.Equal(names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase), names);
                }
            }
        }

        [Fact]
        public void Road_and_weather_come_last_in_world_each_after_a_line()
        {
            ModViewCategory world = View.Tabs.Single(t => t.Tab == ModTab.Cheats).Categories.Single(c => c.Name == "World");
            var keys = world.Mods.Select(m => m.Key).ToList();
            int road = keys.IndexOf(ModKeys.RoadNoGood), weather = keys.IndexOf(ModKeys.WeatherNoSun);
            Assert.Equal(keys.Count - 7, road);
            Assert.Equal(keys.Count - 4, weather);
            Assert.Equal(new[] { road, weather }, world.Mods.Where(world.StartsBlock).Select(m => keys.IndexOf(m.Key)));
        }

        [Fact]
        public void Road_and_weather_have_a_heading_and_follow_the_game_ids()
        {
            ModViewCategory world = View.Tabs.Single(t => t.Tab == ModTab.Cheats).Categories.Single(c => c.Name == "World");
            // Road code 0 good, 1 poor, 2 bad; weather code 0 sun, 1 fog, 2 light rain, 3 heavy rain.
            Assert.Equal(new[] { "Road.NoGood", "Road.NoPoor", "Road.NoBad", "Weather.NoSun", "Weather.NoFog", "Weather.NoLightRain", "Weather.NoHeavyRain" },
                world.Mods.Where(m => m.KeepOne != null).Select(m => m.Key));
            Assert.Equal(new[] { "Road", "Weather" }, world.Mods.Select(world.GroupHeading).Where(h => h != null));
            Assert.Equal(new[] { "Good", "Poor", "Bad", "Sun", "Fog", "Light rain", "Heavy rain" }, world.Mods.Where(m => m.KeepOne != null).Select(ModView.Label));
            Assert.All(world.Mods.Where(m => m.KeepOne != null), m => Assert.False(string.IsNullOrEmpty(m.Description)));
            // Mods outside a keep-one group show their own name.
            Assert.All(world.Mods.Where(m => m.KeepOne == null), m => Assert.Equal(m.Name, ModView.Label(m)));
        }

        [Fact]
        public void The_bug_list_groups_every_fix_by_area_in_the_order_s_c_r_e_w()
        {
            var fixes = ModCatalog.Current.FixKeys.Select(ModCatalog.Current.Find).ToList();
            var groups = ModView.FixGroups(fixes);
            Assert.Equal(fixes.Count, groups.Sum(g => g.Value.Count));
            var order = new[] { FixGroup.Save, FixGroup.Car, FixGroup.Remaining, FixGroup.Economy, FixGroup.World };
            var shown = groups.Select(g => g.Key).ToList();
            Assert.Equal(order.Where(shown.Contains), shown);
            Assert.All(groups, g => Assert.Equal(g.Value.Select(m => m.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase), g.Value.Select(m => m.Name)));
            Assert.Equal("S.C.R.E.W. Bugs", ModView.BugsName);
            Assert.Equal("SCREW", new string(order.Select(g => ModView.GroupTitle(g)[0]).ToArray()));
        }

        [Fact]
        public void An_area_without_a_fix_is_left_out_of_the_bug_list()
        {
            var save = new ModInfo { Key = "A", Name = "Fix: A", Group = FixGroup.Save };
            var world = new ModInfo { Key = "B", Name = "Fix: B", Group = FixGroup.World };
            Assert.Equal(new[] { FixGroup.Save, FixGroup.World }, ModView.FixGroups(new[] { world, save }).Select(g => g.Key));
        }

        [Fact]
        public void Every_fix_has_a_group_and_no_other_mod_has_one()
        {
            Assert.All(ModCatalog.Current.Mods, m => Assert.Equal(ModCatalog.Current.IsBundledFix(m.Key), m.Group != FixGroup.None));
            var fix = new ModInfo { Key = "F", Name = "Fix: F", Tab = ModTab.Fix };
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { fix }));
            var qol = new ModInfo { Key = "Q", Name = "Q", Tab = ModTab.QualityOfLife, Group = FixGroup.Car };
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { qol }));
        }

        [Fact]
        public void Weather_sits_in_world_outside_select_all()
        {
            ModViewCategory world = View.Tabs.Single(t => t.Tab == ModTab.Cheats).Categories.Single(c => c.Name == "World");
            var weather = world.Mods.Where(m => m.Key.StartsWith("Weather.")).ToList();
            Assert.Equal(4, weather.Count);
            Assert.All(weather, m => Assert.StartsWith("Weather: ", m.Name));
            Assert.Null(world.Note);
            Assert.NotEmpty(world.SelectAllKeys);
            Assert.DoesNotContain(world.SelectAllKeys, k => weather.Any(m => m.Key == k));
        }

        [Fact]
        public void Road_sits_in_world_outside_select_all()
        {
            ModViewCategory world = View.Tabs.Single(t => t.Tab == ModTab.Cheats).Categories.Single(c => c.Name == "World");
            var road = world.Mods.Where(m => m.Key.StartsWith("Road.")).ToList();
            Assert.Equal(3, road.Count);
            Assert.All(road, m => Assert.StartsWith("Road: ", m.Name));
            Assert.DoesNotContain(world.SelectAllKeys, k => road.Any(m => m.Key == k));
        }

        [Fact]
        public void Select_all_takes_on_off_mods_and_three_way_mods_with_an_on_position()
        {
            var parts = View.Tabs.SelectMany(t => t.Categories).Single(c => c.Mods.Any(m => m.Key == ModKeys.ScrapyardParts));
            Assert.Contains(ModKeys.ScrapyardParts, parts.SelectAllKeys);
            Assert.Contains(ModKeys.WreckParts, parts.SelectAllKeys);
        }

        // The tab follows the kind in the file name, the category the entity folder
        // (docs/architecture.md), except a mod shown only in the debug build (ModInfo.DebugOnly),
        // which is in the tab Debug; the catalog entries state both, this keeps them in line.
        [Fact]
        public void Every_catalog_entry_has_the_tab_of_its_kind_and_the_category_of_its_folder()
        {
            var tabs = new Dictionary<string, string>
            {
                ["Big"] = "BigMods", ["Fix"] = "Fix", ["Qol"] = "QualityOfLife", ["Eco"] = "Economy", ["Cheat"] = "Cheats", ["Gfx"] = "Graphics", ["Sfx"] = "Sound",
            };
            var files = Directory.GetFiles(Path.Combine(RepoRoot(), "src", "Game"), "*.Info.cs", SearchOption.AllDirectories);
            Assert.NotEmpty(files);
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                string kind = Regex.Match(Path.GetFileName(file), "^(Big|Fix|Qol|Eco|Cheat|Gfx|Sfx)").Value;
                Assert.True(kind.Length > 0, file + " has no kind prefix");
                string folder = Path.GetFileName(Path.GetDirectoryName(file));
                string category = Regex.Replace(folder, "(?<=[a-z])(?=[A-Z])", " ");
                category = category.Substring(0, 1) + category.Substring(1).ToLowerInvariant();
                var tabsUsed = Regex.Matches(text, @"Tab = ModTab\.(\w+)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
                var categoriesUsed = Regex.Matches(text, "Category = \"([^\"]*)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
                if (text.Contains("DebugOnly = true"))
                {
                    Assert.Equal(new[] { "Debug" }, tabsUsed);
                    continue;
                }
                Assert.Equal(new[] { tabs[kind] }, tabsUsed);
                Assert.Equal(new[] { category }, categoriesUsed);
            }
        }

        static string RepoRoot([CallerFilePath] string source = "")
        {
            string dir = Path.GetDirectoryName(source);
            while (dir != null && !File.Exists(Path.Combine(dir, "NorasJalopyMods.slnx"))) { dir = Path.GetDirectoryName(dir); }
            Assert.NotNull(dir);
            return dir;
        }
    }
}
