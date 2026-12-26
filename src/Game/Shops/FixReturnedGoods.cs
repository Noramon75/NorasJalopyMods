using System.Collections;
using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Goods stuck on the shelf after the reset lever (key ReturnedGoodsFix), docs/game/shops.md.
    // Taking a good switches its collider off (ObjectPickup.PickUp). Dropping an unpaid good switches
    // it on again before ObjectPickup.ReturnToShelf puts the good back, but Shop.ReturnAllToShelf (the
    // reset lever, and a wallet that cannot cover the sum) calls ReturnToShelf for the goods in the
    // hands without that: the good lies on its shelf and the player's aim goes through it. For the
    // second and third hand it also starts ObjectPickup.MoveToSlot1, whose last part runs a frame
    // later, turns the good on the shelf, and shows its drop-off points as if it were held.
    public static class FixReturnedGoods
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.ReturnedGoodsFix);

        // Postfix of ObjectPickup.ReturnToShelf.
        public static void Returned(ObjectPickup good)
        {
            if (!on.On || good == null || good.isPurchased || good.returnPosition == null) { return; }
            Release(good);
            if (good.gameObject.activeInHierarchy) { good.StartCoroutine(AfterMove(good)); }
        }

        // Once a pending MoveToSlot1 has ended, unless the good was taken again.
        static IEnumerator AfterMove(ObjectPickup good)
        {
            yield return null;
            yield return null;
            if (good == null || good.returnPosition == null || good.transform.parent != good.returnPosition.transform) { yield break; }
            good.transform.localPosition = Vector3.zero;
            good.transform.localRotation = Quaternion.identity;
            Release(good);
        }

        // What dropping a good does before it goes back.
        static void Release(ObjectPickup good)
        {
            Collider shape = good.GetComponent<Collider>();
            if (shape != null) { shape.enabled = true; }
            if (good.dropOffPoints == null) { return; }
            foreach (GameObject point in good.dropOffPoints)
            {
                HoldingLogic place = point == null ? null : point.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
                if (place != null) { place.NoLongerHolding(); }
            }
        }
    }
}
