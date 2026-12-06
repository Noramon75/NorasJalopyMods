namespace NorasJalopyMods
{
    // Fix: No traffic at density Low (key LowTrafficFix). At the title menu's AI traffic density
    // "low" SpawnContinue.SpawnAICars rolls Random.Range(0, 1) cars per road piece in Germany,
    // Czechoslovakia, and Hungary, and the upper bound of that Range is left out: always 0 cars,
    // the same as "off". With the fix a piece gets none or one (Random.Range(0, 2)); Turkey, which
    // rolls one car at "low", and the other densities stay as the game rolls them. The count and
    // the placing are in AICarSpawn.
    public static class FixLowTraffic
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.LowTrafficFix);

        internal static bool On { get { return on.On; } }
    }
}
