using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Fuel leak of a broken tank (key FuelLeakFix). A fuel tank at condition 0 starts
    // InvokeRepeating("LeakFuel", 0, 1), so LeakFuel runs once per second, but it takes
    // 0.001 * Time.deltaTime litres: the frame time of whatever frame the call lands in, about
    // 0.001 litre per minute at 60 fps, and the less the faster the game runs (docs/game/car.md).
    // With the fix the factor is the interval of the invoke, 1 second, so the tank loses
    // 0.001 litre per second at any frame rate. The loss itself is the game's subtraction, which
    // No wear and drain still switches off.
    public static class FixFuelLeak
    {
        // The interval of InvokeRepeating("LeakFuel", 0f, 1f).
        const float Interval = 1f;

        static readonly ModSwitch on = new ModSwitch(ModKeys.FuelLeakFix);

        // The "call Time.get_deltaTime" of LeakFuel.
        public static float Seconds()
        {
            return on.On ? Interval : Time.deltaTime;
        }
    }
}
