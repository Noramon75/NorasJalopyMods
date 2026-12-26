using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core
{
    // Applies a mod selection to a game folder and restores the original.
    public static class Installer
    {
        public static bool GameRunning() => Process.GetProcessesByName("Jalopy").Length > 0;

        // With at least one mod selected: back up the originals, install the patched DLL, the mod
        // assembly, and the rebuilt Mono runtime. With none: restore the originals. Then write mods.ini
        // (and Hard mode's reset marker, HardModeMarker).
        // modAssemblySource: NorasJalopyMods.Game.dll shipped with the app; runtimeSource: the rebuilt
        // mono.dll shipped with the app (PatchInfo.RuntimePackageFile, docs/mono-runtime.md).
        public static void Apply(GameFolder game, ModSettings settings, ModCatalog catalog, AppPaths paths, string modAssemblySource, string runtimeSource)
        {
            var violations = catalog.Violations(settings);
            if (violations.Count > 0) { throw new InvalidOperationException("These mods cannot be combined:\n" + string.Join("\n", violations)); }
            if (game.State == DllState.Unsupported) { throw new InvalidOperationException("This game version is not supported."); }

            if (settings.AnyMod)
            {
                // Checked before anything is written, so a refusal leaves the game as it was.
                byte[] runtime = ReadRuntime(game, runtimeSource);
                // The patch is the same for every selection; an installed patch stays as it is.
                byte[] patched = null;
                if (game.DllHash != PatchInfo.PatchedHash)
                {
                    patched = GamePatcher.Patch(EnsureBackup(game, paths), modAssemblySource);
                    string hash = Hashes.Sha256(patched);
                    if (hash != PatchInfo.PatchedHash) { throw new PatchException("The patched DLL has an unexpected hash (" + hash + "); nothing was changed."); }
                }
                if (runtime != null) { EnsureMonoBackup(game, paths); }
                if (!game.ModAssemblyPresent || Hashes.Sha256File(game.ModAssemblyPath) != Hashes.Sha256File(modAssemblySource))
                {
                    FileUtil.WriteAtomic(game.ModAssemblyPath, File.ReadAllBytes(modAssemblySource));
                }
                if (patched != null) { FileUtil.WriteAtomic(game.DllPath, patched); }
                if (runtime != null) { FileUtil.WriteAtomic(game.MonoDllPath, runtime); }
                RemoveObsolete(game);
            }
            else
            {
                Restore(game, paths);
            }
            HardModeMarker.SaveSettings(settings, catalog, paths);
        }

        // The runtime to write, or null when the game already has it. Refuses a game whose mono.dll
        // is neither Jalopy's original nor the rebuild, and a runtime file with another hash.
        static byte[] ReadRuntime(GameFolder game, string runtimeSource)
        {
            if (game.MonoIsRuntime) { return null; }
            if (!game.MonoIsOriginal)
            {
                throw new InvalidOperationException("The game's Jalopy_Data\\Mono\\mono.dll is " + (game.MonoHash == null ? "missing" : "not the one of Jalopy 1.0")
                    + "; nothing was changed. Verify the game files in Steam and try again.");
            }
            if (!File.Exists(runtimeSource)) { throw new InvalidOperationException(PatchInfo.RuntimePackageFile + " is missing in the app's folder. Unpack the whole package again."); }
            byte[] runtime = File.ReadAllBytes(runtimeSource);
            if (Hashes.Sha256(runtime) != PatchInfo.RuntimeMonoHash) { throw new InvalidOperationException(PatchInfo.RuntimePackageFile + " in the app's folder is not the expected file. Unpack the whole package again."); }
            return runtime;
        }

        // Puts the original DLL and Mono runtime back and removes the mod assembly; mods.ini stays.
        // A mono.dll that is neither the original nor the rebuild is left alone.
        public static void Restore(GameFolder game, AppPaths paths)
        {
            byte[] original = EnsureBackup(game, paths);
            if (Hashes.Sha256File(game.DllPath) != PatchInfo.OriginalHash) { FileUtil.WriteAtomic(game.DllPath, original); }
            if (game.ModAssemblyPresent) { File.Delete(game.ModAssemblyPath); }
            RemoveObsolete(game);
            if (game.MonoIsRuntime)
            {
                // This build's backup, else the other build's.
                string backup = new[] { MonoBackupPath(game, paths), OtherMonoBackupPath(game, paths) }
                    .FirstOrDefault(b => b != null && File.Exists(b) && Hashes.Sha256File(b) == PatchInfo.OriginalMonoHash);
                if (backup == null)
                {
                    throw new InvalidOperationException("The original game DLL is back, but the backup of the original mono.dll is missing. Verify the game files in Steam to get it back.");
                }
                FileUtil.WriteAtomic(game.MonoDllPath, File.ReadAllBytes(backup));
            }
        }

        static string MonoBackupPath(GameFolder game, AppPaths paths) => Path.Combine(paths.BackupDir(game.Dir), PatchInfo.MonoDllName);

        static string OtherMonoBackupPath(GameFolder game, AppPaths paths)
        {
            string dir = paths.OtherBackupDir(game.Dir);
            return dir == null ? null : Path.Combine(dir, PatchInfo.MonoDllName);
        }

        // Stores the game's original mono.dll in the backup folder when not there yet.
        static void EnsureMonoBackup(GameFolder game, AppPaths paths)
        {
            string backup = MonoBackupPath(game, paths);
            if (File.Exists(backup) && Hashes.Sha256File(backup) == PatchInfo.OriginalMonoHash) { return; }
            byte[] original = File.ReadAllBytes(game.MonoDllPath);
            if (Hashes.Sha256(original) != PatchInfo.OriginalMonoHash) { throw new InvalidOperationException("The original mono.dll could not be read; nothing was changed."); }
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            FileUtil.WriteAtomic(backup, original);
        }

        // The original bytes; stored in the backup folder of this game folder when not there yet.
        static byte[] EnsureBackup(GameFolder game, AppPaths paths)
        {
            byte[] original = game.ReadOriginal();
            string dir = paths.BackupDir(game.Dir);
            string backup = Path.Combine(dir, PatchInfo.GameDllName);
            if (!File.Exists(backup) || Hashes.Sha256File(backup) != PatchInfo.OriginalHash)
            {
                Directory.CreateDirectory(dir);
                FileUtil.WriteAtomic(backup, original);
                File.WriteAllText(Path.Combine(dir, "game-path.txt"), game.Dir + "\r\n");
            }
            return original;
        }

        static void RemoveObsolete(GameFolder game)
        {
            foreach (string name in PatchInfo.ObsoleteFiles.Select(n => Path.Combine(game.ManagedDir, n)))
            {
                if (File.Exists(name)) { File.Delete(name); }
            }
        }
    }
}
