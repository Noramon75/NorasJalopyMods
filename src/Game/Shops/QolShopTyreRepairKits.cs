using UnityEngine;

namespace NorasJalopyMods
{
    // Tyre repair kits in shops (docs/game/shops.md#shop-stock).
    public static class QolShopTyreRepairKits
    {
        static readonly ModSwitch stock = new ModSwitch(ModKeys.ShopTyreRepairKits);

        // Replaces the count roll Random.Range(0, places + 1) of Store.SpawnTyreRepairKits; the game's roll is
        // made in every position, so the random sequence stays the game's.
        public static int Count(int min, int max, Store store)
        {
            int roll = Random.Range(min, max);
            Transform[] places = (object)store == null ? null : store.tyreRepairKitSpawnLocs;
            return HelperShopRules.Stock(stock.Value, roll, places == null ? 0 : places.Length);
        }
    }
}
