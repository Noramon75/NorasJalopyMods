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

        // With at least one mod selected: back up the original, install the patched DLL and the mod
        // assembly. With none: restore the original. Then write mods.ini.
        // modAssemblySource: NorasJalopyMods.Game.dll shipped next to the app.
        public static void Apply(GameFolder game, ModSettings settings, ModCatalog catalog, AppPaths paths, string modAssemblySource)
        {
            var violations = catalog.Violations(settings.Selected);
            if (violations.Count > 0) { throw new InvalidOperationException("These mods cannot be combined:\n" + string.Join("\n", violations)); }
            if (game.State == DllState.Unsupported) { throw new InvalidOperationException("This game version is not supported."); }

            if (settings.AnyMod)
            {
                // The patch is the same for every selection; an installed patch stays as it is.
                byte[] patched = null;
                if (game.DllHash != PatchInfo.PatchedHash)
                {
                    patched = GamePatcher.Patch(EnsureBackup(game, paths), modAssemblySource);
                    string hash = Hashes.Sha256(patched);
                    if (hash != PatchInfo.PatchedHash) { throw new PatchException("The patched DLL has an unexpected hash (" + hash + "); nothing was changed."); }
                }
                if (!game.ModAssemblyPresent || Hashes.Sha256File(game.ModAssemblyPath) != Hashes.Sha256File(modAssemblySource))
                {
                    FileUtil.WriteAtomic(game.ModAssemblyPath, File.ReadAllBytes(modAssemblySource));
                }
                if (patched != null) { FileUtil.WriteAtomic(game.DllPath, patched); }
                RemoveObsolete(game);
            }
            else
            {
                Restore(game, paths);
            }
            settings.Save(paths.ModSettingsFile, catalog);
        }

        // Puts the original DLL back and removes the mod assembly; mods.ini stays.
        public static void Restore(GameFolder game, AppPaths paths)
        {
            byte[] original = EnsureBackup(game, paths);
            if (Hashes.Sha256File(game.DllPath) != PatchInfo.OriginalHash) { FileUtil.WriteAtomic(game.DllPath, original); }
            if (game.ModAssemblyPresent) { File.Delete(game.ModAssemblyPath); }
            RemoveObsolete(game);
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
