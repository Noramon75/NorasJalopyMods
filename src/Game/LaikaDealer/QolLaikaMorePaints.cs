using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // More paints and decals (HelperLaikaCatalogue, hook CataloguePage). docs/game/laika-dealer.md.
    public static class QolLaikaMorePaints
    {
        const int GamePaints = 4;

        static bool? morePaints;

        internal static bool MorePaints
        {
            get
            {
                if (morePaints == null) { morePaints = Settings.On(ModKeys.LaikaMorePaints); }
                return morePaints.Value;
            }
        }

        // End of SelectPaintDecals: picks up to 7.
        public static void AfterSelectPaintDecals(EngineComponentsCataloguePage page)
        {
            if (!MorePaints) { return; }
            try { SelectPaints(page); }
            catch (Exception e) { Log(Level.Error, "Laika paints: " + e.Message); }
        }

        // Always 2 plain paints (slots 1-2), 2 pearl paints (metallic cans, slots 3-4), and 3 decals
        // (slots 5-7): the game's 4 picks go back into the pool, and the
        // 7 offers are drawn from all 33 again; when one kind runs short the others fill up.
        const int PlainSlots = 2, PearlSlots = 2;

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void SelectPaints(EngineComponentsCataloguePage page)
        {
            var sel = page.prefabPaintDecalsSelected;
            var spr = page.prefabPaintDecalsSprites;
            var lib = page.prefabPaintDecals;
            var libSpr = page.prefabPaintDecalsSpritesLibrary;
            if (sel == null || spr == null || lib == null || libSpr == null || sel.Count != GamePaints || spr.Count != sel.Count || lib.Count != libSpr.Count) { return; }
            lib.AddRange(sel); libSpr.AddRange(spr);
            sel.Clear(); spr.Clear();
            var plain = new List<int>();
            var pearl = new List<int>();
            var decals = new List<int>();
            for (int i = 0; i < lib.Count; i++)
            {
                PaintCan can = lib[i] == null ? null : lib[i].GetComponent(typeof(PaintCan)) as PaintCan;
                if (can == null) { decals.Add(i); } else if (can.isMetalic) { pearl.Add(i); } else { plain.Add(i); }
            }
            var picked = new List<int>();
            Draw(plain, Math.Min(PlainSlots, plain.Count), picked);
            Draw(pearl, Math.Min(PearlSlots, pearl.Count), picked);
            Draw(decals, Math.Min(HelperLaikaCatalogue.Slots - picked.Count, decals.Count), picked);
            Draw(plain, Math.Min(HelperLaikaCatalogue.Slots - picked.Count, plain.Count), picked);
            Draw(pearl, Math.Min(HelperLaikaCatalogue.Slots - picked.Count, pearl.Count), picked);
            foreach (int i in picked) { sel.Add(lib[i]); spr.Add(libSpr[i]); }
            picked.Sort();
            for (int k = picked.Count - 1; k >= 0; k--) { lib.RemoveAt(picked[k]); libSpr.RemoveAt(picked[k]); }
            Log(Level.Info, "Laika: " + sel.Count + " paints and decals offered");
        }

        // Moves count random indices from pool to picked.
        static void Draw(List<int> pool, int count, List<int> picked)
        {
            for (int n = 0; n < count && pool.Count > 0; n++)
            {
                int k = UnityEngine.Random.Range(0, pool.Count);
                picked.Add(pool[k]); pool.RemoveAt(k);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void GoPaints(EngineComponentsCataloguePage page)
        {
            var sel = page.prefabPaintDecalsSelected;
            var spr = page.prefabPaintDecalsSprites;
            if (sel == null || spr == null) { return; }
            int n = Math.Min(Math.Min(sel.Count, spr.Count), HelperLaikaCatalogue.Slots);
            for (int i = GamePaints; i < n; i++) { HelperLaikaCatalogue.FillSlot(page, i, sel[i], spr[i], true); }
        }
    }
}
