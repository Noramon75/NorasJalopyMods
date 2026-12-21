using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Mono.Cecil;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.Windows.Tests
{
    // The patched game DLL binds to NorasJalopyMods.Game.dll in its own folder, as the game's Mono
    // loads both from Jalopy_Data\Managed, and the hooks behave per settings. Only the engine-free
    // parts run here: the game's own code needs Unity.
    public sealed class BindingTests : IDisposable
    {
        readonly TempDir temp = new TempDir();

        public void Dispose() => temp.Dispose();

        // The game's assemblies from one folder; the framework's own (mscorlib, System*) stay the
        // runtime's, as Mono's would. Read into memory, so that no file stays locked and the
        // temporary folder can be deleted; Files records where each one came from.
        sealed class GameContext : AssemblyLoadContext
        {
            readonly string dir;
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public GameContext(string dir) : base("game", isCollectible: true) { this.dir = dir; }
            protected override Assembly Load(AssemblyName name)
            {
                if (name.Name == "mscorlib" || name.Name.StartsWith("System", StringComparison.Ordinal)) { return null; }
                string file = Path.Combine(dir, name.Name + ".dll");
                return File.Exists(file) ? LoadFile(file) : null;
            }
            public Assembly LoadFile(string file)
            {
                Assembly assembly = LoadFromStream(new MemoryStream(File.ReadAllBytes(file)));
                Files[assembly.GetName().Name] = file;
                return assembly;
            }
        }

        sealed class Loaded
        {
            public Assembly Game;
            public Assembly Mods;
            public Dictionary<string, MethodBase> Hooks;
            public List<string> Expected;
            public string Folder;
            public GameContext Context;
        }

        Loaded Load()
        {
            TestEnvironment.RequireGame();
            string bind = temp.Sub("bind");
            Directory.CreateDirectory(bind);
            foreach (string dll in Directory.GetFiles(TestEnvironment.GameManaged, "*.dll").Where(f => Path.GetFileName(f) != PatchInfo.GameDllName))
            {
                File.Copy(dll, Path.Combine(bind, Path.GetFileName(dll)));
            }
            byte[] patched = GamePatcher.Patch(File.ReadAllBytes(Path.Combine(TestEnvironment.GameManaged, PatchInfo.GameDllName)), TestEnvironment.ModAssembly);
            Assert.Equal(PatchInfo.PatchedHash, Hashes.Sha256(patched));
            File.WriteAllBytes(Path.Combine(bind, PatchInfo.GameDllName), patched);
            File.Copy(TestEnvironment.ModAssembly, Path.Combine(bind, PatchInfo.ModAssemblyFile));

            var context = new GameContext(bind);
            Assembly game = context.LoadFile(Path.Combine(bind, PatchInfo.GameDllName));
            var found = new Dictionary<string, MethodBase>();
            for (int rid = 1; rid < 20000; rid++)
            {
                MethodBase m;
                try { m = game.ManifestModule.ResolveMethod(0x0A000000 + rid); }
                catch (ArgumentOutOfRangeException) { break; }
                catch (Exception) { continue; }
                if (m?.DeclaringType?.Assembly.GetName().Name == PatchInfo.ModAssemblyName) { found[m.DeclaringType.Name + "." + m.Name] = m; }
            }
            // Every method reference into the mod assembly, listed with Cecil.
            List<string> expected;
            using (var cecil = AssemblyDefinition.ReadAssembly(new MemoryStream(patched)))
            {
                expected = cecil.MainModule.GetMemberReferences().OfType<MethodReference>()
                    .Where(r => r.DeclaringType.Scope.Name == PatchInfo.ModAssemblyName)
                    .Select(r => r.DeclaringType.Name + "." + r.Name).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();
            }
            return new Loaded { Game = game, Mods = found.Values.First().DeclaringType.Assembly, Hooks = found, Expected = expected, Folder = bind, Context = context };
        }

        [Fact]
        public void The_patched_dll_resolves_every_hook_from_the_mod_assembly_in_its_folder()
        {
            var loaded = Load();
            Assert.NotEmpty(loaded.Expected);
            Assert.Equal(loaded.Expected, loaded.Hooks.Keys.OrderBy(n => n, StringComparer.Ordinal).ToList());
            Assert.Equal(Path.Combine(loaded.Folder, PatchInfo.ModAssemblyFile), loaded.Context.Files[PatchInfo.ModAssemblyName]);
        }

        // Settings injected; the real mods.ini is not read.
        static void Settings(Assembly mods, params string[] on)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string key in on) { values[key] = "1"; }
            mods.GetType("NorasJalopyMods.Settings").GetField("values", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, values);
        }

        static object Call(Assembly mods, string type, string method, params object[] arguments) =>
            mods.GetType("NorasJalopyMods." + type).GetMethod(method).Invoke(null, arguments);

        [Fact]
        public void The_hooks_follow_the_settings()
        {
            var loaded = Load();
            Assembly mods = loaded.Mods;
            Settings(mods, "NoDrain.FuelAndOil", "NoDrain.Battery", "PriceInfo", "NoBorderSearch", "OpenDoors", "DebugMessages",
                "SpongeUnlimited", "SuperCleaner", "RepairKitUnlimited", "CarNeverDirty", "NoBorderFines", "NoIllegalGoods", "InfiniteMoney", "IgnoreStolenGoods");

            // With DebugMessages on, the engine calls of the message fail outside Unity and must be swallowed.
            Assert.Equal(10f, Call(mods, "WearSites", "SubF", 10f, 3f, 1));       // No wear fuel and oil on
            Assert.Equal(7f, Call(mods, "WearSites", "SubF", 10f, 3f, 0));        // tyres off
            Assert.Equal(10f, Call(mods, "WearSites", "SubF", 10f, 3f, 4));       // battery on
            Assert.Equal(7, Call(mods, "CheatNoWearAndDrain", "SubI", 10, 3, 2));  // water off
            Assert.Equal(2, Call(mods, "CheatNoWearAndDrain", "SubState", 2, 1, 1)); // oil mix, fuel and oil on
            Assert.Equal(1, Call(mods, "CheatNoWearAndDrain", "SubState", 2, 1, 2)); // oil mix step, water category off
            Assert.Equal(13f, Call(mods, "CheatNoWearAndDrain", "AddF", 10f, 3f, 3)); // engine parts off (add site)

            Assert.Equal("NoSearch", Call(mods, "CheatNoBorderSearch", "Guard", "GuardToBoot"));
            Assert.Equal("Other", Call(mods, "CheatNoBorderSearch", "Guard", "Other"));
            Assert.Equal(0, Call(mods, "CheatSpongeUnlimited", "SpongeCost"));
            Assert.Equal(0f, Call(mods, "CheatSuperCleaner", "Alpha", 0.66f));
            Assert.Equal(1f, Call(mods, "RepairKitSites", "Use", 1f, 0.5f));
            Assert.Equal(0f, Call(mods, "CheatCarNeverDirty", "Rate", 0.02f));
            Assert.Equal(0f, Call(mods, "CheatCarNeverDirty", "Level", 0.4f));
            Assert.Equal(true, Call(mods, "CheatCarNeverDirty", "Skip"));
            Assert.Equal(0, Call(mods, "CheatNoBorderFines", "Penalty", 20));
            Assert.Equal(false, Call(mods, "CheatNoIllegalGoods", "IsBanned", 3, 3, null));
            Assert.Equal(10000, Call(mods, "CheatInfiniteMoney", "Add", 250, -40));
            // An unpaid item counts as paid in the search.
            Assert.Equal(true, Call(mods, "CheatIgnoreStolenGoods", "Purchased", false));
            Assert.Equal(true, Call(mods, "CheatIgnoreStolenGoods", "Purchased", true));
            // Tyre repair kit always repairs is off: loose tyres refused.
            Assert.Equal(0, Call(mods, "CheatTyreKitAlwaysRepairs", "InEngine", 0));
        }

        [Fact]
        public void The_hooks_change_the_game_objects_they_get()
        {
            var loaded = Load();
            Assembly mods = loaded.Mods;
            Settings(mods, "NoBorderFines", "OpenDoors", "PriceInfo");

            // Fines are nullified through the hook at the end of the search: nothing to charge for found goods.
            Type borderType = loaded.Game.GetType("BorderLogic");
            object border = RuntimeHelpers.GetUninitializedObject(borderType);
            borderType.GetField("bannedGoodsFound").SetValue(border, 2);
            borderType.GetField("stolenGoodsFound").SetValue(border, 1);
            Call(mods, "BorderSearchDone", "Search", border);
            Assert.Equal(0, (int)borderType.GetField("bannedGoodsFound").GetValue(border) + (int)borderType.GetField("stolenGoodsFound").GetValue(border));

            // Doors open without a key unlocks a locked door.
            Type doorType = loaded.Game.GetType("EnvironmentDoors");
            object door = RuntimeHelpers.GetUninitializedObject(doorType);
            doorType.GetField("isLocked").SetValue(door, true);
            Call(mods, "CheatOpenDoors", "Trigger", door);
            Assert.False((bool)doorType.GetField("isLocked").GetValue(door));

            // Price info leaves the notepad of other objects alone (the text itself: Core.Tests,
            // QolPriceInfoRules; the game's labels need Unity).
            Type pickupType = loaded.Game.GetType("ObjectPickup");
            object pickup = RuntimeHelpers.GetUninitializedObject(pickupType);
            pickupType.GetField("isTradeGood").SetValue(pickup, false);
            Assert.Equal("Einkaufswert : 3", Call(mods, "QolPriceInfo", "Text", "Einkaufswert : 3", pickup));
        }
    }
}
