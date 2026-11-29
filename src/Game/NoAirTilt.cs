using UnityEngine;

namespace NorasJalopyMods
{
    // No tilt in mid-air (cheat): while none of the player's car's wheels touches the ground, the
    // car cannot pitch or roll. Each physics step the rigidbody keeps only the turning about the
    // world's vertical axis (yaw), so the car keeps the tilt it had when it left the ground (it is
    // not turned level) and flies without tumbling. On the ground nothing changes.
    //
    // The car's rigidbody sits on an ancestor of the CarLogic object (FrameHolder, which carries
    // CarControleScript); its own up axis is the car's up (FrameHolder is only turned about the
    // vertical in the scene), unlike Frame below it. The wheels are WheelColliders below it
    // (Wheel_Colliders); WheelCollider.isGrounded tells the ground contact.
    public class NoAirTilt : MonoBehaviour
    {
        // Physics steps without any ground contact before the cheat acts, so that a bump or a
        // wheel briefly off the ground does not stop the car from tilting.
        const int AirSteps = 3;

        Rigidbody body;
        WheelCollider[] wheels;
        int airborne;
        bool reported;

        public static void Attach()
        {
            if (!Settings.On(ModKeys.NoAirTilt)) { return; }
            GameObject carObject = GameObject.FindWithTag("CarLogic");
            if (carObject == null) { Settings.Log("no tilt in mid-air: no car found"); return; }
            Rigidbody rb = null;
            for (Transform t = carObject.transform; t != null && rb == null; t = t.parent) { rb = t.GetComponent(typeof(Rigidbody)) as Rigidbody; }
            if (rb == null) { Settings.Log("no tilt in mid-air: no rigidbody on the car"); return; }
            if (rb.GetComponent(typeof(NoAirTilt)) != null) { return; }
            NoAirTilt c = rb.gameObject.AddComponent(typeof(NoAirTilt)) as NoAirTilt;
            c.body = rb;
        }

        void FixedUpdate()
        {
            if (body == null) { return; }
            if (wheels == null || wheels.Length == 0) { wheels = body.GetComponentsInChildren<WheelCollider>(); }
            bool grounded = false;
            foreach (WheelCollider w in wheels)
            {
                if (w != null && w.enabled && w.isGrounded) { grounded = true; break; }
            }
            if (grounded || wheels.Length == 0) { airborne = 0; return; }
            if (++airborne < AirSteps) { return; }

            // Keep only the turning about the vertical; the tilt of the take-off stays as it is.
            body.angularVelocity = Vector3.Project(body.angularVelocity, Vector3.up);
            if (!reported)
            {
                reported = true;
                Messages.Show(ModKeys.NoAirTilt, "No tilt in mid-air: the car keeps its tilt in the air");
            }
        }
    }
}
