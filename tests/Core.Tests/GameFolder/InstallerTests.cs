using System.IO;

namespace NorasJalopyMods.Core.Tests
{
    // Apply and restore on a temporary game folder with the original game DLL and mono.dll
    // (skipped without the local copies).
    public class InstallerTests
    {
        static readonly ModCatalog Catalog = ModCatalog.Current;

        [Fact]
        public void Apply_installs_the_patch_and_no_mods_restores_the_original_byte_for_byte()
        {
            byte[] original = TestData.RequireOriginal();
            var mono = TestData.RequireMono();
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            string gameDir = dir.MakeGame(original, mono: mono.Original);
            var game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Original, game.State);

            Installer.Apply(game, new ModSettings(new[] { ModKeys.PriceInfo }, false), Catalog, paths, TestData.ModAssembly, TestData.MonoRuntime);
            game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Patched, game.State);
            Assert.True(game.ModAssemblyPresent);
            Assert.True(game.MonoIsRuntime);
            Assert.Equal(PatchInfo.OriginalHash, Hashes.Sha256File(Path.Combine(paths.BackupDir(gameDir), PatchInfo.GameDllName)));
            Assert.Equal(PatchInfo.OriginalMonoHash, Hashes.Sha256File(Path.Combine(paths.BackupDir(gameDir), PatchInfo.MonoDllName)));
            Assert.Contains(ModKeys.PriceInfo, ModSettings.Load(paths.ModSettingsFile, Catalog).Selected);

