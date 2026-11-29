using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Less slope braking and Minimum uphill speed (driving mods, opt-in): the game drives the car
    // with a constant motor torque per driven wheel (WheelScriptPC.TorqueControle, no gearbox), so
    // even small inclines eat most of it. After the game set the torque, uphill and with throttle
    // only, it is raised by a share from SlopeBoost (at most +50 % or +100 %). On the flat nothing
    // changes, and above the game's speed limit the game sets no positive torque, so the top speed
    // stays as it is.
    // High acceleration (cheat) uses the same hook and multiplies the game's torque forwards and in
    // reverse, and raises the force of pushing the car by hand (PushPower).
    public static class SlopeAssist
    {
        static bool? on;
        static bool? minSpeed;
        static bool? high;

        // Right after WheelScriptPC.TorqueControle() in WheelScriptPC.FixedUpdate.
        public static void After(WheelScriptPC wheel)
        {
            if (on == null) { on = Settings.On(ModKeys.SlopeAssist); }
            if (minSpeed == null) { minSpeed = Settings.On(ModKeys.MinUphillSpeed); }
            if (high == null) { high = Settings.On(ModKeys.HighAcceleration); }
            if ((!on.Value && !minSpeed.Value && !high.Value) || (object)wheel == null) { return; }
            Apply(wheel);
        }

        // Per wheel (instance id): the torque this mod wrote last step, the game's torque it was
        // based on, and the smoothed slope. TorqueControle does not set the torque in every step
        // (handbrake on, nobody driving, standing still at the speed limit checks), so the collider
        // keeps the old value; adding to that again every step made the torque grow without limit,
        // and the car shot off when the handbrake was released (0 to
        // 120 km/h in 2 s).
        struct Wheel { public float Torque; public float Base; public float Slope; }
        static readonly Dictionary<int, Wheel> wheels = new Dictionary<int, Wheel>();

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Apply(WheelScriptPC wheel)
        {
            WheelCollider collider = wheel.GetComponent(typeof(WheelCollider)) as WheelCollider;
            if (collider == null) { return; }
            int id = wheel.GetInstanceID();
            float current = collider.motorTorque;
            Wheel last;
            bool known = wheels.TryGetValue(id, out last);
            // The direction the wheel rolls along the ground; positive torque pushes that way, so its
            // height component is the slope in the driving direction. The car body's own forward
            // axis points sideways (third-person finding). In the air the slope eases
            // back towards flat.
            WheelHit hit;
            bool grounded = collider.GetGroundHit(out hit);
            float slope = SlopeBoost.Smooth(known ? last.Slope : 0f, grounded ? hit.forwardDir.y : 0f, Time.fixedDeltaTime);
            // Unchanged since this mod wrote it: the game did not set a new torque in this step.
            bool stale = known && current == last.Torque;
            float baseTorque = stale ? last.Base : current;
            // High acceleration applies to every fresh torque of the game, also while a wheel is
            // briefly off the ground (rolling off down a slope dropped it before); the uphill share
            // needs the ground's slope.
            float share = stale ? 0f : (grounded ? Share(wheel, collider, baseTorque, slope) : 0f) + High(wheel, baseTorque);
            float torque = baseTorque * (1f + share);
            if (torque != current) { collider.motorTorque = torque; }
            wheels[id] = new Wheel { Torque = torque, Base = baseTorque, Slope = slope };
        }

        // High acceleration: the game sets positive torque only below its speed limit and negative
        // torque only above its reverse limit (WheelScriptPC.TorqueControle: topSpeed,
        // maxReverseSpeed), so neither top speed changes and the engine sound table is not overrun
        // (the cause of the overspeed in an earlier version was the uphill assist without a limit).
        // Negative torque while still rolling forwards is the reverse key braking; that stays as
        // in the game.
        // The message once per game start: the factor is always on, a line every few seconds said nothing new.
        static bool forwardShown, reverseShown;

        static float High(WheelScriptPC wheel, float baseTorque)
        {
            if (!high.Value || !wheel.isBeingDriven || baseTorque == 0f) { return 0f; }
            if (baseTorque < 0f)
            {
                WheelCollider collider = wheel.GetComponent(typeof(WheelCollider)) as WheelCollider;
                Rigidbody body = collider == null ? null : collider.attachedRigidbody;
                CarControleScript car = body == null ? null : body.transform.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
                if (car == null || car.currentSpeed > 0.5f) { return 0f; }
                if (!reverseShown) { reverseShown = true; Messages.Show(ModKeys.HighAcceleration + ".Reverse", "High acceleration: reverse torque x" + (1f + SlopeBoost.HighAccelerationExtra)); }
                return SlopeBoost.HighAccelerationExtra;
            }
            if (!forwardShown) { forwardShown = true; Messages.Show(ModKeys.HighAcceleration, "High acceleration: torque x" + (1f + SlopeBoost.HighAccelerationExtra)); }
            return SlopeBoost.HighAccelerationExtra;
        }

        // Prefix of DragRigidbody.Start: a click on the car pushes it with
        // AddForce(forward * pushPower) (DragRigidbody.Update); with High acceleration the force is
        // as many times stronger as the torque.
        public static void PushPower(DragRigidbody hands)
        {
            if (high == null) { high = Settings.On(ModKeys.HighAcceleration); }
            if (!high.Value || (object)hands == null) { return; }
            hands.pushPower *= 1f + SlopeBoost.HighAccelerationExtra;
            if (Messages.Enabled) { Settings.Log("High acceleration: push force " + hands.pushPower); }
        }

        // The share added to the game's torque of this step, 0 when no assistance applies.
        static float Share(WheelScriptPC wheel, WheelCollider collider, float baseTorque, float slope)
        {
            if (!wheel.isBeingDriven || wheel.isBeingPushed || baseTorque <= 0f || slope < SlopeBoost.DeadZone) { return 0f; }
            Rigidbody body = collider.attachedRigidbody;
            CarControleScript car = body == null ? null : body.transform.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
            float speed = car == null ? SlopeBoost.MinSpeed : car.currentSpeed;
            float share = SlopeBoost.Extra(on.Value, minSpeed.Value, speed, slope);
            if (share <= 0f) { return 0f; }
            string text = "uphill " + Mathf.RoundToInt(slope * 100f) + " %, torque +" + Mathf.RoundToInt(share * 100f) + " % at " + Mathf.RoundToInt(speed) + " km/h";
            if (minSpeed.Value && speed < SlopeBoost.MinSpeed) { Messages.Show(ModKeys.MinUphillSpeed, "Minimum uphill speed: " + text); }
            else { Messages.Show(ModKeys.SlopeAssist, "Less slope braking: " + text); }
            return share;
        }
    }

    // Odometer mods (opt-in, made for the odometer as the project rules require).
    // Odometer fix: the game sums the driven distance in the float CarControleScript.totalDistance;
    // above about 8.4 million units (262,144 on the odometer) per-frame steps below half a unit are
    // lost, above 16.8 million (524,288) steps below one unit, so the odometer stops. The sum is
    // kept in a double here; the game's float only receives it (for display and the save).
    // Map km: the odometer shows units / 32 (about 31 per 1000-unit segment), the map 70 per segment;
    // with the mod the divisor is MapDivisor, so a route adds about its map km.
    public static class Odometer
    {
        // From a measurement: a 210 km route added about 120 km, so 32 / 1.75.
        public const float MapDivisor = 22f;
        static bool? fix;
        static bool? map;
        static double exact;
        static float lastWritten = float.NaN;

        // Replaces "totalDistance + step" in CarControleScript.CalculateOdometer.
        public static float Add(float total, float step)
        {
            if (fix == null) { fix = Settings.On(ModKeys.OdometerFix); }
            if (!fix.Value) { return total + step; }
            return Accumulate(total, step);
        }

        // The double sum; a total the mod did not write (loading, a new game) starts it anew.
        public static float Accumulate(float total, float step)
        {
            if (total != lastWritten) { exact = total; }
            exact += step;
            lastWritten = (float)exact;
            return lastWritten;
        }

        // The constant 32 (units per odometer km) in CarLogic.UpdateOdometer / SetOdometerUp and in
        // the "+ 32" update checks of CarControleScript.
        public static float Divisor(float divisor)
        {
            if (map == null) { map = Settings.On(ModKeys.OdometerMapKm); }
            return map.Value ? MapDivisor : divisor;
        }
    }
}
