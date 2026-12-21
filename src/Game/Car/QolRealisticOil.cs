using UnityEngine;

namespace NorasJalopyMods
{
    // Oil behaves more realistically (docs/game/car.md): postfixes on CarPerformance's fuel economy, top speed, and
    // acceleration take the game's factor for the oil mix out of the computed value and put the
    // mod's in (QolRealisticOilRules). Each applies under the same condition as the game's own
    // factor: the fuel economy only with a tank and the engine running at that moment, top speed
    // and acceleration with a tank. The warnings and texts about the mix stay the game's.
    public static class QolRealisticOil
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.RealisticOil);

        static int Mix(CarPerformance p)
        {
            if (p.installedFuelTank == null) { return -1; }
            EngineComponent tank = p.installedFuelTank.GetComponent(typeof(EngineComponent)) as EngineComponent;
            return tank == null ? -1 : tank.fuelMix;
        }

        static CarControleScript Control(CarPerformance p)
        {
            Transform t = p.transform.parent == null ? null : p.transform.parent.parent;
            return t == null ? null : t.GetComponent(typeof(CarControleScript)) as CarControleScript;
        }

        // Postfix of CarPerformance.UpdateFuelEconomy. The weight term comes after the mix factor in
        // the game, so it is taken out before the rescale and added back (with Heavier car uses more
        // fuel its sign is the fix's).
        public static void AfterFuelEconomy(CarPerformance p)
        {
            if (!on.On) { return; }
            CarLogic logic = p.GetComponent(typeof(CarLogic)) as CarLogic;
            int mix = Mix(p);
            if (logic == null || !logic.engineOn || mix < 0) { return; }
            float weight = p.totalCarWeight * FixFuelWeight.WeightFactor(0.0125f);
            p.actualFuelConsumptionRate = QolRealisticOilRules.Rescale(p.actualFuelConsumptionRate - weight, mix, QolRealisticOilRules.GameRange, QolRealisticOilRules.Range) + weight;
        }

        // The second "fuelMix == 2" of the engine pitch blocks in CarLogic and IgnitionLogic, where
        // the game meant 3: with the mod a rich mix gets its lower pitch (engine pitch / 1.1).
        public static int RichMix(int value)
        {
            return on.On ? 3 : value;
        }

        // Postfix of CarPerformance.UpdatePerformanceTopSpeed; the driving script's top speed is set
        // again as the game sets it (half the value, not while the car is pushed).
        public static void AfterTopSpeed(CarPerformance p)
        {
            if (!on.On) { return; }
            int mix = Mix(p);
            if (mix < 0) { return; }
            p.actualTopSpeed = QolRealisticOilRules.Rescale(p.actualTopSpeed, mix, QolRealisticOilRules.GameTopSpeed, QolRealisticOilRules.TopSpeed);
            CarLogic logic = p.GetComponent(typeof(CarLogic)) as CarLogic;
            CarControleScript control = Control(p);
            if (logic != null && !logic.isPushingCar && control != null) { control.topSpeed = p.actualTopSpeed / 2f; }
        }

        // Postfix of CarPerformance.UpdatePerformanceAcceleration. The game's weight adjustment after
        // the mix factor is a factor too, so the rescale holds for the final value; the torque is set
        // again as the game sets it (90 / value * 0.75, not while the car is pushed).
        public static void AfterAcceleration(CarPerformance p)
        {
            if (!on.On) { return; }
            int mix = Mix(p);
            if (mix < 0) { return; }
            p.actualAcceleration = QolRealisticOilRules.Rescale(p.actualAcceleration, mix, QolRealisticOilRules.GameAcceleration, QolRealisticOilRules.Acceleration);
            CarLogic logic = p.GetComponent(typeof(CarLogic)) as CarLogic;
            CarControleScript control = Control(p);
            if (logic != null && !logic.isPushingCar && control != null) { control.maxTorque = 90f / p.actualAcceleration * 0.75f; }
        }
    }
}
