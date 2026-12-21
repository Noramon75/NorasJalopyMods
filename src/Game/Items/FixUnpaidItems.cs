using System.Collections;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Unpaid oil, petrol, and water usable (key UnpaidItemsFix). A shop's stock has
    // ObjectPickup.isPurchased false until the till takes it; dropping an unpaid item only puts it
    // back on the shelf. OilBottle.Action, PortableFuel.Action (pouring a can into the tank), and
    // WaterBottleLogic.Action never look at the flag, so an unpaid bottle or can can be emptied into
    // the car and then be put back on the shelf: the oil, petrol, or water stays in the car for free
    // (docs/game/items.md). RepairKit.Action already refuses an unpaid kit. With the fix these three
    // Action methods do nothing for an unpaid item. Filling a can at a pump (RefuelLogic) is another
    // path and bills the litres. A refused use shows "Pay for it first." on screen, and so does the
    // game's own refusal of an unpaid repair kit while the fix is on (RepairKitSites.Inspect).
    public static class FixUnpaidItems
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UnpaidItemsFix);

        internal static bool On { get { return on.On; } }

        // Prefix of OilBottle.Action, PortableFuel.Action, and WaterBottleLogic.Action; these are
        // coroutine starters returning an IEnumerator that Unity runs. Returns null to let the
        // original run, an empty enumerator to refuse. The item has changed nothing before its
        // coroutine starts (no pose, no isInAction), so there is nothing to put back.
        public static IEnumerator Refuse(UnityEngine.MonoBehaviour item)
        {
            if (!on.On || item == null) { return null; }
            var pickup = (ObjectPickup)item.GetComponent(typeof(ObjectPickup));
            if (pickup == null || pickup.isPurchased) { return null; }
            Log(Level.Debug, "unpaid items: " + item.name + " is not paid for and cannot be used");
            HelperUnpaidTool.Note();
            return new object[0].GetEnumerator();
        }
    }
}
