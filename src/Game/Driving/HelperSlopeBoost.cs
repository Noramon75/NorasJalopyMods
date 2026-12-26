using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // The torque mechanism of Slopes brake less, Uphill speed kept at about 30 km/h, and Acceleration boosted: the
    // game drives the car with a constant motor torque per driven wheel
    // (WheelScriptPC.TorqueControle, no gearbox); after the game set it, it is raised by the share
    // of the mods that are on (HelperSlopeBoostRules).
    public static class HelperSlopeBoost
    {
        // Per wheel (instance id): the torque this mod wrote last step, the game's torque it was
        // based on, and the smoothed slope. TorqueControle does not set the torque in every step
        // (handbrake on, nobody driving, standing still at the speed limit checks), so the collider
        // keeps the old value; adding to that again every step would make the torque grow without limit,
        // and the car would shoot off when the handbrake is released.
        struct Wheel { public float Torque; public float Base; public float Slope; }
        static readonly Dictionary<int, Wheel> wheels = new Dictionary<int, Wheel>();

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Apply(WheelScriptPC wheel)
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
            float slope = HelperSlopeBoostRules.Smooth(known ? last.Slope : 0f, grounded ? hit.forwardDir.y : 0f, Time.fixedDeltaTime);
            // Unchanged since this mod wrote it: the game did not set a new torque in this step.
            bool stale = known && current == last.Torque;
            float baseTorque = stale ? last.Base : current;
            // Acceleration boosted applies to every fresh torque of the game, also while a wheel is
            // briefly off the ground (rolling off down a slope dropped it before); the uphill share
            // needs the ground's slope.
            float share = stale ? 0f : (grounded ? Share(wheel, collider, baseTorque, slope) : 0f) + CheatHighAcceleration.High(wheel, baseTorque);
            float torque = baseTorque * (1f + share);
            if (torque != current) { collider.motorTorque = torque; }
            wheels[id] = new Wheel { Torque = torque, Base = baseTorque, Slope = slope };
        }

        // The share added to the game's torque of this step, 0 when no assistance applies.
        static float Share(WheelScriptPC wheel, WheelCollider collider, float baseTorque, float slope)
        {
            if (!wheel.isBeingDriven || wheel.isBeingPushed || baseTorque <= 0f || slope < HelperSlopeBoostRules.DeadZone) { return 0f; }
            Rigidbody body = collider.attachedRigidbody;
            CarControleScript car = body == null ? null : body.transform.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
            float speed = car == null ? HelperSlopeBoostRules.MinSpeed : car.currentSpeed;
            float share = HelperSlopeBoostRules.Extra(QolSlopeAssist.on.On, QolMinUphillSpeed.minSpeed.On, speed, slope);
            if (share <= 0f) { return 0f; }
            string text = "uphill " + Mathf.RoundToInt(slope * 100f) + " %, torque +" + Mathf.RoundToInt(share * 100f) + " % at " + Mathf.RoundToInt(speed) + " km/h";
            if (QolMinUphillSpeed.minSpeed.On && speed < HelperSlopeBoostRules.MinSpeed) { Log(Level.Trace, "Uphill speed kept at about 30 km/h: " + text); }
            else { Log(Level.Trace, "Slopes brake less: " + text); }
            return share;
        }
    }
}
