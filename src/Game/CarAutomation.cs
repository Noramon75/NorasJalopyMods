using System.Reflection;
using UnityEngine;

namespace NorasJalopyMods
{
    // Close boot and bonnet / Close doors when driving off (docs/home-and-car.md). Prefix of
    // CarLogic.DrivingGo, which the handbrake lever and the handbrake key both end in. The parts
    // are closed the way the game closes the boot at the border: SendMessage("Trigger"). Trigger
    // toggles, so it is sent only to a part that is open; on a closed bonnet it would open it
    // (user request, 2026-11-28).
    public static class CarAutomation
    {
        static bool? closeBoot;
        static bool? closeDoors;
        static FieldInfo bonnetOpen;

        public static void DrivingGo(CarLogic car)
        {
            if (closeBoot == null) { closeBoot = Settings.On(ModKeys.CloseBootAndBonnet); }
            if (closeDoors == null) { closeDoors = Settings.On(ModKeys.CloseDoors); }
            if ((object)car == null || !(closeBoot.Value || closeDoors.Value)) { return; }

            if (closeBoot.Value)
            {
                CloseDoor(car.bootLid, "boot");
                CloseBonnet(car.bonnetObj);
            }
            if (closeDoors.Value)
            {
                CloseDoor(car.leftDoor, "driver's door");
                CloseDoor(car.rightDoor, "passenger's door");
            }
        }

        // A locked door only rattles on Trigger, and a door that is not open must not be toggled.
        static void CloseDoor(GameObject part, string name)
        {
            if (part == null) { return; }
            var door = part.GetComponent(typeof(DoorLogic)) as DoorLogic;
            if (door == null || !door.open || door.isLocked) { return; }
            part.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
            Messages.Show(name == "boot" ? ModKeys.CloseBootAndBonnet : ModKeys.CloseDoors, "Closed the " + name + " when driving off");
        }

        // BonnetLogic.open is private; it is the flag Trigger itself tests (a closed but popped
        // bonnet is opened by Trigger), so it is read by reflection.
        static void CloseBonnet(GameObject part)
        {
            if (part == null) { return; }
            var bonnet = part.GetComponent(typeof(BonnetLogic)) as BonnetLogic;
            if (bonnet == null) { return; }
            if (bonnetOpen == null) { bonnetOpen = typeof(BonnetLogic).GetField("open", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); }
            if (bonnetOpen == null || !(bool)bonnetOpen.GetValue(bonnet)) { return; }
            part.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
            Messages.Show(ModKeys.CloseBootAndBonnet, "Closed the bonnet when driving off");
        }
    }
}
