using UnityEngine;

namespace NorasJalopyMods
{
    // Engine repair kits in shops (docs/game/shops.md#shop-stock).
    public static class QolShopRepairKits
    {
        static readonly ModSwitch stock = new ModSwitch(ModKeys.ShopRepairKits);

        // Replaces the count roll Random.Range(0, places + 1) of Store.SpawnRepairKits; the game's roll is
        // made in every position, so the random sequence stays the game's.
        public static int Count(int min, int max, Store store)
        {
            int roll = Random.Range(min, max);
            BigHardMode.PriceKits(store);
            Transform[] places = (object)store == null ? null : store.repairKitSpawnLocs;
            int count = places == null ? 0 : places.Length;
            // Hard mode's own count wins over the switch (the shop mods are locked in Hard mode).
            int hard;
            if (BigHardMode.ShopStock(BigHardModeRules.StockKind.EngineKit, count, store, out hard)) { return hard; }
            return HelperShopRules.Stock(stock.Value, roll, count);
        }
    }
}
