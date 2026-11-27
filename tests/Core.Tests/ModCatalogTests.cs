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
        public void Current_catalog_covers_every_mod_key()
        {
            var keys = typeof(ModKeys).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral).Select(f => (string)f.GetValue(null))
                .Except(new[] { ModKeys.Version, ModKeys.DebugMessages }).OrderBy(k => k);
            Assert.Equal(keys, ModCatalog.Current.Mods.Select(m => m.Key).OrderBy(k => k));
            Assert.All(ModCatalog.Current.Mods, m =>
            {
                Assert.False(string.IsNullOrEmpty(m.Name));
                Assert.False(string.IsNullOrEmpty(m.Description));
                Assert.False(string.IsNullOrEmpty(m.Category));
                Assert.True(!m.Warning || !string.IsNullOrEmpty(m.WarningText), m.Key + " warns without text");
            });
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
    }
}
