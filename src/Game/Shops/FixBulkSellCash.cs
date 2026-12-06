using System.Reflection;
using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Shop cash for bulk sales (key BulkSellCashFix). Selling the contents of a basket
    // (Shop.BulkTransaction) checks for every good that the shop can pay it (the good's sell value
    // less what the shop owes already against the shop's cash, Shop.shopCash, 200 to 600): the code
    // for the first slot group, the single slots, has the check, the four groups of larger goods
    // (2x2x1, 2x1x2, 2x2x2, 2x2x3) do not, so a basket of larger goods is paid out whatever the
    // shop has (docs/game/shops.md). With the fix those groups make the same check and answer with
    // the shop's "insufficient funds" dialog, the good stays in the basket.
    public static class FixBulkSellCash
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BulkSellCashFix);
        // The shop's private flag that lets the next transaction start; the game sets it at the end of every refusal.
        static readonly FieldInfo Ready = typeof(Shop).GetField("ready", BindingFlags.NonPublic | BindingFlags.Instance);

        // Called before a larger good is taken out of the basket for selling; true: the shop cannot
        // pay it, so the good stays and the transaction ends (the caller jumps to the end of the
        // coroutine step), after the same reaction as for a single-slot good.
        public static bool Short(Shop shop, GameObject good)
        {
            if (!on.On || shop == null || good == null) { return false; }
            ObjectPickup pickup = good.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (pickup == null) { return false; }
            // The game's own test for single slots: -(totalPrice - sellValue) <= shopCash.
            if (CheatShopsBuyEverything.SellValue(pickup) - shop.totalPrice <= shop.shopCash) { return false; }
            shop.StartCoroutine_Auto(shop.ClearDialogue(0f));
            shop.StopCoroutine("ShopInsufficientFunds");
            shop.StartCoroutine("ShopInsufficientFunds");
            if (Ready != null) { Ready.SetValue(shop, true); }
            return true;
        }
    }
}
