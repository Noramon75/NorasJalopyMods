using System.Collections.Generic;
using System;
using System.Linq;
using System.Reflection;

namespace NorasJalopyMods.Core.Tests
{
    public class ModCatalogTests
    {
        static ModCatalog Sample() => new ModCatalog(new[]
        {
            new ModInfo { Key = "A", Name = "Mod A", Conflicts = { new ModConflict("B", "B changes the same value") } },
            new ModInfo { Key = "B", Name = "Mod B" },
            new ModInfo { Key = "C", Name = "Mod C" },
        });

        [Fact]
        public void Conflicts_block_both_directions()
        {
            var catalog = Sample();
            Assert.Equal("B changes the same value", catalog.BlockReason("A", new[] { "B" }));
            Assert.Equal("B changes the same value", catalog.BlockReason("B", new[] { "A" }));
            Assert.Null(catalog.BlockReason("C", new[] { "A", "B" }));
            Assert.Null(catalog.BlockReason("A", new[] { "C" }));
        }

        [Fact]
        public void Conflicts_with_lists_both_directions_once()
        {
            var catalog = Sample();
            var a = catalog.ConflictsWith("A");
            var b = catalog.ConflictsWith("B");
            Assert.Equal(new[] { "B" }, a.Select(c => c.Key.Key));
            Assert.Equal(new[] { "A" }, b.Select(c => c.Key.Key));
            Assert.Equal("B changes the same value", b.Single().Value);
            Assert.Empty(catalog.ConflictsWith("C"));
            Assert.Empty(catalog.ConflictsWith("unknown"));
        }

        [Fact]
        public void Violations_list_conflicting_selections()
        {
            var catalog = Sample();
            Assert.Equal(new[] { "Mod A + Mod B: B changes the same value" }, catalog.Violations(new[] { "A", "B", "C" }));
            Assert.Empty(catalog.Violations(new[] { "A", "C" }));
        }

