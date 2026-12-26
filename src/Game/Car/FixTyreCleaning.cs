using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Tyres cannot be cleaned (key TyreCleaningFix). The sponge (Sponge.Action) finds the dirt of
    // a tyre by the position flags of the tyre's FrameDirt (leftFrontTyre .. rightRearTyre) in
    // CarLogic.<position>WheelDirt, and FrameDirt.Clean tells the Director to wash that position.
    // The game sets the flags and the Director reference of a tyre only when the car is loaded
    // (CarPerformance.LoadTyreComponents); HoldingLogic, which fits a tyre, sets only
    // CarLogic.<position>WheelDirt. A tyre fitted to another position than its flag says, or one that
    // never had the Director, reads and washes the wrong tyre or does nothing; and the sponge's
    // branch for the front right tyre reads rlWheelDirt (docs/game/car.md). With the fix fitting a
    // tyre sets its flags (only its position true) and the Director, and the sponge reads
    // frWheelDirt for the front right tyre.
    public static class FixTyreCleaning
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.TyreCleaningFix);

        // The stores of HoldingLogic replace "stfld CarLogic::<position>WheelDirt".
        public static void FitFL(CarLogic car, GameObject dirt) { car.flWheelDirt = dirt; Fit(dirt, true, false, false, false); }
        public static void FitFR(CarLogic car, GameObject dirt) { car.frWheelDirt = dirt; Fit(dirt, false, true, false, false); }
        public static void FitRL(CarLogic car, GameObject dirt) { car.rlWheelDirt = dirt; Fit(dirt, false, false, true, false); }
        public static void FitRR(CarLogic car, GameObject dirt) { car.rrWheelDirt = dirt; Fit(dirt, false, false, false, true); }

        // The "ldfld CarLogic::rlWheelDirt" in the sponge's branch of the front right tyre.
        public static GameObject FrontRightDirt(CarLogic car)
        {
            return on.On ? car.frWheelDirt : car.rlWheelDirt;
        }

        // The dirt object is the second child of the tyre, whose FrameDirt sits on the tyre itself.
        static void Fit(GameObject dirt, bool leftFront, bool rightFront, bool leftRear, bool rightRear)
        {
            if (!on.On || dirt == null || dirt.transform.parent == null) { return; }
            var frame = (FrameDirt)dirt.transform.parent.GetComponent(typeof(FrameDirt));
            if (frame == null) { return; }
            frame.leftFrontTyre = leftFront;
            frame.rightFrontTyre = rightFront;
            frame.leftRearTyre = leftRear;
            frame.rightRearTyre = rightRear;
            frame.director = GameObject.FindWithTag("Director");
        }
    }
}
