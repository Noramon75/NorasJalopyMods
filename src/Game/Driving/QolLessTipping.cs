using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Tipping reduced in fast bends (docs/game/driving.md#tipping-reduced-in-fast-bends), and Car never tips over with
    // QolNoTipping.Hold: a component on the car's rigidbody (FrameHolder, as for Car does not tilt in mid-air)
    // that holds back the car's roll against
    // the road once it is beyond a few degrees (QolLessTippingRules). It acts only about the car's long
    // axis, so speed, acceleration, and steering stay the game's.
    //
    // The game's wheels make a sliding car tip: their sideways friction curve keeps rising past its
    // extremum (extremum 450 front / 150 rear at slip 5, asymptote 1000 at slip 10, stiffness 1.65),
    // so the faster a car slides sideways, the harder the wheels pull at the road; the springs (9000
    // for a body of 2400) rest on their stops and give no roll of their own. The centre of mass is
    // already low (y -1.52 in the body's space, the wheels' centres at -1.11 with a radius of 0.55),
    // so lowering it further helps little.
    //
    // The road is the mean ground normal of the wheels that touch it (WheelCollider.GetGroundHit), so
    // a banked road or a slope is not taken for roll. Without ground contact nothing is done (the car
    // in the air is Car does not tilt in mid-air's matter); a car on its side has no wheel on the ground and is
    // not turned back up.
    public class QolLessTipping : MonoBehaviour
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.LessTipping);

        // Public for live tuning in the debug console (set FrameHolder rollLimit 6).
        public float rollLimit = QolLessTippingRules.Limit;
        public float rollStiffness = QolLessTippingRules.Stiffness;
        public float rollDamping = QolLessTippingRules.Damping;
        public float rollMaxAcceleration = QolLessTippingRules.MaxAcceleration;

        Rigidbody body;
        WheelCollider[] wheels;
        bool reported;

        // Always attached, so that switching the mod in the running game takes effect at once.
        public static void Attach()
        {
            GameObject carObject = Scene.CarObject();
            if (carObject == null) { Log(Level.Warn, "less tipping: no car found"); return; }
            Rigidbody rb = Scene.Body(carObject.transform);
            if (rb == null) { Log(Level.Warn, "less tipping: no rigidbody on the car"); return; }
            if (rb.GetComponent(typeof(QolLessTipping)) != null) { return; }
            QolLessTipping c = rb.gameObject.AddComponent(typeof(QolLessTipping)) as QolLessTipping;
            c.body = rb;
        }

        void FixedUpdate()
        {
            // The same component runs Car never tips over, the firm variant (QolNoTipping).
            bool firm = QolNoTipping.On.On;
            if (body == null || (!on.On && !firm)) { return; }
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

            // The roll: the angle from the road's up to the car's up about the car's long axis.
            Transform t = body.transform;
            Vector3 forward = t.forward;
            // Both projected on the plane across the long axis.
            Vector3 carUp = t.up - forward * Vector3.Dot(t.up, forward);
            Vector3 roadUp = road - forward * Vector3.Dot(road, forward);
            if (carUp.sqrMagnitude < 1e-6f || roadUp.sqrMagnitude < 1e-6f) { return; }
            float roll = Mathf.Atan2(Vector3.Dot(Vector3.Cross(roadUp, carUp), forward), Vector3.Dot(roadUp, carUp)) * Mathf.Rad2Deg;
            float rate = Vector3.Dot(body.angularVelocity, forward);
            if (firm)
            {
                if (!QolNoTipping.Hold(body, forward, roll, rate, rollLimit)) { return; }
            }
            else
            {
                float a = QolLessTippingRules.Correction(roll, rate, rollLimit, rollStiffness, rollDamping, rollMaxAcceleration);
                if (a == 0f) { return; }
                body.AddTorque(forward * a, ForceMode.Acceleration);
            }
            if (!reported)
            {
                reported = true;
                Log(Level.Info, (firm ? "Car never tips over" : "Less tipping") + ": holding back a roll of " + roll.ToString("0.0") + " degrees");
            }
        }
    }
}
