using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

namespace NorasJalopyMods
{
    // Laika catalogue (EngineComponentsCataloguePage: 17 full town pages, 16 stubs, and the page of
    // the start-area shop with only 3 extras and no paints): the page picks 3 extras and 4 of the 33 paints and
    // decals at its start, and its Go methods
    // hide the target slots 4 to 7. The postfix hooks (on the single ret of SelectExtras,
    // SelectPaintDecals, ExtrasGo and PaintDecalsGo) add the missing picks and fill the extra
    // slots exactly like the game fills the first ones. The page has seven slots (Icon1..Icon7),
    // so seven is the maximum for both lists. docs/laika-shop.md.
    public static class Laika
    {
        const int Slots = 7;
        const int GameExtras = 3;
        const int GamePaints = 4;
        const string ToolRack = "Upgrade06_ToolRack";

        static bool? allExtras;
        static bool? morePaints;
        static bool? noTwice;
        // Per page (instance id): how many of the first three extra slots hold a real offer; the
        // rest only pad the game's three-entry lists and are hidden in ExtrasGo.
        static readonly Dictionary<int, int> realExtras = new Dictionary<int, int>();

        static bool AllExtras
        {
            get
            {
                if (allExtras == null) { allExtras = Settings.On(ModKeys.LaikaAllExtras); }
                return allExtras.Value;
            }
        }

        static bool MorePaints
        {
            get
            {
                if (morePaints == null) { morePaints = Settings.On(ModKeys.LaikaMorePaints); }
                return morePaints.Value;
            }
        }

        static bool NoTwice
        {
            get
            {
                if (noTwice == null) { noTwice = Settings.On(ModKeys.NoDoubleExtras); }
                return noTwice.Value;
            }
        }

        // End of SelectExtras: remove extras the car already has (Can't buy extras twice), add
        // picks up to 7 (all extras) and apply the tool rack substitution to every entry.
        public static void AfterSelectExtras(EngineComponentsCataloguePage page)
        {
            bool all = AllExtras;
            bool once = NoTwice;
            if (!all && !once) { return; }
            try { SelectExtras(page, all, once); }
            catch (Exception e) { Settings.Log("Laika extras: " + e.Message); }
        }

        // End of SelectPaintDecals: picks up to 7.
        public static void AfterSelectPaintDecals(EngineComponentsCataloguePage page)
        {
            if (!MorePaints) { return; }
            try { SelectPaints(page); }
            catch (Exception e) { Settings.Log("Laika paints: " + e.Message); }
        }

        // End of ExtrasGo: fills the slots 4..n the game hides.
        public static void AfterExtrasGo(EngineComponentsCataloguePage page)
        {
            if (!AllExtras && !NoTwice) { return; }
            try { GoExtras(page); }
            catch (Exception e) { Settings.Log("Laika extras page: " + e.Message); }
        }

