using UnityEngine;

namespace NorasJalopyMods
{
    // Oil in shops (docs/game/shops.md#shop-stock).
    public static class QolShopOil
    {
        static readonly ModSwitch stock = new ModSwitch(ModKeys.ShopOil);

        // Replaces the count roll Random.Range(oilMin, oilMax) of Store.SpawnOils; the game's roll is
        // made in every position, so the random sequence stays the game's.
        public static int Count(int min, int max, Store store)
        {
            int roll = Random.Range(min, max);
            Transform[] places = (object)store == null ? null : store.oilSpawnLocs;
            return HelperShopRules.Stock(stock.Value, roll, places == null ? 0 : places.Length);
        }
    }
}
