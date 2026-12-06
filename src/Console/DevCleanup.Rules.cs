using System.Text;

namespace NorasJalopyMods
{
    // Text of the console command "cleanup": the route generator's list of items to clean up
    // (RouteGenerator.cratesToBeCleanedUp) with the index each item keeps (ObjectPickup.
    // isInGarbageCollection). Linked into the tests; no Unity calls.
    internal static class DevCleanupRules
    {
        internal const int NoItem = -2;

        // Entries whose kept index is not their place in the list (a destroyed entry has no item).
        internal static int Wrong(int[] kept)
        {
            int wrong = 0;
            for (int i = 0; i < kept.Length; i++)
            {
                if (kept[i] != NoItem && kept[i] != i) { wrong++; }
            }
            return wrong;
        }

        // names[i] is the entry's name ("destroyed" for an entry whose object is gone), kept[i] its item's index.
        internal static string Describe(string[] names, int[] kept)
        {
            var sb = new StringBuilder();
            sb.Append("cleanup list: ").Append(names.Length).Append(names.Length == 1 ? " entry, " : " entries, ").Append(Wrong(kept)).Append(" with a wrong index");
            for (int i = 0; i < names.Length; i++)
            {
                sb.Append("\n[").Append(i).Append("] ").Append(names[i]);
                if (kept[i] != NoItem) { sb.Append(" index ").Append(kept[i]).Append(kept[i] == i ? "" : " (wrong)"); }
            }
            return sb.ToString();
        }
    }
}