            // Another selection keeps the same patch.
            Installer.Apply(game, new ModSettings(new[] { ModKeys.NoWearTyres, ModKeys.OpenDoors }, true), Catalog, paths, TestData.ModAssembly, TestData.MonoRuntime);
            game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Patched, game.State);
            Assert.True(game.MonoIsRuntime);

            Installer.Apply(game, new ModSettings(new string[0], false), Catalog, paths, TestData.ModAssembly, TestData.MonoRuntime);
            game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Original, game.State);
            Assert.Equal(original, File.ReadAllBytes(game.DllPath));
            Assert.Equal(mono.Original, File.ReadAllBytes(game.MonoDllPath));
            Assert.False(game.ModAssemblyPresent);
        }

        [Fact]
        public void Restore_uses_the_backup_when_the_game_dll_is_patched()
        {
            byte[] original = TestData.RequireOriginal();
            var mono = TestData.RequireMono();
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            string gameDir = dir.MakeGame(original, mono: mono.Original);
            Installer.Apply(GameFolder.Inspect(gameDir, paths), new ModSettings(new[] { ModKeys.DoorIcons }, false), Catalog, paths, TestData.ModAssembly, TestData.MonoRuntime);

            var game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(Path.Combine(paths.BackupDir(gameDir), PatchInfo.GameDllName), game.OriginalSource);
            Installer.Restore(game, paths);
            Assert.Equal(original, File.ReadAllBytes(game.DllPath));
            Assert.Equal(mono.Original, File.ReadAllBytes(game.MonoDllPath));
            Assert.False(game.ModAssemblyPresent);
            // The selection stays for the next Apply.
            Assert.Contains(ModKeys.DoorIcons, ModSettings.Load(paths.ModSettingsFile, Catalog).Selected);
        }

        // The release and the debug console build install into the same game folder: each backs up
        // into its own backups folder and finds the other's when it restores.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Restore_uses_the_backup_of_the_other_build(bool installedByDebugBuild)
        {
            byte[] original = TestData.RequireOriginal();
            var mono = TestData.RequireMono();
            using var dir = new TempDir();
            string main = dir.Sub("appdata");
            string debug = Path.Combine(main, "debug");
            var release = new AppPaths(main, null, debug);
            var console = new AppPaths(debug, null, main);
            var installer = installedByDebugBuild ? console : release;
            var other = installedByDebugBuild ? release : console;
            string gameDir = dir.MakeGame(original, mono: mono.Original);

            Installer.Apply(GameFolder.Inspect(gameDir, installer), new ModSettings(new[] { ModKeys.DoorIcons }, false), Catalog, installer, TestData.ModAssembly, TestData.MonoRuntime);
            Assert.True(File.Exists(Path.Combine(installer.BackupDir(gameDir), PatchInfo.GameDllName)));
            Assert.False(Directory.Exists(other.BackupDir(gameDir)));

            var game = GameFolder.Inspect(gameDir, other);
            Assert.Equal(DllState.Patched, game.State);
            Assert.Equal(Path.Combine(installer.BackupDir(gameDir), PatchInfo.GameDllName), game.OriginalSource);
            Installer.Restore(game, other);
            Assert.Equal(original, File.ReadAllBytes(game.DllPath));
            Assert.Equal(mono.Original, File.ReadAllBytes(game.MonoDllPath));
            // It saved its own copy of the original DLL as well.
            Assert.True(File.Exists(Path.Combine(other.BackupDir(gameDir), PatchInfo.GameDllName)));
        }

        [Fact]
        public void Older_mod_builds_are_replaced_using_their_backup()
        {
            byte[] original = TestData.RequireOriginal();
            var mono = TestData.RequireMono();
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            byte[] older = (byte[])original.Clone();
            older[1000] ^= 0xff;   // stands for a 1.x build or the architecture prototype
            string gameDir = dir.MakeGame(older, mono: mono.Original);
            string managed = Path.Combine(gameDir, "Jalopy_Data", "Managed");
            File.WriteAllBytes(Path.Combine(managed, PatchInfo.GameDllName + ".jalopymod-original"), original);
            File.WriteAllBytes(Path.Combine(managed, "NorasJalopyMods.dll"), new byte[] { 1 });   // prototype leftover

            var game = GameFolder.Inspect(gameDir, paths);
            Assert.Equal(DllState.Modified, game.State);
            Installer.Apply(game, new ModSettings(new[] { ModKeys.NoBorderSearch }, false), Catalog, paths, TestData.ModAssembly, TestData.MonoRuntime);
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
                Installer.Apply(game, new ModSettings(new[] { "A", "B" }, false), catalog, paths, TestData.ModAssembly, TestData.MonoRuntime));
            Assert.Contains("both change the battery", e.Message);
            Assert.False(File.Exists(paths.ModSettingsFile));
        }
    

        [Fact]
        public void Unknown_mono_dll_is_refused_without_changes()
        {
            byte[] original = TestData.RequireOriginal();
            var mono = TestData.RequireMono();
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            byte[] other = (byte[])mono.Original.Clone();
            other[1000] ^= 0xff;   // stands for another tool's runtime
            string gameDir = dir.MakeGame(original, mono: other);
            var game = GameFolder.Inspect(gameDir, paths);
            var e = Assert.Throws<System.InvalidOperationException>(() =>
                Installer.Apply(game, new ModSettings(new[] { ModKeys.PriceInfo }, false), Catalog, paths, TestData.ModAssembly, TestData.MonoRuntime));
            Assert.Contains("mono.dll", e.Message);
            Assert.Equal(original, File.ReadAllBytes(game.DllPath));
            Assert.Equal(other, File.ReadAllBytes(game.MonoDllPath));
            Assert.False(game.ModAssemblyPresent);
            Assert.False(File.Exists(paths.ModSettingsFile));
        }

        [Fact]
        public void Missing_or_wrong_runtime_next_to_the_app_is_refused_without_changes()
        {
            byte[] original = TestData.RequireOriginal();
            var mono = TestData.RequireMono();
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            string gameDir = dir.MakeGame(original, mono: mono.Original);
            string wrong = dir.Sub("wrong-mono.dll");
            File.WriteAllBytes(wrong, mono.Original);
            foreach (string source in new[] { dir.Sub("missing-mono.dll"), wrong })
            {
                var game = GameFolder.Inspect(gameDir, paths);
                Assert.Throws<System.InvalidOperationException>(() =>
                    Installer.Apply(game, new ModSettings(new[] { ModKeys.PriceInfo }, false), Catalog, paths, TestData.ModAssembly, source));
                Assert.Equal(original, File.ReadAllBytes(game.DllPath));
                Assert.Equal(mono.Original, File.ReadAllBytes(game.MonoDllPath));
                Assert.False(game.ModAssemblyPresent);
            }
        }
    }
}
