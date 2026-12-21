using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Acceleration boosted (cheat): multiplies the game's torque forwards and in reverse by the chosen
    // factor (HelperSlopeBoost), and the force of pushing the car by hand (PushPower).
    public static class CheatHighAcceleration
    {
        internal static readonly ModSwitch high = new ModSwitch(ModKeys.HighAcceleration);
        static string factorOf;
        static float factor = 1f;

        // The chosen factor, 1 when the mod is off; parsed again only when the value changes.
        internal static float Factor
        {
            get
            {
                string value = high.Value;
                if (!ReferenceEquals(value, factorOf)) { factorOf = value; factor = CheatHighAccelerationRules.Factor(value); }
                return factor;
            }
        }

        internal static bool Active { get { return Factor > 1f; } }

        // Acceleration boosted: the game sets positive torque only below its speed limit and negative
        // torque only above its reverse limit (WheelScriptPC.TorqueControle: topSpeed,
        // maxReverseSpeed), so neither top speed changes and the engine sound table is not overrun
        // (an uphill assist without a limit would overrun it).
        // Negative torque while still rolling forwards is the reverse key braking; that stays as
        // in the game.
        // The message once per game start: the factor is always on, a line every few seconds said nothing new.
        static bool forwardShown, reverseShown;

        internal static float High(WheelScriptPC wheel, float baseTorque)
        {
            float extra = Factor - 1f;
            if (extra <= 0f || !wheel.isBeingDriven || baseTorque == 0f) { return 0f; }
            if (baseTorque < 0f)
            {
                WheelCollider collider = wheel.GetComponent(typeof(WheelCollider)) as WheelCollider;
                Rigidbody body = collider == null ? null : collider.attachedRigidbody;
                CarControleScript car = body == null ? null : body.transform.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
                if (car == null || car.currentSpeed > 0.5f) { return 0f; }
                if (!reverseShown) { reverseShown = true; Log(Level.Info, "Acceleration boosted: reverse torque x" + Factor); }
                return extra;
            }
            if (!forwardShown) { forwardShown = true; Log(Level.Info, "Acceleration boosted: torque x" + Factor); }
            return extra;
        }

        // Prefix of DragRigidbody.Start: a click on the car pushes it with
        // AddForce(forward * pushPower) (DragRigidbody.Update); with Acceleration boosted the force is
        // as many times stronger as the torque.
        public static void PushPower(DragRigidbody hands)
        {
            if (!Active || (object)hands == null) { return; }
            hands.pushPower *= Factor;
            Log(Level.Trace, "Acceleration boosted: push force " + hands.pushPower);
        }
    }
}
