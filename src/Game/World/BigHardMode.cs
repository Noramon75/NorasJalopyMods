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
        // more than the shop's places; false: the game's or the shop mod's count. petrolStation tells a
        // petrol station from a town shop (tyres only, HelperShopRules.IsPetrolStation).
        internal static bool ShopStock(BigHardModeRules.StockKind kind, int places, bool petrolStation, out int count)
        {
            int min, max;
            count = 0;
            if (!BigHardModeRules.StockRange(HardLevel, kind, petrolStation, out min, out max)) { return false; }
            count = HelperShopRules.HardStock(min, max, UnityEngine.Random.Range(min, max + 1), places);
            return true;
        }

        // Replaces the four Random.Range(3, 7) of RouteGenerator.RouteDistances (the lengths of the
        // map's routes in pieces of 70 map km; it also runs after sleeping and on the map's page
        // turns). The game's roll is made first; Hard mode then draws in its level's range, which
        // stays inside the game's 3 to 6, so map lines, signs, stop-off rolls, and spawning need
        // nothing else.
        public static int RouteLength(int min, int max)
        {
            int roll = UnityEngine.Random.Range(min, max);
            if (!On) { return roll; }
            return BigHardModeRules.RouteLength(HardLevel, roll, UnityEngine.Random.value);
        }

        // In RouteGenerator.GetRoute1..3 (route n), after the game's stop-off roll and before the
        // segments are gathered: routeNStopOffPoint is the piece of the stop-off (0: none, which the
        // game sets for routes of 3 pieces) and routeNStopOff its index into the stop-off prefabs (0
        // the petrol station, 1 the scrapyard, as the map icon and the stop-off's sign read it). Hard
        // turns a scrapyard into a petrol station or into no stop-off, Hard+ removes scrapyards; a
        // petrol station stays only on routes long enough for the level (BigHardModeRules.StopOff).
        // Without a stop-off piece every slot of the route takes the gatherer's normal segment branch.
        public static void StopOffs(RouteGenerator rg, int route)
        {
            if (!On || rg == null) { return; }
            int point = route == 1 ? rg.route1StopOffPoint : route == 2 ? rg.route2StopOffPoint : rg.route3StopOffPoint;
            int index = route == 1 ? rg.route1StopOff : route == 2 ? rg.route2StopOff : rg.route3StopOff;
            int game = point == 0 ? BigHardModeRules.NoStopOff : index;
            int length = route == 1 ? rg.route1Distance : route == 2 ? rg.route2Distance : rg.route3Distance;
            int kind = BigHardModeRules.StopOff(HardLevel, game, UnityEngine.Random.value, length);
            if (kind == game) { return; }
            if (kind == BigHardModeRules.NoStopOff) { point = 0; index = 0; }
            else { index = kind; }
            switch (route)
            {
                case 1: rg.route1StopOffPoint = point; rg.route1StopOff = index; break;
                case 2: rg.route2StopOffPoint = point; rg.route2StopOff = index; break;
                default: rg.route3StopOffPoint = point; rg.route3StopOff = index; break;
            }
            Log(Level.Debug, "Hard mode: route " + route + " stop-off " + game + " -> " + kind + " (-1: none)");
        }

        // In SpawnContinue.SpawnCrates, after the game's roll of the piece's crates (num) and before
        // its loop: Hard+ keeps each crate with its chance (Hard keeps all).
        public static int CrateCount(int count)
        {
            if (!On) { return count; }
            int kept = BigHardModeRules.CrateCount(HardLevel, count, () => UnityEngine.Random.value);
            if (kept != count) { Log(Level.Debug, "Hard mode: " + kept + " of " + count + " crates on this piece"); }
            return kept;
        }

        // In BoxContents.SpawnContents, in front of "if (rndContents != 0)", after the game's count and
        // its two extra rolls (and Fully stocked crates): the count of goods is capped at the level's
        // share of the slots the crate's good uses, and stored to the crate's itemsInBox.
        public static int CrateItems(int count, BoxContents box)
        {
            if (!On || box == null || box.slots == null) { return count; }
            int slots = BigHardModeRules.CrateSlots(box.rndContents, box.boxSize, box.slots.Length);
            return BigHardModeRules.CrateGoodsCount(HardLevel, count, slots);
        }

        // Replaces Random.Range(0, 6) of BoxContents.Start (rndContents, the crate's good); the game's
        // roll is made first. Hard+ halves the chance of alcohol.
        public static int CrateGoods(int min, int max)
        {
            int roll = UnityEngine.Random.Range(min, max);
            if (!On || roll != 0 || BigHardModeRules.WineShare(HardLevel) >= 1f) { return roll; }
            return BigHardModeRules.CrateGood(HardLevel, roll, UnityEngine.Random.value, UnityEngine.Random.Range(1, max));
        }

        // Prefix of mainMenu.OpenReturnHome (the click on the pause menu's "Return home", which opens the
        // confirmation page) and of mainMenu.RestartDemo (the travel book's restart, which also ends at
        // home): true refuses it. Hard+ forbids returning home, so the click shows a short
        // line and the pause menu stays as it is; the entry itself is faded by the pause menu's mod
        // component (AutoPauseModMenu).
        public static bool ReturnHome(mainMenu menu)
        {
            if (BigHardModeRules.ReturnHomeAllowed(HardLevel)) { return false; }
            MessageOverlay.AddNote(BigHardModeRules.ReturnHomeRefused, Time.realtimeSinceStartup);
            Log(Level.Debug, "Hard mode: return home refused");
            return true;
        }

        // DragRigidbody.SetEngineCompUI1: the notepad's durability label of a car part or tyre
        // ("<Condition> : x/y") takes its text through here; Hard+ shows none (the colour the game sets
        // after it stays on an empty label).
        public static void NotepadDurability(UILabel label, string text)
        {
            label.text = BigHardModeRules.NotepadDurability(HardLevel, text);
        }

        // Postfix of doorKnocking.SlideCashUnderDoor: the cash the game just put under the door (the
        // last child of cashSpawnLoc, value and note set by the route level) gets the level's share.
        // Hard+ guests slide none (CheatMotelGuestMoney.GuestRoll).
        public static void AfterCashSlid(doorKnocking door)
        {
            if (!On || door == null || door.cashSpawnLoc == null || door.cashSpawnLoc.childCount == 0) { return; }
            Transform note = door.cashSpawnLoc.GetChild(door.cashSpawnLoc.childCount - 1);
            looseCash cash = note.GetComponent(typeof(looseCash)) as looseCash;
            if (cash == null) { return; }
            int game = cash.cashValue;
            cash.cashValue = BigHardModeRules.GuestMoney(HardLevel, game);
            TextMesh text = note.childCount > 0 ? note.GetChild(0).GetComponent(typeof(TextMesh)) as TextMesh : null;
            if (text != null) { text.text = cash.cashValue.ToString(); }
            Log(Level.Debug, "Hard mode: a guest slides " + cash.cashValue + " instead of " + game);
        }

        // Motels whose price was raised (instance ids): SetMotelPrice adds to roomPrice, so a second
        // call must not raise it again.
        static readonly System.Collections.Generic.HashSet<int> pricedMotels = new System.Collections.Generic.HashSet<int>();

        // Postfix of MotelLogic.SetMotelPrice (once per spawned motel, Hub_CitySpawn): Hard+'s room
        // price. The sign gets the new price; the receptionist's speech and the payment read roomPrice.
        public static void AfterMotelPrice(MotelLogic motel)
        {
            if (!On || motel == null) { return; }
            int price = BigHardModeRules.MotelPrice(HardLevel, motel.roomPrice);
            if (price == motel.roomPrice || !pricedMotels.Add(motel.GetInstanceID())) { return; }
            int game = motel.roomPrice;
            motel.roomPrice = price;
            TMPro.TextMeshPro sign = motel.motelPrice == null ? null : motel.motelPrice.GetComponent(typeof(TMPro.TextMeshPro)) as TMPro.TextMeshPro;
            if (sign != null) { sign.text = price.ToString(); }
            Log(Level.Debug, "Hard mode: motel room " + price + " instead of " + game);
        }

        // Border fines: these replace the game's constant 10 per found good (banned or stolen: the
        // guard's spoken sums in the coroutines BannedGoodsFound, StolenGoodsFound,
        // StolenAndBannedGoodsFound, DrivingFine, and the charge in BorderLogic.FinePaid) and per
        // driving offence (CarLogic.TrafficLightPenalty and PenaltyUp, which add to penaltyFare, the
        // ticket's sum), so the guard, the ticket, and the wallet show the same amount.
        public static int FinePerGood() { return BigHardModeRules.FinePerGood(HardLevel); }
        public static int FinePerOffence() { return BigHardModeRules.FinePerOffence(HardLevel); }

        // BorderLogic.FinePaid: the wallet in both tests "fine > totalWealth" (goods and driving
        // fine). In Hard mode the fine is always paid when the wallet is handed over; the game's
        // subtraction after the test then takes the wallet below 0 when it does not cover the fine,
        // and FinePaidInsufficiantFunds (the car released with the fine owed, RepayFine at the next
        // border) is never reached. The cents of Money with cents stay as they are (-15 with 30 cents
        // is -14.70).
        public static int FineFunds(int wealth)
        {
            int funds = BigHardModeRules.FineFunds(HardLevel, wealth);
            if (funds != wealth) { Log(Level.Debug, "Hard mode: border fine paid in full from a wallet of " + wealth); }
            return funds;
        }

        // The Shop.Trigger coroutine, the wallet handed over at the counter: the wallet (with the
        // cents of Money with cents) that the test "wallet < totalPrice" compares. A player in debt
        // can sell in Hard mode (BigHardModeRules.CheckoutFunds); buying stays refused, by this test
        // and by the shop's test per added good ("wallet >= totalPrice + buyValue").
        public static float CheckoutFunds(float funds, Shop shop)
        {
            if (shop == null) { return funds; }
            float result = BigHardModeRules.CheckoutFunds(HardLevel, funds, shop.totalPrice);
            if (result != funds) { Log(Level.Debug, "Hard mode: a sale of " + (-shop.totalPrice) + " accepted from a wallet of " + funds); }
            return result;
        }

        // Hard+'s second banned good per post (instance id); kept here and not in the save, since the
        // economy state it comes from is saved.
        static readonly System.Collections.Generic.Dictionary<int, int> secondBanned = new System.Collections.Generic.Dictionary<int, int>();

        // From FixBannedGoods.Set, in the start coroutine of BorderLogic after the game's table and in
        // front of the sign (gameSlot: the slot the game computed, which depends on a load): the first
        // good by border (slot route level - 1), in Hard+ the second (slot route level).
        internal static void BannedGoods(BorderLogic border, RouteGenerator route, int gameSlot)
        {
            int level = HardLevel;
            int first = BigHardModeRules.FirstBanned(level, gameSlot, route.routeLevel, route.economyState);
            int second = BigHardModeRules.SecondBanned(level, route.routeLevel, route.economyState);
            Log(Level.Debug, "Hard mode: banned goods at " + border.name + " (route level " + route.routeLevel + ", economy state " + route.economyState + "): "
                + border.bannedNumber + " -> " + (first >= 0 ? first : border.bannedNumber) + (second >= 0 ? ", second " + second : ""));
            if (first >= 0) { border.bannedNumber = first; }
            secondBanned[border.GetInstanceID()] = second;
        }

        // Hard+'s second banned good of the post, or -1.
        internal static int SecondBannedGood(BorderLogic border)
        {
            int good;
            return border != null && secondBanned.TryGetValue(border.GetInstanceID(), out good) ? good : -1;
        }

        // After the game's sign (CheatNoIllegalGoods.Signage): Hard+ shows the second good's sign too.
        // The post's board shows all six goods; each banned sign is the prohibition mark over its own
        // good's picture, shown by moving it to local (0, 0, 0) as SpawnSignage does for the first.
        internal static void SecondSign(BorderLogic border)
        {
            int good = SecondBannedGood(border);
            GameObject[] signs = border == null ? null : border.bannedSigns;
            if (good < 0 || signs == null || good >= signs.Length || signs[good] == null) { return; }
            signs[good].transform.localPosition = Vector3.zero;
            Log(Level.Debug, "Hard mode: second banned sign " + signs[good].name + " shown");
        }

        // A tyre: its EngineComponent has grip (the engine parts and extras have none).
        internal static bool IsTyre(ObjectPickup pickup)
        {
            EngineComponent c = pickup.GetComponent(typeof(EngineComponent)) as EngineComponent;
            return c != null && (c.roadGrip > 0f || c.wetGrip > 0f || c.offRoadGrip > 0f);
        }

        // From SceneStart, at the start of the game scene (before any route spawns): the scene-start
        // values of the level. The wreck chance stays the game's roll (SpawnContinue.Start: chance >=
        // Random.Range(0, 101)) against the level's value; the wrecks per route are the ammo, which
        // BedLogic refills from the reference every night. The component HardModeStopOffIcons keeps
        // the travel book's stop-off icons in line with BigHardMode.StopOffs.
        public static void Attach(RouteGenerator rg)
        {
            if (!On || rg == null) { return; }
            int level = HardLevel;
            rg.abandonCarSpawnChance = BigHardModeRules.WreckChance(level);
            rg.abandonCarSpawnAmmo = BigHardModeRules.WreckLimit(level);
            rg.abandonCarSpawnAmmoReference = BigHardModeRules.WreckLimit(level);
            rg.gameObject.AddComponent(typeof(HardModeStopOffIcons));
            // Hard+'s worse bad roads: the Director's base counts of potholes and oil spills, from which
            // SpawnContinue.SpawnPotHoles rolls each bad piece's (poor roads, which use them too, do
            // not occur in Hard+). The items are placed on the piece's puddle targets as the game's.
            Director director = rg.GetComponent(typeof(Director)) as Director;
            float worse = BigHardModeRules.RoadWorse(level);
            if (director != null && worse != 1f)
            {
                int holes = director.potHoleCount, oil = director.oilSpillCount;
                director.potHoleCount = BigHardModeRules.WorseRoadCount(holes, 3, 7, worse);
                director.oilSpillCount = BigHardModeRules.WorseRoadCount(oil, 2, 5, worse);
                Log(Level.Debug, "Hard mode: potholes " + holes + " -> " + director.potHoleCount + ", oil spills " + oil + " -> " + director.oilSpillCount + " (base counts of a bad road)");
            }
            Log(Level.Debug, "Hard mode: level " + level + " in this scene, wreck chance " + rg.abandonCarSpawnChance + ", at most " + rg.abandonCarSpawnAmmo + " wrecks a route");
        }

        // Replaces the call SpawnBoot() in the wreck's start coroutine (abandonCar.Start), right after
        // the seven engine parts were rolled: in Hard mode a wreck without any engine part gets one,
        // chosen at random, through the part's own Spawn method with its roll forced (the game's
        // condition roll stays). Then the game's SpawnBoot.
        public static void BeforeWreckBoot(abandonCar wreck)
        {
            try { if (On && wreck != null) { EnsureEnginePart(wreck); } }
            catch (Exception e) { Log(Level.Error, "Hard mode: wreck parts: " + e.Message); }
            wreck.SpawnBoot();
        }

        static void EnsureEnginePart(abandonCar wreck)
        {
            Transform[] targets =
            {
                wreck.engineBlockTarget, wreck.airFilterTarget, wreck.carburettorTarget, wreck.ignitionCoilTarget,
                wreck.fuelTankTarget, wreck.batteryTarget, wreck.waterTankTarget,
            };
            var present = new bool[targets.Length];
            var possible = new bool[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                possible[i] = targets[i] != null;
                present[i] = possible[i] && targets[i].GetComponentInChildren(typeof(EngineComponent)) != null;
            }
            int part = BigHardModeRules.WreckExtraPart(HardLevel, present, possible, UnityEngine.Random.Range(0, targets.Length));
            if (part < 0) { return; }
            CheatWreckParts.Force = true;
            try
            {
                switch (part)
                {
                    case 0: wreck.SpawnEngine(); break;
                    case 1: wreck.SpawnAirFilter(); break;
                    case 2: wreck.SpawnCarburettor(); break;
                    case 3: wreck.SpawnIgnitionCoil(); break;
                    case 4: wreck.SpawnFuelTank(); break;
                    case 5: wreck.SpawnBattery(); break;
                    default: wreck.SpawnWaterTank(); break;
                }
            }
            finally { CheatWreckParts.Force = false; }
            Log(Level.Debug, "Hard mode: wreck " + wreck.name + " had no engine part; spawned " + targets[part].name);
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

        // From MenuStart: while Hard+ is on, the title book's AI traffic density is held at its
        // maximum. The save gets it at once (the book reads aiCount in its Start, after this
        // prefix); the component keeps the book's value there and its drop-down closed.
        public static void LockTraffic(MainMenuBook book)
        {
            if (!On || !BigHardModeRules.HoldsTraffic(HardLevel) || book == null) { return; }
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

    // On the RouteGenerator object while Hard mode is on: the travel book shows the stop-off icon of
    // a route (MapRelay.fuelIcon) by its length alone (MapLogic switches it on for every route of
    // more than 3 pieces, at several places), so a route whose stop-off Hard mode removed
    // (BigHardMode.StopOffs: routeNStopOffPoint 0) gets its icon switched off after them.
    public class HardModeStopOffIcons : MonoBehaviour
    {
        RouteGenerator route;
        readonly MapRelay[] relays = new MapRelay[3];

        void LateUpdate()
        {
            if (route == null) { route = GetComponent(typeof(RouteGenerator)) as RouteGenerator; if (route == null) { return; } }
            for (int i = 0; i < 3; i++)
            {
                if (relays[i] == null)
                {
                    GameObject text = i == 0 ? route.mapText1 : i == 1 ? route.mapText2 : route.mapText3;
                    relays[i] = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                    if (relays[i] == null) { continue; }
                }
                MapRelay relay = relays[i];
                int point = i == 0 ? route.route1StopOffPoint : i == 1 ? route.route2StopOffPoint : route.route3StopOffPoint;
                if (relay.distance > 3 && point == 0 && relay.fuelIcon != null && relay.fuelIcon.activeSelf)
                {
                    relay.fuelIcon.SetActive(false);
                    Log(Level.Debug, "Hard mode: stop-off icon of route " + (i + 1) + " hidden (no stop-off)");
                }
            }
        }
    }

    // On the title book while Hard+ is on: the AI traffic density stays at the maximum (the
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
