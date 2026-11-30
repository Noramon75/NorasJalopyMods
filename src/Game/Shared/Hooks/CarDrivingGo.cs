namespace NorasJalopyMods
{
    // Prefix of CarLogic.DrivingGo, which the handbrake lever and the handbrake key both end in:
    // Close boot and bonnet and Close doors when driving off (docs/home-and-car.md). The parts are
    // closed the way the game closes the boot at the border: SendMessage("Trigger"). Trigger
    // toggles, so it is sent only to a part that is open; on a closed bonnet it would open it.
    public static class CarDrivingGo
    {
        public static void DrivingGo(CarLogic car)
        {
            if (QolCloseBootAndBonnet.closeBoot == null) { QolCloseBootAndBonnet.closeBoot = Settings.On(ModKeys.CloseBootAndBonnet); }
            if (QolCloseDoors.closeDoors == null) { QolCloseDoors.closeDoors = Settings.On(ModKeys.CloseDoors); }
            if ((object)car == null || !(QolCloseBootAndBonnet.closeBoot.Value || QolCloseDoors.closeDoors.Value)) { return; }

            if (QolCloseBootAndBonnet.closeBoot.Value)
            {
                HelperCloseDoor.CloseDoor(car.bootLid, "boot");
                QolCloseBootAndBonnet.CloseBonnet(car.bonnetObj);
            }
            if (QolCloseDoors.closeDoors.Value)
            {
                HelperCloseDoor.CloseDoor(car.leftDoor, "driver's door");
                HelperCloseDoor.CloseDoor(car.rightDoor, "passenger's door");
            }
        }
    }
}
