using System.Reflection;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Close boot and bonnet when driving off (docs/game/car.md), from the hook CarDrivingGo.
    public static class QolCloseBootAndBonnet
    {
        internal static readonly ModSwitch closeBoot = new ModSwitch(ModKeys.CloseBootAndBonnet);
        static FieldInfo bonnetOpen;

        // BonnetLogic.open is private; it is the flag Trigger itself tests (a closed but popped
        // bonnet is opened by Trigger), so it is read by reflection.
        internal static void CloseBonnet(GameObject part)
        {
            if (part == null) { return; }
            var bonnet = part.GetComponent(typeof(BonnetLogic)) as BonnetLogic;
            if (bonnet == null) { return; }
            if (bonnetOpen == null) { bonnetOpen = typeof(BonnetLogic).GetField("open", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); }
            if (bonnetOpen == null || !(bool)bonnetOpen.GetValue(bonnet)) { return; }
            part.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
            Log(Level.Info, "Closed the bonnet when driving off");
        }
    }
}
