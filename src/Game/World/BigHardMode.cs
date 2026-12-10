using System;
using System.IO;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Hard mode (key HardMode, docs/game/world.md#hard-mode): its game side is the reset of the save
    // when it was switched on, the AI traffic held at the maximum, a new game's money in Hard+, and
    // the values per level (BigHardModeRules): the hooks below for what only Hard mode changes, and
    // the existing mods' sites, which read the level through the accessors here (economy, fuel
    // price, wear, shop stock, sell values, roads). The mod rules (BigHardModeRules) act through the
    // catalog in the app, the in-game menus, and Settings.
    //
    // The reset needs no patch site: Reset runs from MenuStart, the prefix of MainMenuBook.Start, so
    // the save is rewritten before the title book reads money, route level, and tutorial state and
    // long before the game scene loads anything. The app writes the marker (MarkerFile in the
    // settings folder) only while the game is closed, so a reset never meets a running scene.
    public static class BigHardMode
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.HardMode);

        // Hard mode is on at either level.
        internal static bool On { get { return BigHardModeRules.IsLevel(on.Value); } }

        // 0 off, 1 Hard, 2 Hard+ (BigHardModeRules.LevelOf). The level is set in the app only, so it
        // stays the same for a game session.
        // Cached per mods.ini value, since the wear sites read it every frame.
        internal static int HardLevel
        {
            get
            {
                string value = on.Value;
                if (!ReferenceEquals(value, levelValue)) { level = BigHardModeRules.LevelOf(value); levelValue = value; }
                return level;
            }
        }

        static string levelValue;
        static int level;

        internal static bool IsHardPlus { get { return HardLevel == BigHardModeRules.LevelHardPlus; } }

        // The values of the current level (BigHardModeRules, docs/game/world.md#hard-mode); the
        // game's value while Hard mode is off.
        internal static int RotationDays { get { return BigHardModeRules.RotationDays(HardLevel); } }
        internal static float TradeShare { get { return BigHardModeRules.TradeShare(HardLevel); } }
        internal static int FuelCents { get { return BigHardModeRules.FuelCents(HardLevel); } }
        internal static float WearFactor { get { return BigHardModeRules.WearFactor(HardLevel); } }
        internal static float PartSellPrice { get { return BigHardModeRules.PartSellPrice(HardLevel); } }

        // The count of a shop item kind or of one tyre kind while Hard mode is on: an own roll in the
        // level's range (made after the game's roll, which is kept for the random sequence), never
        // more than the shop's places; false: the game's or the shop mod's count.
        internal static bool ShopStock(BigHardModeRules.StockKind kind, int places, out int count)
        {
            int min, max;
            count = 0;
            if (!BigHardModeRules.StockRange(HardLevel, kind, out min, out max)) { return false; }
            count = HelperShopRules.HardStock(min, max, UnityEngine.Random.Range(min, max + 1), places);
            return true;
        }

        // A tyre: its EngineComponent has grip (the engine parts and extras have none).
        internal static bool IsTyre(ObjectPickup pickup)
        {
            EngineComponent c = pickup.GetComponent(typeof(EngineComponent)) as EngineComponent;
            return c != null && (c.roadGrip > 0f || c.wetGrip > 0f || c.offRoadGrip > 0f);
        }

        // From SceneStart, at the start of the game scene: the scene-start values of the level. None
        // yet; the field writes and components of the values per level start here.
        public static void Attach(RouteGenerator rg)
        {
            if (!On || rg == null) { return; }
            Log(Level.Debug, "Hard mode: level " + HardLevel + " in this scene");
        }

        // From MenuStart: a pending reset is carried out; with Hard mode off the marker is only
        // removed (a hand-edited mods.ini). The marker is deleted only when every step worked; all
        // steps can be repeated, so a failed reset is tried again at the next title screen.
        public static void Reset()
        {
            string file = SettingsFolder.File(BigHardModeRules.MarkerFile);
            if (!File.Exists(file)) { return; }
            if (!On)
            {
                File.Delete(file);
                Log(Level.Info, "Hard mode is off: its reset marker was removed without a reset");
                return;
            }
            if (!BigHardModeRules.ParseMarker(File.ReadAllText(file)))
            {
                File.Delete(file);
                Log(Level.Warn, "Hard mode: " + BigHardModeRules.MarkerFile + " holds no pending reset; removed without a reset");
                return;
            }
            int failed = 0;
            int storages = ResetInventory(ref failed);
            int changed = 0;
            foreach (EcoLaikaFanRules.KeyChange k in BigHardModeRules.ResetKeys(on.Value))
            {
                try
                {
                    switch (k.Op)
                    {
                        case EcoLaikaFanRules.KeyOp.Int: ES2.Save(k.Value, k.Key); changed++; break;
                        case EcoLaikaFanRules.KeyOp.Bool: ES2.Save(k.Value != 0, k.Key); changed++; break;
                        default: if (ES2.Exists(k.Key)) { ES2.Delete(k.Key); changed++; } break;
                    }
                }
                catch (Exception e) { failed++; Log(Level.Error, "Hard mode: reset of key " + k.Key + ": " + e.Message); }
            }
            if (failed > 0)
            {
                Log(Level.Error, "Hard mode: save reset incomplete (" + failed + " steps failed); it is tried again at the next title screen");
                return;
            }
            File.Delete(file);
            Log(Level.Info, "Hard mode: save reset (" + on.Value + ", " + changed + " keys, cargo and home storage contents emptied, " + storages + " home storages kept), marker removed");
        }

        // Empties boot, roof rack, baskets, and the home storages: the whole inventory file goes,
        // then the flags of the bought home storages are written back, so the shelves stay (the
        // boot's load starts their loads on the flag and finds no items). Returns the storages kept.
        static int ResetInventory(ref int failed)
        {
            var kept = new System.Collections.Generic.List<string>();
            try
            {
                foreach (string flag in BigHardModeRules.HomeStorageFlags)
                {
                    if (ES2.Exists(flag)) { kept.Add(flag); }
                }
                if (ES2.Exists(BigHardModeRules.InventoryFile)) { ES2.Delete(BigHardModeRules.InventoryFile); }
                foreach (string flag in kept) { ES2.Save(true, flag); }
            }
            catch (Exception e) { failed++; Log(Level.Error, "Hard mode: reset of the inventory: " + e.Message); }
            return kept.Count;
        }

        // From MenuStart: while Hard mode is on, the title book's AI traffic density is held at its
        // maximum. The save gets it at once (the book reads aiCount in its Start, after this
        // prefix); the component keeps the book's value there and its drop-down closed.
        public static void LockTraffic(MainMenuBook book)
        {
            if (!On || book == null) { return; }
            if (!ES2.Exists("aiCount") || ES2.Load<int>("aiCount") != BigHardModeRules.TrafficDensity) { ES2.Save(BigHardModeRules.TrafficDensity, "aiCount"); }
            var keeper = book.gameObject.AddComponent(typeof(HardModeTrafficLock)) as HardModeTrafficLock;
            if (keeper != null) { keeper.Book = book; }
        }

        // Postfix of MainMenuClickers.EraseSaveData (both ways to start a new game): in Hard+ the
        // new game starts with Hard+'s money instead of the game's 100 (the scene loads moneyAmount
        // only when it exists). The cents key of Money with cents is written with it, so both agree.
        public static void NewGame(MainMenuClickers menu)
        {
            int money;
            if (!BigHardModeRules.NewGameMoney(on.Value, out money)) { return; }
            try
            {
                ES2.Save(money, EcoMoneyCentsRules.WholeKey);
                ES2.Save(EcoMoneyCentsRules.Encode(money, 0), EcoMoneyCentsRules.SaveKey);
                Log(Level.Info, "Hard mode: new game starts with " + money);
            }
            catch (Exception e) { Log(Level.Error, "Hard mode: new game money: " + e.Message); }
        }
    }

    // On the title book while Hard mode is on: the AI traffic density stays at the maximum (the
    // quality presets of MainMenuBook.ChangeQuality set it lower, and SetGameplayValues writes the
    // book's value to aiCount whenever the gameplay page opens or closes), and the game's own
    // drop-down (aiTrafficDensityTextObj, the current language's, chosen in the book's Start) takes
    // no clicks and is dimmed like the greyed rows of the mod menus. Only the game's drop-down is
    // touched: the options book's mod menu clones it, and MenuRow.Button gives the clone its
    // collider and full alpha back.
    public class HardModeTrafficLock : MonoBehaviour
    {
        // The dimmed row's alpha (MenuRow.Blocked fades to 40 %).
        const float DimAlpha = 0.4f;

        internal MainMenuBook Book;
        GameObject row;
        UILabel label;
        Collider click;
        UIPopupList popup;

        void LateUpdate()
        {
            if (Book == null || Book.aiTrafficDensityTextObj == null) { return; }
            if (Book.aiTrafficDensitySetting != BigHardModeRules.TrafficDensity)
            {
                Book.aiTrafficDensitySetting = BigHardModeRules.TrafficDensity;
                Book.UpdateAITrafficDensity();
            }
            if (row != Book.aiTrafficDensityTextObj)
            {
                row = Book.aiTrafficDensityTextObj;
                label = row.GetComponent(typeof(UILabel)) as UILabel;
                click = row.GetComponent(typeof(Collider)) as Collider;
                popup = row.GetComponent(typeof(UIPopupList)) as UIPopupList;
            }
            if (click != null && click.enabled) { click.enabled = false; }
            if (popup != null && popup.isOpen) { popup.Close(); }
            // The game's fades and hover colours set the alpha again; it is capped every frame.
            if (label != null && label.alpha > DimAlpha) { label.alpha = DimAlpha; }
        }
    }
}
