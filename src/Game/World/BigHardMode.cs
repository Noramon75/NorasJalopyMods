using System;
using System.Collections.Generic;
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
        internal static float WearFactor { get { return BigHardModeRules.WearFactor(HardLevel); } }
        internal static float PartSellPrice { get { return BigHardModeRules.PartSellPrice(HardLevel); } }

        // The count of a shop item kind or of one tyre kind while Hard mode is on: an own roll in the
        // level's range (made after the game's roll, which is kept for the random sequence), never
        // more than the shop's places; false: the game's or the shop mod's count. The store's
        // name tells a petrol station from a town shop (HelperShopRules.IsPetrolStation).
        internal static bool ShopStock(BigHardModeRules.StockKind kind, int places, Store store, out int count)
        {
            int min, max;
            count = 0;
            bool petrolStation = (object)store != null && HelperShopRules.IsPetrolStation(store.name);
            if (!BigHardModeRules.StockRange(HardLevel, kind, petrolStation, out min, out max)) { return false; }
            count = HelperShopRules.HardStock(min, max, UnityEngine.Random.Range(min, max + 1), places);
            return true;
        }

        // Before a shop spawns its engine repair kits: Hard+'s price goes onto the prefabs, so the
        // label, the notepad, and the till of every kit made from them agree. The level cannot
        // change while the game runs, and the prefabs are read anew at its next start.
        internal static void PriceKits(Store store)
        {
            if (!On || (object)store == null || store.repairKitCatalogue == null) { return; }
            foreach (GameObject kit in store.repairKitCatalogue)
            {
                ObjectPickup p = kit == null ? null : kit.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (p != null) { p.buyValue = BigHardModeRules.EngineKitPrice(HardLevel, p.buyValue); }
            }
        }

        // Whether a shop refuses this good in Hard+ (BigHardModeRules.Unsellable).
        internal static bool Unsellable(ObjectPickup pickup)
        {
            if (HardLevel < BigHardModeRules.LevelHardPlus) { return false; }
            PortableFuel can = pickup.GetComponent(typeof(PortableFuel)) as PortableFuel;
            WaterBottleLogic water = pickup.GetComponent(typeof(WaterBottleLogic)) as WaterBottleLogic;
            OilBottle oil = pickup.GetComponent(typeof(OilBottle)) as OilBottle;
            bool empty = can != null && can.fuelLevel <= 0 || water != null && water.waterLevel <= 0 || oil != null && oil.oilLevel <= 0;
            return BigHardModeRules.Unsellable(HardLevel, pickup.objectID, empty);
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
        // its two extra rolls (and Crates always full): the count of goods is capped at the level's
        // share of the slots the crate's good uses, and stored to the crate's itemsInBox.
        public static int CrateItems(int count, BoxContents box)
        {
            if (!On || box == null || box.slots == null) { return count; }
            if (BigHardModeRules.CrateHoldsKit(HardLevel, box.boxSize, UnityEngine.Random.value) && KitInCrate(box)) { return 1; }
            int slots = BigHardModeRules.CrateSlots(box.rndContents, box.boxSize, box.slots.Length);
            return BigHardModeRules.CrateGoodsCount(HardLevel, count, slots);
        }

        // An engine repair kit lying in a big crate instead of goods: the crate's only item, counted in
        // spawnedItems like a good, so the game's loops add none and taking it out unfolds the crate.
        // The kit comes from any shop's prefabs (they are the same asset in every shop). A bit
        // smaller than in the hand, so it clears the crate's walls; the game sets its full size when
        // it is taken.
        static bool KitInCrate(BoxContents box)
        {
            GameObject prefab = KitPrefab();
            if (prefab == null || box.slots.Length == 0) { Log(Level.Warn, "Hard mode: no engine repair kit known for a crate"); return false; }
            Transform crate = box.transform;
            Quaternion lying = crate.rotation * Quaternion.LookRotation(Vector3.right, Vector3.forward);
            GameObject kit = (GameObject)UnityEngine.Object.Instantiate(prefab, crate.position, lying);
            kit.name = prefab.name;
            kit.transform.localScale = Vector3.one * KitScale;
            // The kit's origin is not its middle: move its box onto the crate's floor, centred.
            BoxCollider shape = kit.GetComponent(typeof(BoxCollider)) as BoxCollider;
            Vector3 middle = shape == null ? Vector3.zero : lying * (shape.center * KitScale);
            kit.transform.position = crate.TransformPoint(new Vector3(0f, KitHeight, 0f)) - middle;
            kit.transform.parent = box.slots[0];
            ObjectPickup p = kit.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (p != null) { p.crateSpawned = true; p.isPurchased = true; }
            box.spawnedItems = 1;
            Log(Level.Debug, "Hard mode: an engine repair kit in " + box.name);
            return true;
        }

        const float KitScale = 0.9f;
        // The middle of the lying kit above the crate's origin (its floor).
        const float KitHeight = 0.24f;
        static GameObject kitPrefab;

        static GameObject KitPrefab()
        {
            if (kitPrefab != null) { return kitPrefab; }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(Store)))
            {
                Store s = o as Store;
                if (s == null || s.repairKitCatalogue == null) { continue; }
                foreach (GameObject kit in s.repairKitCatalogue)
                {
                    if (kit != null) { PriceKits(s); return kitPrefab = kit; }
                }
            }
            return null;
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

        // The same for the notepad's lines that tell a level: fuel, oil mix, water, and charge
        // (DragRigidbody.SetEngineCompUI1 to 5).
        public static void NotepadLevel(UILabel label, string text)
        {
            label.text = BigHardModeRules.NotepadLevel(HardLevel, text);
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

        // Border fines per driving offence: the constant 10 of CarLogic.TrafficLightPenalty and
        // PenaltyUp, which add to penaltyFare (the ticket's sum), so the guard, the ticket, and the
        // wallet show the same amount.
        public static int FinePerOffence() { return BigHardModeRules.FinePerOffence(HardLevel); }

        // Border fines for found goods: replaces "goods * 10" in BorderLogic.FinePaid (the charge) and
        // in the guard's spoken sums (the coroutines BannedGoodsFound, StolenGoodsFound,
        // StolenAndBannedGoodsFound, DrivingFine), so the guard and the wallet agree. count is the
        // game's factor (banned, stolen, or both); the game asks for a banned-only sum only when no
        // stolen good was found, so the post's recorded prices belong to the stolen part of count.
        public static int GoodsFine(int count, BorderLogic border)
        {
            int level = HardLevel;
            List<float> prices = level == BigHardModeRules.Off || border == null ? null : StolenPrices(border);
            int fine = BigHardModeRules.GoodsFine(level, count, prices);
            if (prices != null && prices.Count > 0 && count > 0 && fine != count * BigHardModeRules.FinePerGood(level) && loggedFine != fine)
            {
                loggedFine = fine;
                Log(Level.Debug, "Hard mode: goods fine " + fine + " for " + count + " good(s), stolen ones at their shop price (" + string.Join(", ", prices.ConvertAll(p => p.ToString("0.00")).ToArray()) + ")");
            }
            return fine;
        }

        static int loggedFine = -1;

        // Per post (instance id): the shop prices of the stolen items its searches took, in the order
        // found. The list follows the post's stolenGoodsFound: it is emptied when the counter went
        // back (NoSearch resets it after the payment).
        static readonly Dictionary<int, List<float>> stolenPrices = new Dictionary<int, List<float>>();

        static List<float> StolenPrices(BorderLogic border)
        {
            List<float> prices;
            int id = border.GetInstanceID();
            if (!stolenPrices.TryGetValue(id, out prices)) { prices = new List<float>(); stolenPrices[id] = prices; }
            if (border.stolenGoodsFound < prices.Count) { prices.Clear(); }
            return prices;
        }

        // Through the shared hook BorderItemRemove, a prefix of ObjectPickup.BorderRemoveFromInventory:
        // every search of BorderLogic (and Fix: Border search checks every slot size) counts a
        // stolen item (stolenGoodsFound++) and then removes it through this coroutine. An unpaid item
        // removed while a post counts more stolen goods than it has prices for is that item; its
        // price is recorded for GoodsFine. Other removals (banned goods, a crate's content) leave
        // the counters as they are and record nothing.
        internal static void BeforeBorderRemove(ObjectPickup item)
        {
            if (!On || item == null || item.isPurchased) { return; }
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                var border = (BorderLogic)o;
                List<float> prices = StolenPrices(border);
                if (border.stolenGoodsFound <= prices.Count) { continue; }
                prices.Add(item.buyValue);
                Log(Level.Debug, "Hard mode: stolen " + item.name + " at " + border.name + ", shop price " + item.buyValue.ToString("0.00"));
                return;
            }
        }

        // The ground search (BigBorderGroundSearch) adds its finds to the counters itself: the prices
        // of its stolen items, recorded after it raised stolenGoodsFound.
        internal static void StolenFound(BorderLogic border, List<float> found)
        {
            if (!On || border == null || found == null || found.Count == 0) { return; }
            StolenPrices(border).AddRange(found);
        }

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
        // front of the sign (gameSlot: the slot the game computed, which depends on a load): the goods
        // by border (BigHardModeRules.BannedAt; the border is the town of the post's hub, the route
        // level when the post has no hub), the first at slot border - 1, in Hard+ the second at slot
        // border. The newspaper (BigHardMode.AttachNewspaper) names the same goods.
        internal static void BannedGoods(BorderLogic border, RouteGenerator route, int gameSlot)
        {
            int level = HardLevel;
            int town = TownOf(border.transform);
            int number = town >= BigHardModeRules.FirstTown ? town : route.routeLevel;
            int first = BigHardModeRules.FirstBanned(level, gameSlot, number, route.economyState);
            int second = BigHardModeRules.SecondBanned(level, number, route.economyState);
            Log(Level.Debug, "Hard mode: banned goods at " + border.transform.root.name + "/" + border.name + " (border " + number + ", economy state " + route.economyState + "): "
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

        // ---- Newspaper (docs/game/world.md#hard-mode) ----
        //
        // The motel's newspaper tells the banned goods of the two checks a town reaches, the way out
        // and the way home: picking it up shows one speech bubble per check ("Banned in <country>:
        // <goods>", BigHardModeRules.NewsLines); its headline stays the game's. In Hard the
        // prohibition marks on a post's board appear only after the newspaper of its town was read
        // that day (until the next sleep); Hard+ hides the board. The read is saved
        // (NewsReadKey: day and town), so a load on the same day keeps it.

        // Prefix of Newspaper.Start (the newspaper is an ObjectPickup on the same object): its reader.
        public static void AttachNewspaper(Newspaper paper)
        {
            if (!On || (object)paper == null || paper.GetComponent(typeof(HardModeNewspaperReader)) != null) { return; }
            var reader = paper.gameObject.AddComponent(typeof(HardModeNewspaperReader)) as HardModeNewspaperReader;
            // The town now: picking the paper up parents it to the player's hand, away from the hub.
            if (reader != null) { reader.Town = TownOf(paper.transform); }
            Log(Level.Debug, "Hard mode: newspaper in " + paper.transform.root.name + " (town " + (reader != null ? reader.Town : -1) + ")");
        }

        // The town (Hub_CitySpawn.countryHUBCode, 1 Dresden to 6 Istanbul) whose hub holds the
        // object; -1 outside the towns.
        internal static int TownOf(Transform t)
        {
            if (t == null) { return -1; }
            var hub = t.root.GetComponentInChildren(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            return hub != null ? hub.countryHUBCode : -1;
        }

        // The saved read (NewsReadKey), cached per scene (the Director's instance).
        static int readValue = -1;
        static int readFor;

        static int ReadValue(Director director)
        {
            int id = director.GetInstanceID();
            if (readFor == id) { return readValue; }
            readFor = id;
            readValue = -1;
            try { if (ES2.Exists(BigHardModeRules.NewsReadKey)) { readValue = ES2.Load<int>(BigHardModeRules.NewsReadKey); } }
            catch (Exception e) { Log(Level.Warn, "Hard mode: newspaper read: " + e.Message); }
            return readValue;
        }

        // The town whose newspaper was read today; -1: none.
        internal static int ReadTown(Director director)
        {
            return director == null ? -1 : BigHardModeRules.NewsReadTown(ReadValue(director), director.daysPassed);
        }

        internal static void MarkRead(Director director, int town)
        {
            if (director == null || town < BigHardModeRules.FirstTown) { return; }
            ReadValue(director);
            readValue = BigHardModeRules.NewsReadValue(director.daysPassed, town);
            try { ES2.Save(readValue, BigHardModeRules.NewsReadKey); }
            catch (Exception e) { Log(Level.Warn, "Hard mode: newspaper read: " + e.Message); }
            Log(Level.Info, "Hard mode: newspaper of town " + town + " read on day " + director.daysPassed);
        }

        // Per post (instance id): its town, and the sign state applied last (1 marks shown, 2 marks
        // hidden, 3 board hidden).
        static readonly Dictionary<int, int> towns = new Dictionary<int, int>();
        static readonly Dictionary<int, int> applied = new Dictionary<int, int>();

        // From BorderUpdate.Tick while Hard mode is on: the post's board as the level and the read
        // want it. The marks are the game's (BorderLogic.bannedSigns, moved into place by
        // SpawnSignage and Hard+'s SecondSign); they are switched off and on, not moved.
        internal static void NewspaperSigns(BorderLogic border)
        {
            if (border.bannedSigns == null || border.bannedSigns.Length == 0) { return; }
            int level = HardLevel;
            int id = border.GetInstanceID();
            int state;
            if (!BigHardModeRules.ShowsBannedBoard(level)) { state = 3; }
            else
            {
                int town;
                if (!towns.TryGetValue(id, out town)) { town = TownOf(border.transform); towns[id] = town; }
                Director director = border.director != null ? border.director.GetComponent(typeof(Director)) as Director : null;
                state = BigHardModeRules.ShowsBannedMarks(level, ReadTown(director), town, border.isReturnBorder) ? 1 : 2;
            }
            int last;
            if (applied.TryGetValue(id, out last) && last == state) { return; }
            applied[id] = state;
            GameObject board = Board(border);
            foreach (GameObject mark in border.bannedSigns)
            {
                if (mark != null) { mark.SetActive(state == 1); }
            }
            if (board != null) { board.SetActive(state != 3); }
            Log(Level.Debug, "Hard mode: banned signs of " + border.transform.root.name + "/" + border.name + ": "
                + (state == 1 ? "marks shown" : state == 2 ? "marks hidden (newspaper not read)" : board != null ? "board hidden" : "marks hidden (no board found)"));
        }

        // The board the marks hang on (border_BannedSignage in the hubs); null when the marks' parent
        // is something else, then only the marks are switched.
        static GameObject Board(BorderLogic border)
        {
            foreach (GameObject mark in border.bannedSigns)
            {
                if (mark == null || mark.transform.parent == null) { continue; }
                GameObject parent = mark.transform.parent.gameObject;
                return parent.name.IndexOf("BannedSignage", StringComparison.OrdinalIgnoreCase) >= 0 ? parent : null;
            }
            return null;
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
            rg.gameObject.AddComponent(typeof(BigHardTotalLoss));
            // Hard+'s worse bad roads: the Director's base counts of potholes and oil spills, from which
            // SpawnContinue.SpawnPotHoles rolls each bad piece's (poor roads use them too). The items are placed on the piece's puddle targets as the game's.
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
        // steps can be repeated, so a failed reset is tried again at the next title screen. Without
        // a marker, a save that does not carry the level (BigHardModeRules.SaveMarkKey: put back
        // from before the reset, or from Hard while Hard+ is on) is reset the same way.
        public static void Reset()
        {
            string file = SettingsFolder.File(BigHardModeRules.MarkerFile);
            if (!File.Exists(file))
            {
                if (!On || !SaveExists()) { return; }
                int mark = SaveMark();
                if (mark < 0) { return; }
                if (BigHardModeRules.SaveMarkCovers(mark, on.Value)) { return; }
                Log(Level.Info, "Hard mode: the save is not marked for " + on.Value + " (mark " + mark + "); it is reset");
                int failedSteps;
                ResetSave(out failedSteps);
                return;
            }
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
            int failed;
            if (!ResetSave(out failed)) { return; }
            File.Delete(file);
            Log(Level.Info, "Hard mode: reset marker removed");
        }

        // The save holds a game: the day counter, which every save has from the first day on.
        static bool SaveExists()
        {
            try { return ES2.Exists("daysPassed"); }
            catch (Exception e) { Log(Level.Error, "Hard mode: save check: " + e.Message); return false; }
        }

        // The level the save is marked with, 0 without the key, -1 when it cannot be read (nothing is
        // reset then).
        static int SaveMark()
        {
            try { return ES2.Exists(BigHardModeRules.SaveMarkKey) ? ES2.Load<int>(BigHardModeRules.SaveMarkKey) : 0; }
            catch (Exception e) { Log(Level.Error, "Hard mode: save mark: " + e.Message + "; the save is not reset"); return -1; }
        }

        // The reset itself (inventory, then the keys with the level's mark); false when a step failed.
        static bool ResetSave(out int failed)
        {
            failed = 0;
            int storages = ResetInventory(ref failed);
            int changed = 0;
            foreach (EcoLaikaFanRules.KeyChange k in BigHardModeRules.ResetKeys(on.Value, AutoStoryRestart.StartMoney(BigHardModeRules.LevelOf(on.Value))))
            {
                // The mark, the last key, only for a complete reset: without it the next title screen tries again.
                if (failed > 0 && k.Key == BigHardModeRules.SaveMarkKey) { continue; }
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
                return false;
            }
            Log(Level.Info, "Hard mode: save reset (" + on.Value + ", " + changed + " keys, cargo and home storage contents emptied, " + storages + " home storages kept)");
            return true;
        }

        // Empties boot, roof rack, baskets, and the home storages: the whole inventory file goes,
        // then the flags of the bought home storages are written back, so the shelves stay (the
        // boot's load starts their loads on the flag and finds no items). Returns the storages kept. Restart story empties them the same way.
        internal static int ResetInventory(ref int failed)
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
            catch (Exception e) { failed++; Log(Level.Error, "reset of the inventory: " + e.Message); }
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

        // Postfix of MainMenuClickers.EraseSaveData (both ways to start a new game): the new game
        // starts with the level's money instead of the game's 100 (the scene loads moneyAmount
        // only when it exists). The cents key of Money with cents is written with it, so both agree.
        // The new game carries the level (BigHardModeRules.SaveMarkKey), so it is not reset at the
        // next title screen.
        public static void NewGame(MainMenuClickers menu)
        {
            // A newspaper read in the game before counts for its day and town only.
            try { if (ES2.Exists(BigHardModeRules.NewsReadKey)) { ES2.Delete(BigHardModeRules.NewsReadKey); } }
            catch (Exception e) { Log(Level.Error, "Hard mode: new game's newspaper entry: " + e.Message); }
            if (!On) { return; }
            try { ES2.Save(BigHardModeRules.LevelOf(on.Value), BigHardModeRules.SaveMarkKey); }
            catch (Exception e) { Log(Level.Error, "Hard mode: new game's level mark: " + e.Message); }
            try
            {
                int money = AutoStoryRestart.StartMoney(BigHardModeRules.LevelOf(on.Value));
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

    // On the motel's newspaper while Hard mode is on: picking it up shows the town's lines in the
    // game's speech bubble, one after the other, each continued with a click (or Dialogs continue by themselves);
    // once per pick-up. The bubbles mark the newspaper as read.
    public class HardModeNewspaperReader : MonoBehaviour
    {
        const string Name = "Newspaper";

        // The town of the motel (set when the paper is built; BigHardMode.TownOf).
        internal int Town = -1;

        enum Phase { Idle, Typing, Waiting, Done }

        Phase phase;
        bool textDone;
        List<string> lines;
        int index;
        float releaseAt = -1f;
        Director director;

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            // As the game's StopInputRestrict: interaction comes back half a second after the last line.
            if (releaseAt >= 0f && now >= releaseAt) { releaseAt = -1f; SpeechBubble.ReleaseInput(); }
            if (!BigHardMode.On) { return; }
            try { Step(); }
            catch (Exception e) { phase = Phase.Done; Log(Level.Error, "Hard mode: newspaper: " + e.Message); }
        }

        void Step()
        {
            DragRigidbody hands = PlayerHands.Get();
            bool held = hands != null && PlayerHands.Holds(hands, gameObject);
            switch (phase)
            {
                case Phase.Idle:
                    if (held) { Read(); }
                    break;
                case Phase.Typing:
                    if (textDone) { SpeechBubble.ClickIcon(director); phase = Phase.Waiting; }
                    break;
                case Phase.Waiting:
                    if (!SpeechBubble.Clicked()) { break; }
                    index++;
                    if (index < lines.Count)
                    {
                        textDone = false;
                        SpeechBubble.Next(director, lines[index], gameObject);
                        phase = Phase.Typing;
                        break;
                    }
                    SpeechBubble.Clear(director);
                    releaseAt = Time.realtimeSinceStartup + 0.5f;
                    phase = Phase.Done;
                    break;
                default:
                    if (!held) { phase = Phase.Idle; }
                    break;
            }
        }

        void Read()
        {
            // Another line is open (every line restricts the input until its end): wait for it.
            if (SpeechBubble.InputRestricted()) { return; }
            GameObject d = GameObject.FindWithTag("Director");
            director = d != null ? d.GetComponent(typeof(Director)) as Director : null;
            RouteGenerator route = d != null ? d.GetComponent(typeof(RouteGenerator)) as RouteGenerator : null;
            phase = Phase.Done;
            if (director == null || route == null) { Log(Level.Warn, "Hard mode: newspaper: no Director"); return; }
            lines = BigHardModeRules.NewsLines(BigHardMode.HardLevel, Town, route.economyState, CheatNoIllegalGoods.NoIllegal);
            if (lines.Count == 0) { Log(Level.Debug, "Hard mode: newspaper outside a town (" + Town + "): nothing to tell"); return; }
            BigHardMode.MarkRead(director, Town);
            Log(Level.Info, "Hard mode: newspaper: " + string.Join(" | ", lines.ToArray()));
            index = 0;
            textDone = false;
            if (SpeechBubble.Say(director, transform, lines[0], gameObject, Name)) { phase = Phase.Typing; }
        }

        // The typewriter's messages to its speaker (DialogueStuffs.TypeText, StartTypeText).
        void TextFinished() { textDone = true; }

        void StopInputRestrictStopper() { }
    }
}
