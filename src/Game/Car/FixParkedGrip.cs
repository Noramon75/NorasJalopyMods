using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Grip of the parked car (key ParkedGripFix). Stopping the car (CarLogic.DrivingStop) adds
    // 10000 to the sideways friction of every wheel so that it stays where it is, and driving off
    // (CarLogic.DrivingGo) takes the 10000 off all four wheels when the first wheel has it. Every
    // update of a tyre's grip (CarPerformance.UpdateGrip: a tyre fitted, tyre wear, a change of the
    // weather) writes the plain grip into that wheel and so drops the 10000 again. A parked car then
    // has wheels that slide, and when only some wheels lost it, driving off takes 10000 from a
    // wheel that has none (a wheel with a negative grip) or leaves it on the wheels that have it
    // (docs/game/car.md). With the fix, a wheel that had the parked grip before the update has it
    // again after it. Nothing changes for a wheel without it, and nothing about driving: the game's
    // own stop and drive-off code is not touched.
    public static class FixParkedGrip
    {
        // The game's own test of the parked state (CarLogic.DrivingStop, DrivingGo).
        const float Parked = 10000f;

        static readonly ModSwitch on = new ModSwitch(ModKeys.ParkedGripFix);
        static int wheel;
        static bool glued;

        // Prefix of CarPerformance.UpdateGrip: whether the wheel has the parked grip now.
        public static void Before(CarPerformance performance, int wheelID)
        {
            wheel = 0;
            glued = false;
            if (!on.On) { return; }
            WheelCollider collider = Collider(performance, wheelID);
            if (collider == null) { return; }
            wheel = wheelID;
            glued = collider.sidewaysFriction.extremumValue >= Parked;
        }

        // At the end of CarPerformance.UpdateGrip (the early return of a bad wheel number comes here too).
        public static void After(CarPerformance performance, int wheelID)
        {
            bool restore = glued && wheel == wheelID;
            wheel = 0;
            glued = false;
            if (!restore) { return; }
            WheelCollider collider = Collider(performance, wheelID);
            if (collider == null) { return; }
            WheelFrictionCurve curve = collider.sidewaysFriction;
            if (curve.extremumValue >= Parked) { return; }
            curve.extremumValue += Parked;
            collider.sidewaysFriction = curve;
        }

        // The wheel collider UpdateGrip changes: wheelID 1 to 4 is CarLogic.wheelObjects[wheelID - 1].
        static WheelCollider Collider(CarPerformance performance, int wheelID)
        {
            if (performance == null || wheelID < 1 || wheelID > 4) { return null; }
            CarLogic car = performance.GetComponent(typeof(CarLogic)) as CarLogic;
            if (car == null || car.wheelObjects == null || car.wheelObjects.Length < wheelID || car.wheelObjects[wheelID - 1] == null) { return null; }
            return car.wheelObjects[wheelID - 1].GetComponent(typeof(WheelCollider)) as WheelCollider;
        }
    }
}
