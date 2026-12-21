namespace NorasJalopyMods.Core
{
    // Known files. The game version is identified only by the SHA-256 of Assembly-UnityScript.dll;
    // only game 1.0 (Steam beta branch original_jalopy) is supported.
    public static class PatchInfo
    {
        public const string GameDllName = "Assembly-UnityScript.dll";
        public const string ModAssemblyName = "NorasJalopyMods.Game";
        public const string ModAssemblyFile = ModAssemblyName + ".dll";

        // The original Assembly-UnityScript.dll of game 1.0.
        public const string OriginalHash = "806b95c905b517ceb7c82adc18e4e46f051c51afc55fa20b244350637a67ec9f";

        // The DLL patched by this app version (all hooks, calling into NorasJalopyMods.Game 2.0.0.0).
        // Changes only when hooks change, not when the mod logic in NorasJalopyMods.Game changes.
        public const string PatchedHash = "0b320d12d78e85270541abac4d2f15ef0732746131dd25c2edba108a70cbb938";

        // The old No Wear byte patcher (1.1): 80 opcodes replaced by pop; undone with CheatNoWearAndDrainPatch.All.
        public const string NoWearBytePatchHash = "97b589e88922382f5524716c93ea2a4329f9bba02a714de7758e5a97812edbe2";

        // The package's folder with the files the app copies into game 1.0: the mod assembly and the
        // rebuilt Mono runtime (RuntimePackageFolder\mono.dll).
        public const string GameFilesFolder = "v1.0";

        // Jalopy_Data/Mono/mono.dll: the game's own Mono runtime (Unity 4.5.3) and the rebuild that
        // Apply installs over it (docs/mono-runtime.md). The rebuild ships in the package as
        // v1.0\Mono\mono.dll; only these two hashes are replaced or restored.
        public const string MonoDllName = "mono.dll";
        public const string OriginalMonoHash = "2bc2efb8c067cb8b022d254c1d09f3ca53bf487820305c591110f1aefa96124f";
        public const string RuntimeMonoHash = "05a8dfd2d31d1e2a847e0a49f0670764247af6d6f0802f646e8e45065d3d955d";
        public const string RuntimePackageFolder = "Mono";

        // The runtime's path in the package, for messages.
        public const string RuntimePackageFile = GameFilesFolder + "\\" + RuntimePackageFolder + "\\" + MonoDllName;

        // Files of earlier tools in Jalopy_Data/Managed that the restore removes.
        public static readonly string[] ObsoleteFiles = { "NorasJalopyMods.dll" };
    }
}
