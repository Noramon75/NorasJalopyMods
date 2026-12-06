using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fully stocked crates: boxes and crates along the road hold as many goods as they have slots.
    public static class CheatFullCrates
    {
        static readonly ModSwitch fullCrates = new ModSwitch(ModKeys.FullCrates);

        // Replaces Random.Range(0, slots.Length) at the start of BoxContents.SpawnContents (the
        // number of goods before the game's two extra rolls). The roll and the extra rolls are still
        // drawn, so the random sequence of the rest of the route stays as without the cheat.
        public static int ItemCount(int min, int max)
        {
            int roll = Random.Range(min, max);
            if (!fullCrates.On) { return roll; }
            int count = CheatFullCratesRules.Full(roll, max, () => Random.Range(0, 100));
            if (count != roll) { Log(Level.Debug, "Crates: " + count + " goods instead of " + roll); }
            return count;
        }
    }
}
