using UnityEngine;

namespace NorasJalopyMods
{
    // Water in shops (docs/game/shops.md#shop-stock).
    public static class QolShopWater
    {
        static readonly ModSwitch stock = new ModSwitch(ModKeys.ShopWater);

        // Replaces the count roll Random.Range(waterMin, waterMax) of Store.SpawnWater; the game's roll is
        // made in every position, so the random sequence stays the game's.
        public static int Count(int min, int max, Store store)
        {
            int roll = Random.Range(min, max);
            Transform[] places = (object)store == null ? null : store.waterSpawnLocs;
            return HelperShopRules.Stock(stock.Value, roll, places == null ? 0 : places.Length);
        }
    }
}
