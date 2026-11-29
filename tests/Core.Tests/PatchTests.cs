using System.IO;
using System.Linq;
using Mono.Cecil;

namespace NorasJalopyMods.Core.Tests
{
    // Integration with the original game DLL (local copy, skipped without it).
    public class PatchTests
    {
        [Fact]
        public void Patch_gives_the_known_hash_and_is_deterministic()
        {
            byte[] original = TestData.RequireOriginal();
            byte[] first = GamePatcher.Patch(original, TestData.ModAssembly);
            byte[] second = GamePatcher.Patch(original, TestData.ModAssembly);
            Assert.Equal(Hashes.Sha256(first), Hashes.Sha256(second));
            Assert.Equal(PatchInfo.PatchedHash, Hashes.Sha256(first));
        }

        [Fact]
        public void Patched_dll_references_the_mod_assembly_and_not_itself()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched));
            var names = asm.MainModule.AssemblyReferences.Select(r => r.Name).ToList();
            Assert.Contains(PatchInfo.ModAssemblyName, names);
            Assert.DoesNotContain(asm.Name.Name, names);
            var modRef = asm.MainModule.AssemblyReferences.Single(r => r.Name == PatchInfo.ModAssemblyName);
            Assert.Equal("2.0.0.0", modRef.Version.ToString());
        }

        [Fact]
        public void Every_hook_resolves_to_a_method_of_the_mod_assembly()
        {
            byte[] patched = GamePatcher.Patch(TestData.RequireOriginal(), TestData.ModAssembly);
            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(TestData.ModAssembly));
            resolver.AddSearchDirectory(TestData.GameManaged);
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(patched), new ReaderParameters { AssemblyResolver = resolver });
            var hooks = asm.MainModule.GetMemberReferences().OfType<MethodReference>()
                .Where(m => m.DeclaringType.Scope.Name == PatchInfo.ModAssemblyName).ToList();
            var expected = new[]
            {
                "AutoIgnition.Tick", "BasketCollect.BeforePickUp", "BasketCollect.Tick", "Border.BannedNumber", "Border.Penalty", "Border.Purchased", "Border.SavingStolenGoods", "Border.Search", "Border.Signage", "BorderAuto.Approach", "BorderAuto.EnsureRoute", "BorderAuto.Tick", "BorderSearch.Guard", "CarAutomation.DrivingGo",
                "Cleaning.Alpha", "Cleaning.SpongeCost", "Comfort.Alarm", "Comfort.Mirror", "Comfort.Repaired", "Comfort.Tick",
                "Dirt.Level", "Dirt.Rate", "Dirt.Skip", "DoorIcons.Tick", "Dust.Play",
                "ExtraButtons.Down", "ExtraButtons.DriverDoor", "ExtraButtons.DriverWindow", "ExtraButtons.DropButton", "ExtraButtons.GetOut", "ExtraButtons.HornReleased", "ExtraButtons.IgnitionHeld", "ExtraButtons.IgnitionHovered", "ExtraButtons.IgnitionReleased", "ExtraButtons.InsertKeyPressed", "ExtraButtons.KeyChild", "ExtraButtons.WalkSpeed", "ExtraButtons.WiperSpray", "Indicators.Tick", "InsertKey.Seated", "KeepItems.Start",
                "KeyMenu.DiscardPause", "KeyMenu.DiscardTitle", "KeyMenu.OpenedPause", "KeyMenu.OpenedTitle", "KeyMenu.ResetPause", "KeyMenu.ResetTitle", "KeyMenu.SavePause", "KeyMenu.SaveTitle",
                "Laika.AfterExtrasGo", "Laika.AfterPaintDecalsGo", "Laika.AfterSelectExtras", "Laika.AfterSelectPaintDecals", "Laika.BeforeComponentGo", "Loot.BootLength", "Loot.GateLock", "Loot.ScrapCount", "Loot.WreckRoll", "Loot.WreckTyres", "LootMarkers.Crate", "LootMarkers.LockedCrate", "LootMarkers.Wreck", "Money.Add", "Motel.GuestRoll", "Motel.Room", "MotelNeighbours.BeforeKnock", "NoWear.AddF", "NoWear.SubF", "NoWear.SubI", "Odometer.Add", "Odometer.Divisor", "OpenDoors.Trigger", "PaintCar.Apply", "PickUpKeys.Press", "PriceInfo.Notepad",
                "RepairKits.InEngine", "RepairKits.Inspect", "RepairKits.PopCondition", "RepairKits.RackLevel", "RepairKits.RepairCap", "RepairKits.TyreKitDone", "RepairKits.TyreLimit", "RepairKits.TyreRepaired", "RepairKits.Use", "Shops.AfterSupplies", "Shops.SellValue", "Shops.TyreCount", "Shops.Tyres", "SlopeAssist.After", "SlopeAssist.PushPower", "Stability.Menu", "ThirdPerson.Attach", "ViewDistance.Attach", "Weather.Roll", "Weightless.Weight",
            };
            Assert.Equal(expected, hooks.Select(h => h.DeclaringType.Name + "." + h.Name).Distinct().OrderBy(n => n, System.StringComparer.Ordinal));
            Assert.All(hooks, h => Assert.NotNull(h.Resolve()));
        }

        [Fact]
        public void Patch_refuses_anything_but_the_original()
        {
            byte[] original = TestData.RequireOriginal();
            byte[] other = (byte[])original.Clone();
            other[other.Length - 1] ^= 1;
            Assert.Throws<PatchException>(() => GamePatcher.Patch(other, TestData.ModAssembly));
        }

        [Fact]
        public void Old_no_wear_byte_patch_is_undone()
        {
            byte[] original = TestData.RequireOriginal();
            byte[] bytes = (byte[])original.Clone();
            foreach (var site in NoWearSites.All) { bytes[site.FileOffset] = 0x26; }
            Assert.Equal(PatchInfo.NoWearBytePatchHash, Hashes.Sha256(bytes));
            using var dir = new TempDir();
            string file = dir.Sub("old.dll");
            File.WriteAllBytes(file, bytes);
            Assert.Equal(original, GameFolder.RecoverOriginal(file));
        }
    }
}
