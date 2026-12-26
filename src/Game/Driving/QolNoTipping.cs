using UnityEngine;

namespace NorasJalopyMods
{
    // Car never tips over (docs/game/driving.md#car-never-tips-over): the firm variant of Tipping reduced in fast bends,
    // run by the same component on the car's rigidbody (QolLessTipping). Beyond the roll limit it
    // takes out every roll speed further outward in each physics step, so the roll cannot grow,
    // and pulls the car back towards the limit like Less tipping, without its cap.
    public static class QolNoTipping
    {
        internal static readonly ModSwitch On = new ModSwitch(ModKeys.NoTipping);

        // Called by QolLessTipping.FixedUpdate with the roll (degrees) and its rate (rad/s) about the
        // car's long axis; true when it acted.
        internal static bool Hold(Rigidbody body, Vector3 forward, float roll, float rate, float limit)
        {
            float outward = QolNoTippingRules.OutwardRate(roll, rate, limit);
            if (outward != 0f) { body.angularVelocity -= forward * outward; }
            float a = QolLessTippingRules.Correction(roll, rate - outward, limit, QolLessTippingRules.Stiffness, 0f, QolNoTippingRules.MaxAcceleration);
            if (a != 0f) { body.AddTorque(forward * a, ForceMode.Acceleration); }
            return outward != 0f || a != 0f;
        }
    }
}
