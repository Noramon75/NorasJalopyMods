using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Handbrake does not tip the car (docs/game/driving.md#handbrake-does-not-tip-the-car): a component on the car's
    // rigidbody (FrameHolder, as for Tipping reduced in fast bends) that holds the car level with the
    // road for a moment after driving mode ends at speed (QolNoHandbrakeStoppieRules).
    //
    // Leaving driving mode (CarLogic.DrivingStop: the handbrake lever, or the engine stopped while
    // driving) sets an infinite brake torque on all four wheels (WheelScriptPC.HandBrakeOn) at any
    // speed. The wheels lock at once and the car loses almost all its speed within about 0.1 s; the
    // body then pitches forward on its front wheels, the rear wheels leave the ground, and the
    // faster the car was, the further it goes (about 5 degrees from 60 km/h, 13 from 115 km/h), up
    // to going over. The stop itself is left as it is; only the pitch about the car's right axis is
    // held back, so the stopping distance stays the game's.
    //
    // The road is the mean ground normal of the wheels that touch it (WheelCollider.GetGroundHit), so
    // a slope is not taken for pitch. Without ground contact nothing is done.
    public class QolNoHandbrakeStoppie : MonoBehaviour
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.NoHandbrakeStoppie);

        // Public for live tuning in the debug console (obj set FrameHolder QolNoHandbrakeStoppie stoppieLimit 0).
        public float stoppieMinSpeed = QolNoHandbrakeStoppieRules.MinSpeed;
        public float stoppieHoldTime = QolNoHandbrakeStoppieRules.HoldTime;
        public float stoppieLimit = QolNoHandbrakeStoppieRules.Limit;
        public float stoppieReturn = QolNoHandbrakeStoppieRules.Return;

        Rigidbody body;
        CarLogic car;
        WheelCollider[] wheels;
        bool wasDriving;
        float holdUntil = -1f;
        float largest;
        bool reported;

        // Always attached, so that switching the mod in the running game takes effect at once.
        public static void Attach()
        {
            GameObject carObject = Scene.CarObject();
            if (carObject == null) { Log(Level.Warn, "no handbrake stoppie: no car found"); return; }
            Rigidbody rb = Scene.Body(carObject.transform);
            if (rb == null) { Log(Level.Warn, "no handbrake stoppie: no rigidbody on the car"); return; }
            if (rb.GetComponent(typeof(QolNoHandbrakeStoppie)) != null) { return; }
            QolNoHandbrakeStoppie c = rb.gameObject.AddComponent(typeof(QolNoHandbrakeStoppie)) as QolNoHandbrakeStoppie;
            c.body = rb;
            c.car = Scene.LogicOf(carObject);
        }

        void FixedUpdate()
        {
            if (body == null || car == null) { return; }
            bool driving = car.isDriving;
            bool starts = QolNoHandbrakeStoppieRules.StartsHold(wasDriving, driving, body.velocity.magnitude * 3.6f, stoppieMinSpeed);
            wasDriving = driving;
            if (!on.On) { holdUntil = -1f; return; }
            if (starts)
            {
                holdUntil = Time.time + stoppieHoldTime;
                largest = 0f;
                // Shown once per game start; later stops only in the log at debug level.
                Log(reported ? Level.Debug : Level.Info, "Handbrake does not tip the car: holding the car level after a stop from " + (body.velocity.magnitude * 3.6f).ToString("0") + " km/h");
                reported = true;
            }
            if (holdUntil < 0f) { return; }
            if (driving || Time.time > holdUntil)
            {
                holdUntil = -1f;
                Log(Level.Debug, "Handbrake does not tip the car: hold ended, largest nose-down pitch " + largest.ToString("0.0") + " degrees");
                return;
            }

            if (wheels == null || wheels.Length == 0) { wheels = body.GetComponentsInChildren<WheelCollider>(); }
            Vector3 road = Vector3.zero;
            int grounded = 0;
            WheelHit hit;
            foreach (WheelCollider w in wheels)
            {
                if (w == null || !w.enabled || !w.GetGroundHit(out hit)) { continue; }
                road += hit.normal;
                grounded++;
            }
            if (grounded == 0) { return; }
            road.Normalize();

            // Pitch against the road, positive with the nose down; the rate about the car's right
            // axis is positive while the nose goes down (Unity's left-handed rotation about +x).
            Transform t = body.transform;
            float pitch = Mathf.Asin(Mathf.Clamp(-Vector3.Dot(t.forward, road), -1f, 1f)) * Mathf.Rad2Deg;
            if (pitch > largest) { largest = pitch; }
            Vector3 right = t.right;
            float rate = Vector3.Dot(body.angularVelocity, right);
            float keep = QolNoHandbrakeStoppieRules.HeldRate(pitch, rate, stoppieLimit, stoppieReturn, Time.fixedDeltaTime);
            if (keep != rate) { body.angularVelocity += right * (keep - rate); }
        }
    }
}
