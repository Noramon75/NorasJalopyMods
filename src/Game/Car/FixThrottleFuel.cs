namespace NorasJalopyMods
{
    // Fix: Fuel taken while pushing or with the engine off (key ThrottleFuelFix). A tap of the
    // throttle key below 15 km/h (CarControleScript.Update) adds 5 to the speed and takes 0.1 from
    // the tank (and adds it to the fuel statistics) without asking whether the engine runs. The
    // script is also switched on while the player pushes the car, so every tap while pushing, or
    // with the engine off, empties the tank a little (docs/game/car.md). With the fix those taps take
    // no fuel; the speed they add is left as the game has it.
    public static class FixThrottleFuel
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.ThrottleFuelFix);

        // Replaces the 0.1 the tap takes (from the tank and into the statistics): 0 with the engine off.
        public static float Amount(CarControleScript driver, float amount)
        {
            if (!on.On || driver == null || driver.carLogic == null) { return amount; }
            CarLogic car = driver.carLogic.GetComponent(typeof(CarLogic)) as CarLogic;
            return car != null && !car.engineOn ? 0f : amount;
        }
    }
}
