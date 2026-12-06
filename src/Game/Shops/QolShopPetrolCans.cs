using UnityEngine;

namespace NorasJalopyMods
{
    // Petrol cans in shops (docs/game/shops.md#shop-stock).
    public static class QolShopPetrolCans
    {
        static readonly ModSwitch stock = new ModSwitch(ModKeys.ShopPetrolCans);

        // Replaces the count roll Random.Range(0, places + 1) of Store.SpawnGasCans; the game's roll is
        // made in every position, so the random sequence stays the game's.
        public static int Count(int min, int max, Store store)
        {
            int roll = Random.Range(min, max);
            Transform[] places = (object)store == null ? null : store.gasCanSpawnLocs;
            return HelperShopRules.Stock(stock.Value, roll, places == null ? 0 : places.Length);
        }
    }
}
