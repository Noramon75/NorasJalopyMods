using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Laika catalogue (EngineComponentsCataloguePage: 17 full town pages, 16 stubs, and the page of
    // the start-area shop with only 3 extras and no paints): the page picks 3 extras and 4 of the 33 paints and
    // decals at its start, and its Go methods
    // hide the target slots 4 to 7. The postfix hooks (on the single ret of SelectExtras,
    // SelectPaintDecals, ExtrasGo and PaintDecalsGo) add the missing picks and fill the extra
    // slots exactly like the game fills the first ones. The page has seven slots (Icon1..Icon7),
    // so seven is the maximum for both lists. docs/game/laika-dealer.md. Used by
    // Laika shops stock all extras, Paints and decals: more per shop, Extras cannot be bought twice, and Hard+'s tool
    // rack and digital dash limits (hook CataloguePage).
    public static class HelperLaikaCatalogue
    {
        internal const int Slots = 7;
        const int GameExtras = 3;
        internal const string ToolRack = "Upgrade06_ToolRack";
        const int DigitalDashId = 3;
        // Per page (instance id): how many of the first three extra slots hold a real offer; the
        // rest only pad the game's three-entry lists and are hidden in ExtrasGo.
        static readonly Dictionary<int, int> realExtras = new Dictionary<int, int>();

        [MethodImpl(MethodImplOptions.NoInlining)]
        // once: Extras cannot be bought twice; rack: Hard+ (BigHardModeRules.ToolRackOffered).
        internal static void SelectExtras(EngineComponentsCataloguePage page, bool all, bool once, bool rack)
        {
            var sel = page.prefabExtrasSelected;
            var spr = page.prefabExtrasSprites;
            var lib = page.prefabExtras;
            var libSpr = page.prefabExtrasSpritesLibrary;
            // The stub pages (1 extra, no paints) make the game's own pick fail before this runs.
            if (sel == null || spr == null || lib == null || libSpr == null || sel.Count != GameExtras || spr.Count != sel.Count || lib.Count != libSpr.Count) { return; }
            // The start-area shop's page has only 3 extras; the others are borrowed from a full town page.
            if (all && sel.Count + lib.Count < Slots) { QolLaikaAllExtras.Borrow(page, sel, lib, libSpr); }

            var spareItems = new List<GameObject>();
            var spareSprites = new List<Sprite>();
            if (once || rack)
            {
                GameObject car = Scene.CarObject();
                ExtraUpgrades upgrades = car == null ? null : car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
                CarPerformance performance = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
                for (int i = sel.Count - 1; i >= 0; i--)
                {
                    if (!Withheld(page, sel[i], upgrades, performance, once, rack)) { continue; }
                    spareItems.Add(sel[i]); spareSprites.Add(spr[i]); sel.RemoveAt(i); spr.RemoveAt(i);
                }
                for (int i = lib.Count - 1; i >= 0; i--)
                {
                    if (!Withheld(page, lib[i], upgrades, performance, once, rack)) { continue; }
                    spareItems.Add(lib[i]); spareSprites.Add(libSpr[i]); lib.RemoveAt(i); libSpr.RemoveAt(i);
                }
                // The prefab names, so a log shows which extras a page held back (Hard+'s digital dash).
                if (spareItems.Count > 0)
                {
                    var names = new List<string>();
                    foreach (GameObject item in spareItems) { names.Add(item != null ? item.name : "null"); }
                    Log(Level.Info, "Laika: " + spareItems.Count + " extra(s) not offered: " + string.Join(", ", names.ToArray()));
                }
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
            if (all) { Log(Level.Info, "Laika: " + offered + " extras offered"); }
        }

        // An extra the page does not offer: installed or bought already (Extras cannot be bought twice), or the tool
        // rack and the digital dash Hard+ withholds. The game's SelectExtras has already put the next level's prefab
        // (prefabExtrasUpgradeLvls) in place of the base tool rack, so those count as the tool rack.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool Withheld(EngineComponentsCataloguePage page, GameObject prefab, ExtraUpgrades upgrades, CarPerformance performance, bool once, bool rack)
        {
            if (once && (QolNoDoubleExtras.Owned(prefab, upgrades, performance) || QolNoDoubleExtras.Waiting(prefab))) { return true; }
            if (!rack || prefab == null) { return false; }
            if (IsDigitalDash(prefab) && !BigHardModeRules.DashOffered(BigHardMode.HardLevel)) { return true; }
            if (upgrades == null) { return false; }
            bool toolRack = prefab.transform.name == ToolRack || (page.prefabExtrasUpgradeLvls != null && page.prefabExtrasUpgradeLvls.Contains(prefab));
            return toolRack && !BigHardModeRules.ToolRackOffered(BigHardMode.HardLevel, upgrades.toolRackInstalled ? upgrades.toolRackLevel : 0);
        }

        // The digital dash extra: the prefab whose ExtraComponent.componentID is 3, the number the game's
        // fitting code uses (ExtraComponent.ActionPart2 calls the dash's Fitted method).
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool IsDigitalDash(GameObject prefab)
        {
            ExtraComponent extra = prefab.GetComponent(typeof(ExtraComponent)) as ExtraComponent;
            return extra != null && extra.componentID == DigitalDashId;
        }

        // Same substitution as the game (level 1 -> upgrade to level 2, level 2 -> level 3; at level
        // 3 the base prefab stays), for every entry instead of only the first three.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ToolRackLevel(EngineComponentsCataloguePage page, List<GameObject> sel)
        {
            var levels = page.prefabExtrasUpgradeLvls;
            GameObject car = Scene.CarObject();
            ExtraUpgrades upgrades = car == null ? null : car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
            if (upgrades == null || levels == null || levels.Count < 2) { return; }
            for (int i = 0; i < sel.Count; i++)
            {
                if (sel[i].transform.name != ToolRack) { continue; }
                if (upgrades.toolRackLevel == 1) { sel[i] = levels[0]; }
                else if (upgrades.toolRackLevel == 2) { sel[i] = levels[1]; }
            }
        }

        // The extras page was just filled: takes out what the player has bought or fitted since the
        // offers were picked, moves the others up, and hides the free slots. The game's ExtrasGo reads
        // three entries, so fewer offers are padded with the ones taken out.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void TakeOutBought(EngineComponentsCataloguePage page)
        {
            var sel = page.prefabExtrasSelected;
            var spr = page.prefabExtrasSprites;
            int real;
            if (sel == null || spr == null || sel.Count != spr.Count || !realExtras.TryGetValue(page.GetInstanceID(), out real)) { return; }
            GameObject car = Scene.CarObject();
            ExtraUpgrades upgrades = car == null ? null : car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
            CarPerformance performance = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            int before = real;
            for (int i = Math.Min(real, sel.Count) - 1; i >= 0; i--)
            {
                if (!Withheld(page, sel[i], upgrades, performance, true, false)) { continue; }
                Log(Level.Info, "Laika: " + sel[i].name + " taken out of the shop");
                GameObject item = sel[i];
                Sprite sprite = spr[i];
                sel.RemoveAt(i); spr.RemoveAt(i);
                if (sel.Count < GameExtras) { sel.Add(item); spr.Add(sprite); }
                real--;
            }
            if (real == before) { return; }
            realExtras[page.GetInstanceID()] = real;
            for (int i = 0; i < real; i++) { FillSlot(page, i, sel[i], spr[i], false); }
            for (int i = real; i < Slots; i++) { HideSlot(page, i); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void GoExtras(EngineComponentsCataloguePage page)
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
        // (all extras installed, three offers at 40 could not be bought).
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void ShowHiddenSlots(EngineComponentsCataloguePage page)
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
        internal static void FillSlot(EngineComponentsCataloguePage page, int index, GameObject item, Sprite sprite, bool paint)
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
                // The page's price as the game's slots show it (Part prices by economy).
                if (price != null && pickup != null) { price.text = EcoPartPrices.Price(pickup, page).ToString(); }
            }
        }
    }
}
