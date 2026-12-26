using System;
using System.Collections.Generic;

namespace NorasJalopyMods
{
    // The pure rules of Radio plays your own music, which the tests check without Unity: the play order.
    internal static class SfxRadioMusicRules
    {
        // The play order: the files shuffled (Fisher-Yates, as the game shuffles its songs) or in the
        // list's order. notFirst: the file that just played, which a new shuffled round does not start
        // with (it would play twice in a row).
        public static List<string> Order(IList<string> files, bool shuffle, Random random, string notFirst = null)
        {
            var order = new List<string>(files);
            if (!shuffle) { return order; }
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                string t = order[i]; order[i] = order[j]; order[j] = t;
            }
            if (notFirst != null && order.Count > 1 && string.Equals(order[0], notFirst, StringComparison.OrdinalIgnoreCase))
            {
                int j = 1 + random.Next(order.Count - 1);
                string t = order[0]; order[0] = order[j]; order[j] = t;
            }
            return order;
        }

        // Where an order resumes: the entry after the file saved when it last started (in list order
        // the radio goes on where it stopped), else the start. A saved file no longer in the list
        // starts it from the beginning.
        public static int Resume(IList<string> order, string saved)
        {
            if (string.IsNullOrEmpty(saved)) { return 0; }
            for (int i = 0; i < order.Count; i++)
            {
                if (string.Equals(order[i], saved, StringComparison.OrdinalIgnoreCase)) { return (i + 1) % order.Count; }
            }
            return 0;
        }
    }
}
