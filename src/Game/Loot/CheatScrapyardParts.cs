using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Scrapyard parts: more parts at the scrapyard (all slots / half / game).
    public static class CheatScrapyardParts
    {
        // Replaces Random.Range(2, 4) in ScrapYard.SpawnJunk (the number of parts). The game puts
        // each part on a free shelf slot and removes the slot, so at most one part per slot.
        // With the mod the slots that are not on a shelf board are removed first: 52 of the 60
        // SpawnNodes lie on two board heights (26 each); the other 8 sit lower or off the shelves,
        // and their parts ended on the floor or in mid-air.
        public static int ScrapCount(int min, int max, ScrapYard yard)
        {
            string mode = Settings.Value(ModKeys.ScrapyardParts);
            if ((mode != "all" && mode != "half") || yard == null || yard.spawnLocs == null) { return Random.Range(min, max); }
            int removed = KeepShelfSlots(yard.spawnLocs);
            int slots = yard.spawnLocs.Count;
            int count = mode == "all" ? slots : slots / 2;
            if (yard.spawnCatalogue != null && count > yard.spawnCatalogue.Count) { count = yard.spawnCatalogue.Count; }
            if (count <= 0) { return Random.Range(min, max); }
            Log(Level.Info, "Scrapyard: " + count + " parts on " + slots + " shelf slots (" + removed + " other slots skipped)");
            return count;
        }

        // A slot is on a shelf board when at least MinPerBoard other slots share its height.
        const float BoardTolerance = 0.1f;
        const int MinPerBoard = 10;

        static int KeepShelfSlots(List<Transform> slots)
        {
            var heights = new List<float>();
            foreach (Transform t in slots) { heights.Add((object)t == null ? float.NaN : t.position.y); }
            int removed = 0;
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                int same = 0;
                for (int j = 0; j < heights.Count; j++)
                {
                    if (j != i && Mathf.Abs(heights[j] - heights[i]) <= BoardTolerance) { same++; }
                }
                if (same < MinPerBoard) { slots.RemoveAt(i); removed++; }
            }
            return removed;
        }
    }
}
