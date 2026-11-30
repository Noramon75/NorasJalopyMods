using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // All extras in every Laika shop (HelperLaikaCatalogue, hook CataloguePage). docs/game/laika-dealer.md.
    public static class QolLaikaAllExtras
    {
        static bool? allExtras;

        internal static bool AllExtras
        {
            get
            {
                if (allExtras == null) { allExtras = Settings.On(ModKeys.LaikaAllExtras); }
                return allExtras.Value;
            }
        }

        // Adds the extras this page lacks (by prefab name) from the other catalogue pages in memory,
        // with their sprites; the other pages' lists are only read.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Borrow(EngineComponentsCataloguePage page, List<GameObject> sel, List<GameObject> lib, List<Sprite> libSpr)
        {
            var have = new Dictionary<string, bool>();
            foreach (GameObject g in sel) { if (g != null) { have[g.name] = true; } }
            foreach (GameObject g in lib) { if (g != null) { have[g.name] = true; } }
            int added = 0;
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(EngineComponentsCataloguePage)))
            {
                var other = o as EngineComponentsCataloguePage;
                if (other == null || other == page) { continue; }
                added += Take(other.prefabExtras, other.prefabExtrasSpritesLibrary, have, lib, libSpr);
                added += Take(other.prefabExtrasSelected, other.prefabExtrasSprites, have, lib, libSpr);
                if (sel.Count + lib.Count >= HelperLaikaCatalogue.Slots) { break; }
            }
        }

        static int Take(List<GameObject> items, List<Sprite> sprites, Dictionary<string, bool> have, List<GameObject> lib, List<Sprite> libSpr)
        {
            if (items == null || sprites == null || items.Count != sprites.Count) { return 0; }
            int n = 0;
            for (int i = 0; i < items.Count; i++)
            {
                GameObject g = items[i];
                if (g == null || have.ContainsKey(g.name)) { continue; }
                have[g.name] = true;
                lib.Add(g); libSpr.Add(sprites[i]); n++;
            }
            return n;
        }
    }
}
