using UnityEngine;

namespace NorasJalopyMods
{
    // Closes an open car door when driving off (Close boot and bonnet, Close doors).
    public static class HelperCloseDoor
    {
        // A locked door only rattles on Trigger, and a door that is not open must not be toggled.
        internal static void CloseDoor(GameObject part, string name)
        {
            if (part == null) { return; }
            var door = part.GetComponent(typeof(DoorLogic)) as DoorLogic;
            if (door == null || !door.open || door.isLocked) { return; }
            part.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
            Messages.Log(name == "boot" ? ModKeys.CloseBootAndBonnet : ModKeys.CloseDoors, "Closed the " + name + " when driving off");
        }
    }
}
