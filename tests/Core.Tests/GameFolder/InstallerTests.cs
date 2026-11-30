using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    // Apply and restore on a temporary game folder with the original game DLL (skipped without it).
    public class InstallerTests
    {
        static readonly ModCatalog Catalog = ModCatalog.Current;

        [Fact]
        public void Apply_installs_the_patch_and_no_mods_restores_the_original_byte_for_byte()
        {
            byte[] original = TestData.RequireOriginal();
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            string gameDir = dir.MakeGame(original);
            var game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Original, game.State);

            Installer.Apply(game, new ModSettings(new[] { ModKeys.PriceInfo }, false), Catalog, paths, TestData.ModAssembly);
            game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Patched, game.State);
            Assert.True(game.ModAssemblyPresent);
            Assert.Equal(PatchInfo.OriginalHash, Hashes.Sha256File(Path.Combine(paths.BackupDir(gameDir), PatchInfo.GameDllName)));
            Assert.Contains(ModKeys.PriceInfo, ModSettings.Load(paths.ModSettingsFile, Catalog).Selected);

            // Another selection keeps the same patch.
            Installer.Apply(game, new ModSettings(new[] { ModKeys.NoWearTyres, ModKeys.OpenDoors }, true), Catalog, paths, TestData.ModAssembly);
            game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Patched, game.State);

            Installer.Apply(game, new ModSettings(new string[0], false), Catalog, paths, TestData.ModAssembly);
            game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Original, game.State);
            Assert.Equal(original, File.ReadAllBytes(game.DllPath));
            Assert.False(game.ModAssemblyPresent);
        }

        [Fact]
        public void Restore_uses_the_backup_when_the_game_dll_is_patched()
        {
            byte[] original = TestData.RequireOriginal();
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            string gameDir = dir.MakeGame(original);
            Installer.Apply(GameFolder.Inspect(gameDir, paths), new ModSettings(new[] { ModKeys.DoorIcons }, false), Catalog, paths, TestData.ModAssembly);

            var game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(Path.Combine(paths.BackupDir(gameDir), PatchInfo.GameDllName), game.OriginalSource);
            Installer.Restore(game, paths);
            Assert.Equal(original, File.ReadAllBytes(game.DllPath));
            Assert.False(game.ModAssemblyPresent);
            // The selection stays for the next Apply.
            Assert.Contains(ModKeys.DoorIcons, ModSettings.Load(paths.ModSettingsFile, Catalog).Selected);
        }

        [Fact]
        public void Older_mod_builds_are_replaced_using_their_backup()
        {
            byte[] original = TestData.RequireOriginal();
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            byte[] older = (byte[])original.Clone();
            older[1000] ^= 0xff;   // stands for a 1.x build or the architecture prototype
            string gameDir = dir.MakeGame(older);
            string managed = Path.Combine(gameDir, "Jalopy_Data", "Managed");
            File.WriteAllBytes(Path.Combine(managed, PatchInfo.GameDllName + ".jalopymod-original"), original);
            File.WriteAllBytes(Path.Combine(managed, "NorasJalopyMods.dll"), new byte[] { 1 });   // prototype leftover

            var game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Modified, game.State);
            Installer.Apply(game, new ModSettings(new[] { ModKeys.NoBorderSearch }, false), Catalog, paths, TestData.ModAssembly);
            Assert.Equal(DllState.Patched, GameFolder.Inspect(gameDir, paths).State);
            Assert.False(File.Exists(Path.Combine(managed, "NorasJalopyMods.dll")));
        }

        [Fact]
        public void Conflicting_selection_is_refused_without_changes()
        {
            using var dir = new TempDir();
            var catalog = new ModCatalog(new[]
            {
                new ModInfo { Key = "A", Name = "A", Conflicts = { new ModConflict("B", "both change the battery") } },
                new ModInfo { Key = "B", Name = "B" },
            });
            var paths = new AppPaths(dir.Sub("appdata"));
            string gameDir = dir.MakeGame(new byte[] { 1 });
            var game = GameFolder.Inspect(gameDir, paths);
            var e = Assert.Throws<System.InvalidOperationException>(() =>
                Installer.Apply(game, new ModSettings(new[] { "A", "B" }, false), catalog, paths, TestData.ModAssembly));
            Assert.Contains("both change the battery", e.Message);
            Assert.False(File.Exists(paths.ModSettingsFile));
        }
    }
}
