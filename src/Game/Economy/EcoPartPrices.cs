using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Part prices by economy (docs/game/economy.md#part-prices-by-economy): the Laika catalogue
    // (EngineComponentsCataloguePage and its slots, CataloguePagePurchaseRelay) reads every price
    // it shows, adds up, checks, and charges from ObjectPickup.buyValue of the offered prefab.
    // Each of those reads goes through Price, which multiplies the price of a part or an extra by
    // the factor of the page's country in the trip's economy state (HelperEconomyStepRules) and
    // rounds it to a whole number; paints and decals keep their price. The field itself is not
    // changed, so a delivered part keeps the game's value for selling.
    public static class EcoPartPrices
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.PartPrices);

        internal static bool On { get { return on.On; } }

        // A read of buyValue in a method of the catalogue page.
        public static float Price(ObjectPickup pickup, EngineComponentsCataloguePage page)
        {
            if (pickup == null) { return 0f; }
            try
            {
                decimal factor = Factor(page);
                if (factor == 1m || IsPaintOrDecal(pickup, page)) { return pickup.buyValue; }
                return HelperEconomyStepRules.PartPrice(pickup.buyValue, factor);
            }
            catch (Exception e)
            {
                Log(Level.Error, "Part prices: " + e.Message);
                return pickup.buyValue;
            }
        }

        // A read of buyValue in CataloguePagePurchaseRelay (the price of an engine part's slot).
        public static float RelayPrice(ObjectPickup pickup, CataloguePagePurchaseRelay relay)
        {
            EngineComponentsCataloguePage page = relay == null || relay.pageObject == null ? null
                : relay.pageObject.GetComponent(typeof(EngineComponentsCataloguePage)) as EngineComponentsCataloguePage;
            return Price(pickup, page);
        }

        // The factor on the catalogue price of parts and extras at this page: the economy step's
        // factor while the mod is on, times the Laika fan's factor of the sales while that mod is
        // on, else 1. Any further factor on the catalogue's part prices multiplies here, so the
        // rounding in PartPrice stays the last step.
        internal static decimal Factor(EngineComponentsCataloguePage page)
        {
            decimal factor = 1m;
            if (on.On) { factor *= HelperEconomyStepRules.PartFactor(Step(page)); }
            if (EcoLaikaFan.On) { factor *= EcoLaikaFan.Factor(); }
            return factor;
        }

        // The step of the page's country in the trip's economy state (0: unknown, factor 1).
        internal static int Step(EngineComponentsCataloguePage page)
        {
            RouteGenerator route = Scene.Route();
            return route == null ? 0 : HelperEconomyStepRules.Step(Country(page), route.economyState);
        }

        // The page's country: a Laika shop in a town belongs to the town's Hub_CitySpawn
        // (countryHUBCode 1 Dresden to 6 Istanbul, town k in country k - 1); the shops in Berlin
        // and at the start have no town and are in Germany.
        internal static int Country(EngineComponentsCataloguePage page)
        {
            if (page == null) { return HelperEconomyStepRules.Germany; }
            var hub = page.transform.root.GetComponentInChildren(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            return hub == null ? HelperEconomyStepRules.Germany : Math.Max(0, hub.countryHUBCode - 1);
        }

        // Paints and decals come from the page's paint and decal lists (the selected ones and the
        // pool); a paint can is also known by its PaintCan.
        static bool IsPaintOrDecal(ObjectPickup pickup, EngineComponentsCataloguePage page)
        {
            if (pickup.GetComponent(typeof(PaintCan)) != null) { return true; }
            if (page == null) { return false; }
            GameObject item = pickup.gameObject;
            return Contains(page.prefabPaintDecalsSelected, item) || Contains(page.prefabPaintDecals, item);
        }

        static bool Contains(List<GameObject> list, GameObject item)
        {
            return list != null && list.Contains(item);
        }
    }
}
