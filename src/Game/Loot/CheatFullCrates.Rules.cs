using System;

namespace NorasJalopyMods
{
    // Fully stocked crates: the number of goods. Engine-free so the app-side tests can check it.
    internal static class CheatFullCratesRules
    {
        // BoxContents.SpawnContents rolls the count from 0 to slots - 1; with 0 a roll of 0..99 adds
        // one when it is at most 75, and below the slots another roll adds one when it is at most 50.
        // Full is the number of slots (the method then skips both extra rolls), so they are drawn
        // here exactly when the game would draw them. With no slots the game's count stays.
        public static int Full(int roll, int slots, Func<int> extraRoll)
        {
            if (slots <= 0) { return roll; }
            int count = roll;
            if (count == 0 && extraRoll() <= 75) { count++; }
            if (count < slots) { extraRoll(); }
            return slots;
        }
    }
}
