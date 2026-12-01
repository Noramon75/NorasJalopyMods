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
            var shown = View.Tabs.SelectMany(t => t.Categories).SelectMany(c => c.Mods).Select(m => m.Key).ToList();
            Assert.Equal(ModCatalog.Current.Mods.Count, shown.Count);
            Assert.Equal(ModCatalog.Current.Mods.Select(m => m.Key).OrderBy(k => k), shown.OrderBy(k => k));
            // Economy has no mods and is left out.
            Assert.Equal(new[] { ModTab.Fix, ModTab.QualityOfLife, ModTab.Cheats, ModTab.Graphics, ModTab.Sound }, View.Tabs.Select(t => t.Tab));
            Assert.Equal(new[] { "Stability & Fix", "QoL", "Cheat", "Graphics", "Sound" }, View.Tabs.Select(t => t.Title));
        }

        [Fact]
        public void Pre_compile_comes_first_in_its_tab()
        {
            ModViewTab fix = View.Tabs.Single(t => t.Tab == ModTab.Fix);
            Assert.Equal(ModKeys.PreCompile, fix.Categories[0].Mods[0].Key);
        }

        [Fact]
        public void Categories_and_mods_are_alphabetical_apart_from_the_pinned_one()
        {
            foreach (ModViewTab tab in View.Tabs)
            {
                var categories = tab.Categories.Where(c => c.Mods.All(m => m.Key != ModKeys.PreCompile)).Select(c => c.Name).ToList();
                Assert.Equal(categories.OrderBy(c => c, StringComparer.OrdinalIgnoreCase), categories);
                foreach (ModViewCategory category in tab.Categories)
                {
                    var names = category.Mods.Where(m => m.Key != ModKeys.PreCompile).Select(m => m.Name).ToList();
                    Assert.Equal(names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase), names);
                }
            }
        }

        [Fact]
        public void Weather_sits_in_world_with_its_note_and_outside_select_all()
        {
            ModViewCategory world = View.Tabs.Single(t => t.Tab == ModTab.Cheats).Categories.Single(c => c.Name == "World");
            var weather = world.Mods.Where(m => m.KeepOne != null).ToList();
            Assert.Equal(4, weather.Count);
            Assert.All(weather, m => Assert.StartsWith("Weather: ", m.Name));
            Assert.NotNull(world.Note);
            Assert.NotEmpty(world.SelectAllKeys);
            Assert.DoesNotContain(world.SelectAllKeys, k => weather.Any(m => m.Key == k));
        }

        [Fact]
        public void Select_all_takes_on_off_mods_and_three_way_mods_with_an_on_position()
        {
            var parts = View.Tabs.SelectMany(t => t.Categories).Single(c => c.Mods.Any(m => m.Key == ModKeys.ScrapyardParts));
            Assert.Contains(ModKeys.ScrapyardParts, parts.SelectAllKeys);
            Assert.Contains(ModKeys.WreckParts, parts.SelectAllKeys);
        }

        // The tab follows the kind in the file name, the category the entity folder
        // (docs/architecture.md); the catalog entries state both, this keeps them in line.
        [Fact]
        public void Every_catalog_entry_has_the_tab_of_its_kind_and_the_category_of_its_folder()
        {
            var tabs = new Dictionary<string, string>
            {
                ["Fix"] = "Fix", ["Qol"] = "QualityOfLife", ["Eco"] = "Economy", ["Cheat"] = "Cheats", ["Gfx"] = "Graphics", ["Sfx"] = "Sound",
            };
            var files = Directory.GetFiles(Path.Combine(RepoRoot(), "src", "Game"), "*.Info.cs", SearchOption.AllDirectories);
            Assert.NotEmpty(files);
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                string kind = Regex.Match(Path.GetFileName(file), "^(Fix|Qol|Eco|Cheat|Gfx|Sfx)").Value;
                Assert.True(kind.Length > 0, file + " has no kind prefix");
                string folder = Path.GetFileName(Path.GetDirectoryName(file));
                string category = Regex.Replace(folder, "(?<=[a-z])(?=[A-Z])", " ");
                category = category.Substring(0, 1) + category.Substring(1).ToLowerInvariant();
                var tabsUsed = Regex.Matches(text, @"Tab = ModTab\.(\w+)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
                var categoriesUsed = Regex.Matches(text, "Category = \"([^\"]*)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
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