        [Fact]
        public void Rejects_duplicate_keys_and_unknown_conflicts()
        {
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo { Key = "A" }, new ModInfo { Key = "a" } }));
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo { Key = "A", Conflicts = { new ModConflict("X", "x") } } }));
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo { Key = "A", Options = { new ModOption("default", "Default") } } }));
        }

        [Fact]
        public void Three_way_switch_needs_the_three_positions()
        {
            var ok = new ModInfo
            {
                Key = "A",
                Options = { new ModOption("random", "Random", 1, SwitchTone.Partial), new ModOption("always", "Always", 2, SwitchTone.On), new ModOption("never", "Never", 0, SwitchTone.Red) },
            };
            Assert.True(new ModCatalog(new[] { ok }).Find("A").ThreeWay);
            Assert.False(new ModInfo { Key = "B", Options = { new ModOption("x", "X"), new ModOption("y", "Y"), new ModOption("z", "Z") } }.ThreeWay);
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo
            {
                Key = "C", Options = { new ModOption("a", "A", 0, SwitchTone.Off), new ModOption("b", "B", 2, SwitchTone.On) },
            } }));
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo
            {
                Key = "D", Options = { new ModOption("a", "A", 0, SwitchTone.Off), new ModOption("b", "B", 1, SwitchTone.Partial), new ModOption("c", "C", 1, SwitchTone.On) },
            } }));
        }

        [Fact]
        public void Current_catalog_covers_every_mod_key()
        {
            var keys = typeof(ModKeys).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral).Select(f => (string)f.GetValue(null))
                .Except(new[] { ModKeys.Version, ModKeys.DebugMessages, ModKeys.MoreDetails, ModKeys.TimeTrialAllowAll, ModKeys.HardModeAllowAll, ModKeys.CheatsActive, ModKeys.AnyModActive }).OrderBy(k => k);
            Assert.Equal(keys, ModCatalog.Current.Mods.Select(m => m.Key).OrderBy(k => k));
            Assert.All(ModCatalog.Current.Mods, m =>
            {
                Assert.False(string.IsNullOrEmpty(m.Name));
                Assert.True(m.Inverted || !string.IsNullOrEmpty(m.Description), m.Key + " has no description");
                Assert.False(string.IsNullOrEmpty(m.Category));
                Assert.True(!m.Warning || !string.IsNullOrEmpty(m.WarningText), m.Key + " warns without text");
                Assert.True(m.Achievements == null || m.Achievements.StartsWith("Prevents: ") || m.Achievements.StartsWith("Endangers: ") || m.Achievements.StartsWith("May prevent: ") || m.Achievements.StartsWith("Helps: "), m.Key + " has an achievement text of another kind");
            });
        }

        [Fact]
        public void Keep_one_group_cannot_be_selected_completely()
        {
            var catalog = new ModCatalog(new[]
            {
                new ModInfo { Key = "X", Name = "X", Category = "W", Inverted = true, KeepOne = "one must stay" },
                new ModInfo { Key = "Y", Name = "Y", Category = "W", Inverted = true, KeepOne = "one must stay" },
                new ModInfo { Key = "Z", Name = "Z", Category = "Other" },
            });
            Assert.Null(catalog.BlockReason("X", new[] { "Z" }));
            Assert.Equal("one must stay", catalog.BlockReason("X", new[] { "Y" }));
            Assert.Empty(catalog.Violations(new[] { "X", "Z" }));
            Assert.Equal(new[] { "W: one must stay" }, catalog.Violations(new[] { "X", "Y" }));
        }

        [Fact]
        public void Weather_switches_keep_one_weather()
        {
            var weather = ModCatalog.Current.Mods.Where(m => m.Key.StartsWith("Weather.")).Select(m => m.Key).ToList();
            Assert.Equal(4, weather.Count);
            Assert.NotNull(ModCatalog.Current.BlockReason(weather[0], weather.Skip(1).ToList()));
            Assert.NotEmpty(ModCatalog.Current.Violations(weather));
        }

        [Fact]
        public void Road_switches_keep_one_road_quality_apart_from_the_weather()
        {
            var road = new[] { ModKeys.RoadNoGood, ModKeys.RoadNoPoor, ModKeys.RoadNoBad };
            var weather = ModCatalog.Current.Mods.Where(m => m.Key.StartsWith("Weather.")).Select(m => m.Key).ToList();
            Assert.Equal("at least one road quality has to stay possible.", ModCatalog.Current.BlockReason(road[2], new[] { road[0], road[1] }));
            // Weather and Road share the category World but are separate groups.
            Assert.Null(ModCatalog.Current.BlockReason(road[2], weather.Concat(new[] { road[0] }).ToList()));
            Assert.Equal("at least one weather has to stay possible.", ModCatalog.Current.BlockReason(weather[3], weather.Take(3).Concat(new[] { road[0] }).ToList()));
            Assert.Equal(new[] { "World: at least one road quality has to stay possible." }, ModCatalog.Current.Violations(road));
        }

        [Fact]
        public void No_wear_categories_match_the_patcher()
        {
            Assert.Equal(Enum.GetNames(typeof(NoWearCategory)).Length, ModKeys.NoWear.Length);
            foreach (NoWearCategory c in Enum.GetValues(typeof(NoWearCategory)))
            {
                Assert.EndsWith("." + c, ModKeys.NoWear[(int)c]);
            }
        }

        [Fact]
        public void Fixed_time_offers_the_game_and_every_full_hour()
        {
            var mod = ModCatalog.Current.Mods.Single(m => m.Key == ModKeys.FixedTime);
            Assert.True(mod.SwitchWithList);
            Assert.False(mod.ThreeWay);
            Assert.Equal("game", mod.Options[0].Value);
            Assert.Equal(Enumerable.Range(0, 24).Select(h => h.ToString()), mod.Options.Skip(1).Select(o => o.Value));
            Assert.Equal("00:00", mod.Options[1].Label);
            Assert.Equal("23:00", mod.Options[24].Label);
        }

        [Fact]
        public void Fixed_time_hour_round_trips_through_mods_ini()
        {
            var catalog = ModCatalog.Current;
            var mod = catalog.Mods.Single(m => m.Key == ModKeys.FixedTime);
            var values = SettingsFormat.Parse(new ModSettings(new string[0], false, new Dictionary<string, string> { [ModKeys.FixedTime] = "7" }, false).Format(catalog).Split(new[] { "\r\n" }, StringSplitOptions.None));
            Assert.Equal("7", values[ModKeys.FixedTime]);
            Assert.Equal("game", new ModSettings(new string[0], false).Choice(mod));
        }

        [Fact]
        public void A_mod_is_active_when_it_differs_from_the_game()
        {
            var catalog = ModCatalog.Current;
            var plain = catalog.Mods.First(m => !m.HasOptions && !m.Inverted);
            var inverted = catalog.Mods.First(m => m.Inverted);
            var threeWay = catalog.Mods.First(m => m.ThreeWay);
            var fixedTime = catalog.Mods.Single(m => m.Key == ModKeys.FixedTime);
            var none = new ModSettings(new string[0], false);
            Assert.DoesNotContain(catalog.Mods, none.IsActive);

            var some = new ModSettings(new[] { plain.Key, inverted.Key }, false,
                new Dictionary<string, string> { [threeWay.Key] = threeWay.Options[2].Value, [fixedTime.Key] = "18" });
            Assert.True(some.IsActive(plain));
            // An inverted switch is active when it is off: its key leaves the game's behavior.
            Assert.True(some.IsActive(inverted));
            Assert.True(some.IsActive(threeWay));
            Assert.True(some.IsActive(fixedTime));
            Assert.Equal(4, catalog.Mods.Count(some.IsActive));
        }

        [Fact]
        public void Fully_stocked_wrecks_requires_the_wreck_fix()
        {
            var catalog = ModCatalog.Current;
            var fix = catalog.Find(ModKeys.WreckBootFix);
            Assert.NotNull(fix);
            Assert.Contains(ModKeys.WreckBootFix, catalog.Find(ModKeys.WreckParts).Requires);
            Assert.Null(catalog.RequiredBy(ModKeys.WreckBootFix, new ModSettings(new string[0], false)));
            Assert.Equal("required by Wrecks hold every engine part.", catalog.RequiredBy(ModKeys.WreckBootFix, new ModSettings(new[] { ModKeys.WreckParts }, false)));
            Assert.Contains(catalog.Violations(new[] { ModKeys.WreckParts }), v => v.Contains("needs Fix: Error in wreck generation"));
            Assert.Empty(catalog.Violations(new[] { ModKeys.WreckParts, ModKeys.WreckBootFix }));
            Assert.Empty(catalog.Violations(new[] { ModKeys.WreckBootFix }));
        }

        [Fact]
        public void Unknown_requirements_are_rejected()
        {
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo { Key = "A", Name = "A", Requires = { "B" } } }));
        }

        [Fact]
        public void A_switch_with_a_list_starts_at_its_default_option()
        {
            foreach (ModInfo mod in ModCatalog.Current.Mods.Where(m => m.SwitchWithList))
            {
                Assert.InRange(mod.DefaultIndex, 1, mod.Options.Count - 1);
                if (mod.DefaultOption != null) { Assert.Equal(mod.DefaultOption, mod.Options[mod.DefaultIndex].Value); }
            }
            Assert.Equal("12", ModCatalog.Current.Find(ModKeys.FixedTime).Options[ModCatalog.Current.Find(ModKeys.FixedTime).DefaultIndex].Value);
            Assert.Equal(1, ModCatalog.Current.Find(ModKeys.MotelRoom).DefaultIndex);
        }

        [Fact]
        public void Without_a_default_option_the_first_after_the_games_is_used()
        {
            var mod = new ModInfo { Key = "X", SwitchWithList = true, Options = { new ModOption("game", "game"), new ModOption("a", "A"), new ModOption("b", "B") } };
            Assert.Equal(1, mod.DefaultIndex);
            mod.DefaultOption = "b";
            Assert.Equal(2, mod.DefaultIndex);
            mod.DefaultOption = "missing";
            Assert.Equal(1, mod.DefaultIndex);
        }
    }
}
