namespace NorasJalopyMods
{
    // The pure rule of Car can be pushed with the wheels turned, which the tests check without Unity.
    internal static class QolPushTurnedRules
    {
        // The game's torques in WheelScriptPC.TorqueControle: the forward key gives maxTorque times the
        // low-speed multiplier times 1.5, the reverse key twice maxTorque, the pad's or wheel's reverse
        // axis up to three times maxTorque.
        const float ForwardKey = 1.5f;
        const float ReverseKey = 2f;
        const float ReverseMax = 3f;

        // The torque for a wheel of the pushed car: a backward (negative) torque of the game raised by
        // the ratio of the forward key to the reverse key, at most to the forward key's torque.
        // As forwards, only below the speed at which the game's low-speed torque ends. A torque
        // stronger than the game's own is one that was raised before and stays.
        public static float Backward(float torque, float maxTorque, float multiplier, float speed, float changeOver)
        {
            if (torque >= 0f || maxTorque <= 0f || speed <= -changeOver || torque < -ReverseMax * maxTorque) { return torque; }
            float forward = maxTorque * multiplier * ForwardKey;
            float raised = torque * multiplier * ForwardKey / ReverseKey;
            if (raised < -forward) { raised = -forward; }
            return raised < torque ? raised : torque;
        }
    }
}
