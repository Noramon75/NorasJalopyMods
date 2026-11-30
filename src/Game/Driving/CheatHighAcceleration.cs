using UnityEngine;

namespace NorasJalopyMods
{
    // High acceleration (cheat): multiplies the game's torque forwards and in reverse
    // (HelperSlopeBoost), and raises the force of pushing the car by hand (PushPower).
    public static class CheatHighAcceleration
    {
        internal static bool? high;

        // High acceleration: the game sets positive torque only below its speed limit and negative
        // torque only above its reverse limit (WheelScriptPC.TorqueControle: topSpeed,
        // maxReverseSpeed), so neither top speed changes and the engine sound table is not overrun
        // (the cause of the overspeed in an earlier version was the uphill assist without a limit).
        // Negative torque while still rolling forwards is the reverse key braking; that stays as
        // in the game.
        // The message once per game start: the factor is always on, a line every few seconds said nothing new.
        static bool forwardShown, reverseShown;

        internal static float High(WheelScriptPC wheel, float baseTorque)
        {
            if (!high.Value || !wheel.isBeingDriven || baseTorque == 0f) { return 0f; }
            if (baseTorque < 0f)
            {
                WheelCollider collider = wheel.GetComponent(typeof(WheelCollider)) as WheelCollider;
                Rigidbody body = collider == null ? null : collider.attachedRigidbody;
                CarControleScript car = body == null ? null : body.transform.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
                if (car == null || car.currentSpeed > 0.5f) { return 0f; }
                if (!reverseShown) { reverseShown = true; Messages.Log(ModKeys.HighAcceleration + ".Reverse", "High acceleration: reverse torque x" + (1f + HelperSlopeBoostRules.HighAccelerationExtra)); }
                return HelperSlopeBoostRules.HighAccelerationExtra;
            }
            if (!forwardShown) { forwardShown = true; Messages.Log(ModKeys.HighAcceleration, "High acceleration: torque x" + (1f + HelperSlopeBoostRules.HighAccelerationExtra)); }
            return HelperSlopeBoostRules.HighAccelerationExtra;
        }

        // Prefix of DragRigidbody.Start: a click on the car pushes it with
        // AddForce(forward * pushPower) (DragRigidbody.Update); with High acceleration the force is
        // as many times stronger as the torque.
        public static void PushPower(DragRigidbody hands)
        {
            if (high == null) { high = Settings.On(ModKeys.HighAcceleration); }
            if (!high.Value || (object)hands == null) { return; }
            hands.pushPower *= 1f + HelperSlopeBoostRules.HighAccelerationExtra;
            if (Messages.Enabled) { Settings.Log("High acceleration: push force " + hands.pushPower); }
        }
    }
}
