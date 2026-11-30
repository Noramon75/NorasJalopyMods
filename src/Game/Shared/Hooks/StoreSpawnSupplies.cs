using UnityEngine;

namespace NorasJalopyMods
{
    // Postfix of Store.SpawnSupplies, for Shops buy every good and No illegal goods.
    public static class StoreSpawnSupplies
    {
        // End of Store.SpawnSupplies: the shelf card "(X)" (saleSigns[0], named BannedCard in the scene
        // data) marks the good the shop has no stock of. With Shops buy every good or No illegal goods
        // it is hidden.
        public static void AfterSupplies(Store store)
        {
            if ((object)store == null || (!CheatShopsBuyEverything.BuyAll && !Settings.On(ModKeys.NoIllegalGoods))) { return; }
            try
            {
                GameObject[] signs = store.saleSigns;
                if (signs == null || signs.Length == 0 || signs[0] == null || !signs[0].activeSelf) { return; }
                signs[0].SetActive(false);
                Messages.Log(ModKeys.ShopsBuyEverything + ".Card", "Shops: banned card on the shelf hidden");
            }
            catch (System.Exception e) { Settings.Log("banned card: " + e.Message); }
        }
    }
}
