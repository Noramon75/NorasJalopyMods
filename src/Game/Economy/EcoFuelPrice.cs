using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fuel price by economy (docs/game/economy.md#fuel-price-by-economy): the pump (RefuelLogic)
    // bills 1 per litre, adding 1 to the shop's Shop.totalPrice at every litre it counts, writing
    // "<totalPrice>.00" to the till, and turning its price wheels by one unit. The mod bills the
    // price per litre of the pump's country (Store.countryCode) in the trip's economy state
    // (HelperEconomyStepRules) instead (Litre), writes the till with two decimals (TillText),
    // sets the four price wheels to the fuel amount with cents (Wheels, in place of the game's
    // FuelPriceUpdate), stops the pump when the money would not cover another litre (Limit), and
    // gives the event log the price per litre (LogPrice, in place of the unused Shop.fuelPrice).
    // The price board above every petrol station and market (FuelPriceBoards) shows that price too.
    public static class EcoFuelPrice
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.FuelPrice);

        // The digit each price wheel shows (instance id of the wheel), kept by the mod because
        // the wheels are turned relatively, as the game turns them.
        static readonly Dictionary<int, int> shown = new Dictionary<int, int>();

        // On by its own switch or by Hard mode, whose fixed price per litre (BigHardModeRules.FuelCents)
        // wins over the economy step.
        internal static bool On { get { return on.On || BigHardMode.On; } }

        // Called from SceneStart.Attach (start of RouteGenerator.Start), so no patch site of its own.
        // The component is always added; it reads the switch itself, so the mod acts at once.
        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.GetComponent(typeof(FuelPriceBoards)) != null) { return; }
            rg.gameObject.AddComponent(typeof(FuelPriceBoards));
        }

        // The price per litre in cents at a store (Store.countryCode in the trip's economy state);
        // the game's 1.00 while the mod is off or the country is unknown; Hard mode's fixed price while
        // it is on.
        internal static int PriceCents(Store store)
        {
            if (!On || store == null) { return HelperEconomyStepRules.GameFuelCents; }
            RouteGenerator route = Scene.Route();
            int stepCents = route == null ? HelperEconomyStepRules.GameFuelCents : HelperEconomyStepRules.FuelPriceCents(HelperEconomyStepRules.Step(store.countryCode, route.economyState));
            return BigHardModeRules.FuelPriceCents(BigHardMode.HardLevel, stepCents);
        }

        // The price per litre in cents at this pump; the game's 1.00 while the mod is off, Hard
        // mode's fixed price while it is on.
        internal static int PriceCents(RefuelLogic pump)
        {
            if (!On) { return HelperEconomyStepRules.GameFuelCents; }
            return BigHardModeRules.FuelPriceCents(BigHardMode.HardLevel, HelperEconomyStepRules.FuelPriceCents(Step(pump)));
        }

        // The step of the pump's country in the trip's economy state (0: unknown, the game's price).
        internal static int Step(RefuelLogic pump)
        {
            RouteGenerator route = Scene.Route();
            return route == null ? 0 : HelperEconomyStepRules.Step(Country(pump), route.economyState);
        }

        // The pump's country: Store.countryCode of its store (set by Store.SetValues from the
        // town or the route); -1 when there is none.
        internal static int Country(RefuelLogic pump)
        {
            if (pump == null) { return -1; }
            Store store = pump.store == null ? null : pump.store.GetComponent(typeof(Store)) as Store;
            if (store == null && pump.shop != null && pump.shop.transform.parent != null) { store = pump.shop.transform.parent.GetComponent(typeof(Store)) as Store; }
            return store == null ? -1 : store.countryCode;
        }

        // The "1" of "totalPrice + 1" at each counted litre in RefuelLogic.Update (the game's
        // conv.r4 follows).
        public static float Litre(RefuelLogic pump)
        {
            if (!On) { return 1f; }
            try { return PriceCents(pump) / 100f; }
            catch (Exception e) { Log(Level.Error, "Fuel price: " + e.Message); return 1f; }
        }

        // The till's text after each counted litre, in place of TextMesh.text = totalPrice + ".00".
        public static void TillText(TextMesh text, string gameText, RefuelLogic pump)
        {
            if (On)
            {
                try
                {
                    Shop shop = pump.shop == null ? null : pump.shop.GetComponent(typeof(Shop)) as Shop;
                    if (shop != null) { gameText = HelperEconomyStepRules.TillText(shop.totalPrice); }
                }
                catch (Exception e) { Log(Level.Error, "Fuel price: till text: " + e.Message); }
            }
            text.text = gameText;
        }

        // The money in "fuelWatcher == (float)totalWealth", the test that stops the pump: the
        // litres the money covers at this pump's price (with the cents of Money with cents).
        public static float Limit(int wealth, RefuelLogic pump)
        {
            if (!On) { return wealth; }
            try { return HelperEconomyStepRules.LitreLimit(wealth, EcoMoneyCents.Cents, PriceCents(pump)); }
            catch (Exception e) { Log(Level.Error, "Fuel price: limit: " + e.Message); return wealth; }
        }

        // Shop.fuelPrice in the Payed coroutine, where only the event log's "fuel bought" line
        // reads it (0 in every shop of the game).
        public static float LogPrice(Shop shop)
        {
            if (!On || shop == null) { return shop == null ? 0f : shop.fuelPrice; }
            try
            {
                RefuelLogic pump = shop.fuelHandle == null ? null : shop.fuelHandle.GetComponent(typeof(RefuelLogic)) as RefuelLogic;
                return PriceCents(pump) / 100f;
            }
            catch (Exception e) { Log(Level.Error, "Fuel price: log: " + e.Message); return shop.fuelPrice; }
        }

        // Prefix of RefuelLogic.FuelPriceUpdate (called at every counted litre, after fuelWatcher
        // went up and before the bill): sets the price wheels to the fuel amount of this bill and
        // skips the game's wheels.
        public static bool Wheels(RefuelLogic pump)
        {
            if (!On) { return false; }
            try
            {
                GameObject[] wheels = pump.priceObjs;
                if (wheels == null || wheels.Length != 4) { return false; }
                // fuelWatcher is 1 + the litres billed since the till was last cleared.
                int litres = Mathf.RoundToInt(pump.fuelWatcher) - 1;
                if (litres == 1) { Cleared(pump); }
                int[] digits = HelperEconomyStepRules.Digits(HelperEconomyStepRules.PumpCents(litres, PriceCents(pump)));
                for (int i = 0; i < wheels.Length; i++) { Turn(wheels[i], digits[i]); }
                return true;
            }
            catch (Exception e)
            {
                Log(Level.Error, "Fuel price: price wheels: " + e.Message);
                return false;
            }
        }

        // The first litre of a new bill: the till (Shop's Payed and ReturnAllToShelf) has set the
        // wheels in Shop.petrolPriceCounters back to 0. A market's list holds only the units
        // wheel, so the others keep what they showed and are turned on from there.
        static void Cleared(RefuelLogic pump)
        {
            Shop shop = pump.shop == null ? null : pump.shop.GetComponent(typeof(Shop)) as Shop;
            if (shop == null || shop.petrolPriceCounters == null) { return; }
            foreach (GameObject wheel in shop.petrolPriceCounters)
            {
                if (wheel != null) { shown[wheel.GetInstanceID()] = 0; }
            }
        }

        // Turns a wheel forward to a digit, by the game's own tween (a tenth of a turn per digit,
        // 0.5 s), so it rolls like the game's wheels.
        static void Turn(GameObject wheel, int digit)
        {
            if (wheel == null) { return; }
            int id = wheel.GetInstanceID();
            int from;
            if (!shown.TryGetValue(id, out from)) { from = 0; }
            int steps = HelperEconomyStepRules.Turn(from, digit);
            shown[id] = digit;
            if (steps == 0) { return; }
            iTween.RotateBy(wheel, iTween.Hash("z", steps * 0.1f, "islocal", true, "time", 0.5f, "easetype", "easeoutquad"));
        }

        // The digits the mod last set on a pump's price wheels (debug console).
        internal static string ShownDigits(RefuelLogic pump)
        {
            if (pump == null || pump.priceObjs == null) { return "-"; }
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < pump.priceObjs.Length; i++)
            {
                int d;
                if (i == 2) { sb.Append('.'); }
                sb.Append(pump.priceObjs[i] != null && shown.TryGetValue(pump.priceObjs[i].GetInstanceID(), out d) ? d.ToString() : "?");
            }
            return sb.ToString();
        }
    }

    // The price boards (PetrolStationSignage_01, a child of every petrol station and market, with
    // TextMeshPro texts such as "CIJENA MARK LITRA" and the price "01,00", the same in every
    // country). Once a second the board's price text is set to the store's price per litre
    // (EcoFuelPrice.PriceCents, as the pump bills it); with the mod off it goes back to the text
    // it had. The price text is the board's text that reads like "01,00" when first seen.
    public class FuelPriceBoards : MonoBehaviour
    {
        const string BoardName = "PetrolStationSignage_01";
        float next;
        // The price text per board text component (instance id) with its own text.
        readonly Dictionary<int, string> original = new Dictionary<int, string>();

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (now < next) { return; }
            next = now + 1f;
            try { Refresh(); }
            catch (Exception e) { Log(Level.Error, "Fuel price: price boards: " + e.Message); }
        }

        void Refresh()
        {
            if (!EcoFuelPrice.On && original.Count == 0) { return; }
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Store)))
            {
                Store store = o as Store;
                Transform board = store == null ? null : store.transform.Find(BoardName);
                if (board == null) { continue; }
                foreach (Component c in board.GetComponentsInChildren(typeof(TMPro.TextMeshPro), true))
                {
                    var text = (TMPro.TextMeshPro)c;
                    int id = text.GetInstanceID();
                    string own;
                    if (!original.TryGetValue(id, out own))
                    {
                        if (!IsPrice(text.text)) { continue; }
                        own = text.text;
                        original[id] = own;
                    }
                    string want = EcoFuelPrice.On ? HelperEconomyStepRules.SignText(EcoFuelPrice.PriceCents(store)) : own;
                    if (text.text != want)
                    {
                        text.text = want;
                        Log(Level.Debug, "Fuel price: board of " + store.name + " reads " + want);
                    }
                }
            }
        }

        // "dd,dd", as the game's board price "01,00".
        static bool IsPrice(string s)
        {
            return s != null && s.Length == 5 && s[2] == ',' && char.IsDigit(s[0]) && char.IsDigit(s[1]) && char.IsDigit(s[3]) && char.IsDigit(s[4]);
        }
    }
}
