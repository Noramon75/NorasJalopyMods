using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Trade goods in shops (docs/game/shops.md#shop-stock).
    public static class QolShopTradeGoods
    {
        static readonly ModSwitch stock = new ModSwitch(ModKeys.ShopTradeGoods);

        // Replaces each count roll (int)Random.Range(0f, places * share) of Store.SpawnSupplies; good
        // is 0..5 (supplySpawnLocs1..6). The good without stock (state 0: the banned good, buy price 0,
        // marked by the "(X)" card, see StoreSpawnSupplies) has no roll and stays empty. The game's
        // roll is made in every position.
        public static float Count(float min, float max, Store store, int good)
        {
            float roll = Random.Range(min, max);
            // The game sets the prices by supplyNumbers but the counts by the shelf's own index, so a
            // good can be put out with buy price 0, which the till charges as 0 (free). Such a good keeps
            // the game's count instead of filling its shelf, also in Hard mode.
            if (BigHardMode.On && !Free(store, good))
            {
                // Hard mode's share of the game's count wins over the switch (locked in Hard mode).
                int count = BigHardModeRules.TradeGoods(BigHardMode.HardLevel, (int)roll);
                Log(Level.Debug, "Hard mode: trade good " + good + " of " + ((object)store == null ? "?" : store.name) + ": " + (int)roll + " -> " + count);
                return count;
            }
            string value = stock.Value;
            if (value != HelperShopRules.AtLeastOne && value != HelperShopRules.Full) { return roll; }
            if (Free(store, good)) { return roll; }
            List<Transform> places = Places(store, good);
            return HelperShopRules.Stock(value, (int)roll, places == null ? 0 : places.Count);
        }

        static bool Free(Store s, int good)
        {
            float[] prices = (object)s == null ? null : s.supplyCatalogueBuyPrices;
            return prices != null && good >= 0 && good < prices.Length && prices[good] <= 0f;
        }

        static List<Transform> Places(Store s, int good)
        {
            if ((object)s == null) { return null; }
            switch (good)
            {
                case 0: return s.supplySpawnLocs1;
                case 1: return s.supplySpawnLocs2;
                case 2: return s.supplySpawnLocs3;
                case 3: return s.supplySpawnLocs4;
                case 4: return s.supplySpawnLocs5;
                case 5: return s.supplySpawnLocs6;
                default: return null;
            }
        }
    }
}
