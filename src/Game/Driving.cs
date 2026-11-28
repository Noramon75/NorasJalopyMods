using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Less slope braking (a driving mod, opt-in): the game drives the car with a constant motor
    // torque per driven wheel (WheelScriptPC.TorqueControle, no gearbox), so even small inclines eat
    // most of it. After the game set the torque, uphill and with throttle only, the slope force is
    // partly added back. On the flat nothing changes, and above the game's speed limit the game sets
    // no positive torque, so the top speed stays as it is.
    public static class SlopeAssist
    {
        // Share of the slope force added back (1 would cancel it) and the steepest slope counted (sin).
        public const float Share = 0.7f;
        public const float MaxSlope = 0.35f;
        // Minimum uphill speed (its own switch): below this speedometer value the slope force is
        // added back completely, so the car keeps accelerating uphill as on the flat (user,
        // 2026-11-28: about 20 km/h with Less slope braking alone, 30 wanted).
        public const float MinSpeed = 30f;
        public const float FullMaxSlope = 0.6f;
        static bool? on;
        static bool? minSpeed;
        static readonly Dictionary<int, int> driven = new Dictionary<int, int>();

        // Extra torque per driven wheel for the car's mass, the slope (sin of the pitch, uphill > 0),
        // the wheel radius, and the number of driven wheels.
        public static float ExtraTorque(float mass, float slope, float radius, int drivenWheels)
        {
            return ExtraTorque(mass, slope, radius, drivenWheels, Share, MaxSlope);
        }

        public static float ExtraTorque(float mass, float slope, float radius, int drivenWheels, float share, float maxSlope)
        {
            if (slope <= 0f || drivenWheels <= 0) { return 0f; }
            if (slope > maxSlope) { slope = maxSlope; }
            return share * mass * 9.81f * slope * radius / drivenWheels;
        }

        // Share and slope limit for the current speed: full below MinSpeed when that mod is on,
        // otherwise Less slope braking's values, or none (share 0) when neither applies.
        public static void Strength(bool assist, bool minimum, float speed, out float share, out float maxSlope)
        {
            if (minimum && speed < MinSpeed) { share = 1f; maxSlope = FullMaxSlope; }
            else if (assist) { share = Share; maxSlope = MaxSlope; }
            else { share = 0f; maxSlope = 0f; }
        }

        // Right after WheelScriptPC.TorqueControle() in WheelScriptPC.FixedUpdate.
        public static void After(WheelScriptPC wheel)
        {
            if (on == null) { on = Settings.On(ModKeys.SlopeAssist); }
            if (minSpeed == null) { minSpeed = Settings.On(ModKeys.MinUphillSpeed); }
            if ((!on.Value && !minSpeed.Value) || (object)wheel == null) { return; }
            Apply(wheel);
        }

        // Per wheel (instance id): the torque this mod wrote last step and the game's torque it was
        // based on. TorqueControle does not set the torque in every step (handbrake on, nobody
        // driving, standing still at the speed limit checks), so the collider keeps the old value;
        // adding to that again every step made the torque grow without limit, and the car shot
        // off when the handbrake was released (user, test 6, 2026-11-28: 0 to 120 km/h in 2 s).
        struct Written { public float Torque; public float Base; }
        static readonly Dictionary<int, Written> written = new Dictionary<int, Written>();

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Apply(WheelScriptPC wheel)
        {
            WheelCollider collider = wheel.GetComponent(typeof(WheelCollider)) as WheelCollider;
            if (collider == null) { return; }
            int id = wheel.GetInstanceID();
            float current = collider.motorTorque;
            Written last;
            bool known = written.TryGetValue(id, out last);
            // Unchanged since this mod wrote it: the game did not set a new torque in this step.
            bool stale = known && current == last.Torque;
            float baseTorque = stale ? last.Base : current;
            float extra = stale ? 0f : Extra(wheel, collider, baseTorque);
            float torque = baseTorque + extra;
            if (torque != current) { collider.motorTorque = torque; }
            written[id] = new Written { Torque = torque, Base = baseTorque };
        }

        // The extra torque for the game's torque of this step, 0 when no assistance applies.
        static float Extra(WheelScriptPC wheel, WheelCollider collider, float baseTorque)
        {
            if (!wheel.isBeingDriven || wheel.isBeingPushed || baseTorque <= 0f) { return 0f; }
            WheelHit hit;
            if (!collider.GetGroundHit(out hit)) { return 0f; }
            Rigidbody body = collider.attachedRigidbody;
            if (body == null) { return 0f; }
            // The direction the wheel rolls along the ground; positive torque pushes that way, so its
            // height component is the slope in the driving direction. The car body's own forward
            // axis points sideways (third-person finding, 2026-11-28).
            float slope = hit.forwardDir.y;
            if (slope <= 0.01f) { return 0f; }
            CarControleScript car = body.transform.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
            float speed = car == null ? MinSpeed : car.currentSpeed;
            float share, maxSlope;
            Strength(on.Value, minSpeed.Value, speed, out share, out maxSlope);
            float extra = ExtraTorque(body.mass, slope, collider.radius, DrivenWheels(body.transform), share, maxSlope);
            if (extra <= 0f) { return 0f; }
            if (share >= 1f) { Messages.Show(ModKeys.MinUphillSpeed, "Minimum uphill speed: uphill " + Mathf.RoundToInt(slope * 100f) + " % at " + speed + " km/h"); }
            else { Messages.Show(ModKeys.SlopeAssist, "Less slope braking: uphill " + Mathf.RoundToInt(slope * 100f) + " %"); }
            return extra;
        }

        static int DrivenWheels(Transform car)
        {
            int id = car.GetInstanceID();
            int n;
            if (driven.TryGetValue(id, out n)) { return n; }
            n = 0;
            foreach (Component c in car.GetComponentsInChildren(typeof(WheelScriptPC)))
            {
                WheelScriptPC w = (WheelScriptPC)c;
                if (w.typeOfWheel == wheelType.Motor || w.typeOfWheel == wheelType.SteerAndMotor) { n++; }
            }
            driven[id] = n;
            return n;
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
        // From the user's measurement (2026-11-28): a 210 km route added about 120 km, so 32 / 1.75.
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
