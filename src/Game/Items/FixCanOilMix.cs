namespace NorasJalopyMods
{
    // Fix: Oil mix of a refilled petrol can (key CanOilMixFix). Filling a petrol can at a pump
    // (RefuelLogic) counts litres down in the can's fuelTillOilDown and calls PortableFuel.FuelOilDown
    // when it reaches 0, which makes the mix one step leaner. The car tank's path sets the counter
    // back to 3 after each step; the can's does not, so after the first 3 litres every further litre
    // takes another mix step (docs/game/items.md). With the fix FuelOilDown sets the counter back to 3.
    public static class FixCanOilMix
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.CanOilMixFix);

        // Postfix of PortableFuel.FuelOilDown.
        public static void Reset(PortableFuel can)
        {
            if (on.On && can != null) { can.fuelTillOilDown = 3; }
        }
    }
}
