namespace NorasJalopyMods
{
    // Fix error in wreck generation.
    public static class FixWreckBoot
    {
        static readonly ModSwitch fix = new ModSwitch(ModKeys.WreckBootFix);
        static readonly ModSwitch wreckParts = new ModSwitch(ModKeys.WreckParts);

        // abandonCar.SpawnBoot rolls n = Random.Range(0, bootSpawns.Length) + paintDecalSpawnModifier
        // (27 boot spawns, modifier 5) and takes a paint or decal only for n > bootSpawns.Length, so
        // n == 27 reads bootSpawns[27] and throws: the wreck then gets no further boot items, no
        // tyres, and no licence plate (about one wreck in 16). Nine of the ten compares have that
        // off-by-one; the length they compare against goes through here and is one less with the
        // fix, so "n > length - 1" is the game's own "n >= length" of the tenth compare.
        // Wrecks hold every engine part needs the fix, so it is on with either switch.
        public static int BootLength(int length)
        {
            return fix.On || wreckParts.On ? length - 1 : length;
        }
    }
}