        // End of PaintDecalsGo: shows the first slots again that AfterExtrasGo hid, and fills the
        // slots 5..n the game hides.
        public static void AfterPaintDecalsGo(EngineComponentsCataloguePage page)
        {
            try
            {
                if (AllExtras || NoTwice) { ShowHiddenSlots(page); }
                if (MorePaints) { GoPaints(page); }
            }
            catch (Exception e) { Settings.Log("Laika paints page: " + e.Message); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void SelectExtras(EngineComponentsCataloguePage page, bool all, bool once)
        {
            var sel = page.prefabExtrasSelected;
            var spr = page.prefabExtrasSprites;
            var lib = page.prefabExtras;
            var libSpr = page.prefabExtrasSpritesLibrary;
            Diag("page " + PathOf(page.transform) + " in " + Application.loadedLevelName + ", " + Count(sel) + " picked, " + Count(lib) + " left");
            // The stub pages (1 extra, no paints) make the game's own pick fail before this runs.
            if (sel == null || spr == null || lib == null || libSpr == null || sel.Count != GameExtras || spr.Count != sel.Count || lib.Count != libSpr.Count) { return; }
            // The start-area shop's page has only 3 extras; the others are borrowed from a full town page.
            if (all && sel.Count + lib.Count < Slots) { Borrow(page, sel, lib, libSpr); }

            var spareItems = new List<GameObject>();
            var spareSprites = new List<Sprite>();
            if (once)
            {
                GameObject car = GameObject.FindWithTag("CarLogic");
                ExtraUpgrades upgrades = car == null ? null : car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
                CarPerformance performance = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
                if (upgrades == null) { Diag("no ExtraUpgrades on the car found"); }
                else
                {
                    Diag("installed: roof rack " + upgrades.roofRackInstalled + ", bull bar " + upgrades.bullBarInstalled + ", mud guards " + upgrades.mudGuardsInstalled
                        + ", digital dash " + upgrades.dashUIInstalled + ", light rack " + upgrades.lightRackInstalled + ", tool rack level " + upgrades.toolRackLevel
                        + ", door repaired " + (performance != null && performance.carDoorRepaired));
                }
                int removed = 0;
                for (int i = sel.Count - 1; i >= 0; i--)
                {
                    if (!Owned(sel[i], upgrades, performance)) { continue; }
                    spareItems.Add(sel[i]); spareSprites.Add(spr[i]); sel.RemoveAt(i); spr.RemoveAt(i); removed++;
                }
                for (int i = lib.Count - 1; i >= 0; i--)
                {
                    if (!Owned(lib[i], upgrades, performance)) { continue; }
                    spareItems.Add(lib[i]); spareSprites.Add(libSpr[i]); lib.RemoveAt(i); libSpr.RemoveAt(i); removed++;
                }
                if (removed > 0) { Messages.Show(ModKeys.NoDoubleExtras, "Laika: " + removed + " installed extra(s) not offered"); }
            }

            int target = all ? Slots : GameExtras;
            while (sel.Count < target && lib.Count > 0)
            {
                int index = UnityEngine.Random.Range(0, lib.Count);
                sel.Add(lib[index]); spr.Add(libSpr[index]);
                lib.RemoveAt(index); libSpr.RemoveAt(index);
            }
            // The game's ExtrasGo reads three entries: pad with installed ones, whose slots
            // AfterExtrasGo hides again.
            realExtras[page.GetInstanceID()] = sel.Count;
            int offered = sel.Count;
            for (int i = 0; sel.Count < GameExtras && i < spareItems.Count; i++) { sel.Add(spareItems[i]); spr.Add(spareSprites[i]); }

            ToolRackLevel(page, sel);
            Diag(offered + " offered" + (sel.Count > offered ? ", " + (sel.Count - offered) + " padding slot(s) hidden" : ""));
            if (all) { Messages.Show(ModKeys.LaikaAllExtras, "Laika: " + offered + " extras offered"); }
        }

        // Adds the extras this page lacks (by prefab name) from the other catalogue pages in memory,
        // with their sprites; the other pages' lists are only read.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Borrow(EngineComponentsCataloguePage page, List<GameObject> sel, List<GameObject> lib, List<Sprite> libSpr)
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
                if (sel.Count + lib.Count >= Slots) { break; }
            }
            Diag(added + " extra(s) borrowed from other catalogue pages");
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

        // Diagnostics for the test of 2026-11-28 (extras unchanged in game): only with debug
        // messages on, into output_log.txt and the log file.
        static void Diag(string text)
        {
            if (Messages.Enabled) { Settings.Log("Laika extras: " + text); }
        }

        static int Count<T>(List<T> list) { return list == null ? -1 : list.Count; }

        static string PathOf(Transform t)
        {
            string path = t == null ? "?" : t.name;
            for (Transform p = t == null ? null : t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
            return path;
        }

        // Same substitution as the game (level 1 -> upgrade to level 2, level 2 -> level 3; at level
        // 3 the base prefab stays), for every entry instead of only the first three.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ToolRackLevel(EngineComponentsCataloguePage page, List<GameObject> sel)
        {
            var levels = page.prefabExtrasUpgradeLvls;
            GameObject car = GameObject.FindWithTag("CarLogic");
            ExtraUpgrades upgrades = car == null ? null : car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
            if (upgrades == null || levels == null || levels.Count < 2) { return; }
            for (int i = 0; i < sel.Count; i++)
            {
                if (sel[i].transform.name != ToolRack) { continue; }
                if (upgrades.toolRackLevel == 1) { sel[i] = levels[0]; }
                else if (upgrades.toolRackLevel == 2) { sel[i] = levels[1]; }
            }
        }

        // Is this catalogue extra already on the car? ExtraComponent.componentID 0..4 are roof rack,
        // bull bar, mud guards, digital dash and light rack (ExtraComponent.ActionPart2 calls the
        // matching Fitted method, which sets <name>Installed); the tool rack is owned at its top
        // level 3 (below that the game offers the next level); the replacement door is a
        // FixDoorScript prefab whose delivery sets CarPerformance.carDoorRepaired.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool Owned(GameObject prefab, ExtraUpgrades upgrades, CarPerformance performance)
        {
            if (prefab == null) { return false; }
            FixDoorScript door = prefab.GetComponent(typeof(FixDoorScript)) as FixDoorScript;
            if (door != null && door.isReplacementDoor) { return performance != null && performance.carDoorRepaired; }
            if (upgrades == null) { return false; }
            if (prefab.transform.name == ToolRack) { return upgrades.toolRackInstalled && upgrades.toolRackLevel >= 3; }
            ExtraComponent extra = prefab.GetComponent(typeof(ExtraComponent)) as ExtraComponent;
            if (extra == null) { return false; }
            switch (extra.componentID)
            {
                case 0: return upgrades.roofRackInstalled;
                case 1: return upgrades.bullBarInstalled;
                case 2: return upgrades.mudGuardsInstalled;
                case 3: return upgrades.dashUIInstalled;
                case 4: return upgrades.lightRackInstalled;
                default: return false;
            }
        }

        // Always 2 plain paints (slots 1-2), 2 pearl paints (metallic cans, slots 3-4), and 3 decals
        // (slots 5-7) (user, test 8, 2026-11-28): the game's 4 picks go back into the pool, and the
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
            Draw(decals, Math.Min(Slots - picked.Count, decals.Count), picked);
            Draw(plain, Math.Min(Slots - picked.Count, plain.Count), picked);
            Draw(pearl, Math.Min(Slots - picked.Count, pearl.Count), picked);
            foreach (int i in picked) { sel.Add(lib[i]); spr.Add(libSpr[i]); }
            picked.Sort();
            for (int k = picked.Count - 1; k >= 0; k--) { lib.RemoveAt(picked[k]); libSpr.RemoveAt(picked[k]); }
            Messages.Show(ModKeys.LaikaMorePaints, "Laika: " + sel.Count + " paints and decals offered");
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
        static void GoExtras(EngineComponentsCataloguePage page)
        {
            var sel = page.prefabExtrasSelected;
            var spr = page.prefabExtrasSprites;
            if (sel == null || spr == null) { return; }
            int n = Math.Min(Math.Min(sel.Count, spr.Count), Slots);
            for (int i = GameExtras; i < n; i++) { FillSlot(page, i, sel[i], spr[i], false); }
            int real;
            if (realExtras.TryGetValue(page.GetInstanceID(), out real))
            {
                for (int i = real; i < GameExtras && i < n; i++) { HideSlot(page, i); }
            }
        }

        // Hides a slot the game filled with a padding entry: the icon, its text, and its price.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void HideSlot(EngineComponentsCataloguePage page, int index)
        {
            GameObject target = Target(page, index);
            if (target == null) { return; }
            var relay = target.GetComponent(typeof(CataloguePagePurchaseRelay)) as CataloguePagePurchaseRelay;
            if (relay != null && relay.descObj != null) { relay.descObj.transform.parent.gameObject.SetActive(false); }
            if (relay != null && relay.priceBackdrop != null) { relay.priceBackdrop.transform.parent.gameObject.SetActive(false); }
            target.SetActive(false);
        }

        // The paints and decals page shares the slots with the extras page, and PaintDecalsGo only
        // sets the sprites of the first three, expecting them visible. With every extra installed
        // they stayed hidden from the extras page, so the paint page showed only some offers
        // (user, test 6, 2026-11-28: all extras installed, three offers at 40 could not be bought).
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ShowHiddenSlots(EngineComponentsCataloguePage page)
        {
            int real;
            if (!realExtras.TryGetValue(page.GetInstanceID(), out real)) { return; }
            for (int i = real; i < GameExtras; i++)
            {
                GameObject target = Target(page, i);
                if (target == null) { continue; }
                target.SetActive(true);
                var relay = target.GetComponent(typeof(CataloguePagePurchaseRelay)) as CataloguePagePurchaseRelay;
                if (relay != null && relay.descObj != null) { relay.descObj.transform.parent.gameObject.SetActive(true); }
                if (relay != null && relay.priceBackdrop != null) { relay.priceBackdrop.transform.parent.gameObject.SetActive(true); }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void GoPaints(EngineComponentsCataloguePage page)
        {
            var sel = page.prefabPaintDecalsSelected;
            var spr = page.prefabPaintDecalsSprites;
            if (sel == null || spr == null) { return; }
            int n = Math.Min(Math.Min(sel.Count, spr.Count), Slots);
            for (int i = GamePaints; i < n; i++) { FillSlot(page, i, sel[i], spr[i], true); }
        }

        static GameObject Target(EngineComponentsCataloguePage page, int index)
        {
            switch (index)
            {
                case 0: return page.componentTarget1;
                case 1: return page.componentTarget2;
                case 2: return page.componentTarget3;
                case 3: return page.componentTarget4;
                case 4: return page.componentTarget5;
                case 5: return page.componentTarget6;
                default: return page.componentTarget7;
            }
        }

        // What ExtrasGo / PaintDecalsGo do for a visible slot: sprite, colour (paint can colour,
        // decal material colour, white for extras), header and description text, price text, and
        // the slot, its text and its price shown (the game hid them).
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void FillSlot(EngineComponentsCataloguePage page, int index, GameObject item, Sprite sprite, bool paint)
        {
            GameObject target = Target(page, index);
            if (target == null || item == null) { return; }
            var relay = target.GetComponent(typeof(CataloguePagePurchaseRelay)) as CataloguePagePurchaseRelay;
            var renderer = target.GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
            if (relay == null || renderer == null) { return; }

            target.SetActive(true);
            renderer.sprite = sprite;
            if (!paint) { renderer.color = new Color(255f, 255f, 255f); }
            else
            {
                var can = item.GetComponent(typeof(PaintCan)) as PaintCan;
                var extra = item.GetComponent(typeof(ExtraComponent)) as ExtraComponent;
                if (can != null) { renderer.color = can.canColor; }
                else if (extra != null) { renderer.color = extra.materialColour; }
            }

            var engine = item.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (relay.descObj != null)
            {
                relay.descObj.transform.parent.gameObject.SetActive(true);
                if (engine != null)
                {
                    var header = relay.descObj.transform.parent.GetComponent(typeof(TextMeshPro)) as TextMeshPro;
                    var text = relay.descObj.GetComponent(typeof(TextMeshPro)) as TextMeshPro;
                    if (header != null) { header.text = Language.Get(engine.componentHeader, "Inspector_UI"); }
                    if (text != null) { text.text = Language.Get(engine.flavourTextDetailed, "Inspector_UI"); }
                }
            }
            if (relay.priceBackdrop != null)
            {
                relay.priceBackdrop.transform.parent.gameObject.SetActive(true);
                var pickup = item.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                var price = relay.priceBackdrop.transform.parent.GetComponent(typeof(TextMeshPro)) as TextMeshPro;
                if (price != null && pickup != null) { price.text = pickup.buyValue.ToString(); }
            }
        }
    }
}
