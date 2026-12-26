using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Car can be pushed with the wheels turned (key PushTurned). A parked car has 10000 more sideways
    // friction on every wheel (CarLogic.DrivingStop), so that it stays where it is; driving off
    // takes it away (DrivingGo), pushing at the steering wheel does not (PushCarGo only releases the
    // brakes). Rolling straight on the wheels do not slip sideways and the friction does nothing;
    // with the front wheels turned it holds the car against the weak push. The mod takes the 10000
    // off for as long as the car is pushed and puts it back when the push ends, before the game's
    // own code goes on, so the parked car stands as firmly as before. The game also pushes much
    // weaker backwards than forwards, too weak to start the car with the wheels turned; the mod
    // raises that torque to the forward one (QolPushTurnedRules, hook WheelFixedUpdate).
    public static class QolPushTurned
    {
        // The game's own amount and test of the parked state (CarLogic.DrivingStop, DrivingGo).
        const float Parked = 10000f;

        static readonly ModSwitch on = new ModSwitch(ModKeys.PushTurned);
        // The wheels whose parked friction is off during this push.
        static readonly WheelCollider[] loose = new WheelCollider[4];
        // The car's controller while the car is pushed with the mod on, else null.
        static CarControleScript pushed;

        // Whether the hook in the wheels' FixedUpdate has anything to do.
        internal static bool Pushing { get { return (object)pushed != null; } }

        // Prefix of CarLogic.PushCarGo.
        public static void Start(CarLogic car)
        {
            Restore();
            if (!on.On || car == null || car.wheelObjects == null || car.wheelObjects.Length < loose.Length) { return; }
            // The game does not start the push with a wheel missing.
            for (int i = 0; i < loose.Length; i++) { if (car.wheelObjects[i] == null) { return; } }
            int count = 0;
            for (int i = 0; i < loose.Length; i++)
            {
                WheelCollider wheel = car.wheelObjects[i].GetComponent(typeof(WheelCollider)) as WheelCollider;
                if (wheel == null || wheel.sidewaysFriction.extremumValue < Parked) { continue; }
                Add(wheel, -Parked);
                loose[i] = wheel;
                count++;
            }
            if (car.carDriver != null) { pushed = car.carDriver.GetComponent(typeof(CarControleScript)) as CarControleScript; }
            Log(Level.Trace, "Push with the wheels turned: parked friction off on " + count + " wheels");
        }

        // Prefix of CarLogic.PushCarStop. Also with the mod switched off during the push.
        public static void Stop(CarLogic car)
        {
            Restore();
        }

        // Right after the game set a wheel's torque (WheelFixedUpdate), only while Pushing.
        internal static void Torque(WheelScriptPC wheel)
        {
            if (pushed == null) { pushed = null; return; }
            // With the brake on the game sets no new torque; the collider still has the raised one.
            if (!wheel.isBeingDriven || pushed.braked) { return; }
            WheelCollider collider = wheel.GetComponent(typeof(WheelCollider)) as WheelCollider;
            if (collider == null) { return; }
            float torque = collider.motorTorque;
            float raised = QolPushTurnedRules.Backward(torque, pushed.maxTorque, pushed.lowSpeedTorqueMultiplier, pushed.currentSpeed, pushed.lowSpeedTorqueChangeOver);
            if (raised != torque) { collider.motorTorque = raised; }
        }

        // Each wheel gets back what was taken from it, unless it has the parked friction again.
        static void Restore()
        {
            pushed = null;
            for (int i = 0; i < loose.Length; i++)
            {
                WheelCollider wheel = loose[i];
                loose[i] = null;
                if (wheel != null && wheel.sidewaysFriction.extremumValue < Parked) { Add(wheel, Parked); }
            }
        }

        static void Add(WheelCollider wheel, float amount)
        {
            WheelFrictionCurve curve = wheel.sidewaysFriction;
            curve.extremumValue += amount;
            wheel.sidewaysFriction = curve;
        }
    }
}
