namespace NorasJalopyMods
{
    // Fix: Oil stays in an empty tank (key EmptyTankFix). The fuel tank's mix (EngineComponent.fuelMix,
    // 0 none to 3 rich) is a state of its own, not a share of the fuel: burning the fuel never touches
    // it, so a tank that runs dry keeps its mix and the next litres are mixed for free
    // (docs/game/car.md). With the fix the mix of the car's tank goes back to none, with a full
    // counter of litres until the next step, when the game finds the tank empty, and the car's
    // performance values are worked out again as the pump does after a mix change.
    public static class FixEmptyTank
    {
        // fuelTillOilDown of a tank as the game makes it.
        const int LitresPerStep = 3;

        static readonly ModSwitch on = new ModSwitch(ModKeys.EmptyTankFix);

        // Prefix of CarLogic.OutOfFuel, which the driving script calls every frame while the tank is empty.
        public static void Empty(CarLogic car)
        {
            if (!on.On || car == null) { return; }
            var performance = (CarPerformance)car.GetComponent(typeof(CarPerformance));
            if (performance != null && performance.installedFuelTank != null)
            {
                Clear((EngineComponent)performance.installedFuelTank.GetComponent(typeof(EngineComponent)));
            }
        }

        // The game's "currentFuelAmount = 0" clamp, called with the tank and the value.
        public static void Clamp(EngineComponent tank, float amount)
        {
            tank.currentFuelAmount = amount;
            if (on.On && !(amount > 0f)) { Clear(tank); }
        }

        static void Clear(EngineComponent tank)
        {
            if (tank == null || tank.fuelMix == 0) { return; }
            tank.fuelMix = 0;
            tank.fuelTillOilDown = LitresPerStep;
            if (tank.carLogic == null) { return; }
            var performance = (CarPerformance)tank.carLogic.GetComponent(typeof(CarPerformance));
            if (performance == null) { return; }
            performance.UpdateFuelEconomy();
            performance.UpdatePerformanceAcceleration();
            performance.UpdatePerformanceTopSpeed();
        }
    }
}
