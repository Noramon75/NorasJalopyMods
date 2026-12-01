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
        // Checked by the tests against a real patch run.
        public const string PatchedHash = "a45f58f3f486d1d6e51f15dacd4bdcee1ead0ff6e8e038c6052a1b957764b788";

        // The old No Wear byte patcher (1.1): 80 opcodes replaced by pop; undone with CheatNoWearAndDrainPatch.All.
        public const string NoWearBytePatchHash = "97b589e88922382f5524716c93ea2a4329f9bba02a714de7758e5a97812edbe2";

        // Files of earlier tools in Jalopy_Data/Managed that the restore removes.
        public static readonly string[] ObsoleteFiles = { "NorasJalopyMods.dll" };
    }
}
