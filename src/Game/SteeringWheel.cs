using UnityEngine;

namespace NorasJalopyMods
{
    // Entering driving mode the way a click on the steering wheel does (WheelLogic.Trigger ->
    // CarLogic.DrivingGo), shared by Automatic ignition and Drive on after border control.
    internal static class SteeringWheel
    {
        // The steering wheel of the car the ignition belongs to (IgnitionLogic.steeringWheel).
        internal static WheelLogic Of(IgnitionLogic ignition)
        {
            GameObject wheel = ignition == null ? null : ignition.steeringWheel;
            return wheel == null ? null : wheel.GetComponent(typeof(WheelLogic)) as WheelLogic;
        }

        internal static WheelLogic Of(CarLogic car)
        {
            var ignition = car == null || car.ignition == null ? null : car.ignition.GetComponent(typeof(IgnitionLogic)) as IgnitionLogic;
            return Of(ignition);
        }

        // Why the wheel's click would not enter driving mode now, or null when it would. The
        // click's own branches (WheelLogic.Trigger): at the border (Director.isSatAtBorder) and
        // with preventHandBrake or the engine off it only plays the error sound; outside the
        // driver's seat it pushes the car instead; with the handbrake lever not at 0 (applied, the
        // position DrivingStop's ApplyHandBrake sets a frame later) it calls DrivingStop. While
        // driving the lever is at 1, so a click would stop the car: "already driving" comes first.
        internal static string Blocked(WheelLogic wheel, CarLogic car)
        {
            if (wheel == null || car == null) { return "no steering wheel"; }
            var player = car.player == null ? null : car.player.GetComponent(typeof(RigidbodyController)) as RigidbodyController;
            if (player != null && player.driving) { return "already driving"; }
            if (wheel.director == null) { wheel.director = GameObject.FindWithTag("Director"); }
            var director = wheel.director == null ? null : wheel.director.GetComponent(typeof(Director)) as Director;
            if (director != null && director.isSatAtBorder) { return "border"; }
            var seat = wheel.seatObj == null ? null : wheel.seatObj.GetComponent(typeof(SeatLogic)) as SeatLogic;
            if (seat == null || !seat.isSat) { return "not in the driver's seat"; }
            if (car.preventHandBrake) { return "handbrake blocked"; }
            if (!car.engineOn) { return "engine off"; }
            var handbrake = wheel.handBrake == null ? null : wheel.handBrake.GetComponent(typeof(HandbrakeLogic)) as HandbrakeLogic;
            if (handbrake == null || handbrake.currentPos != 0) { return "handbrake lever busy"; }
            return null;
        }

        // The click itself: the wheel's "Trigger" message, so the game does all of DrivingGo (lever
        // animation and sound, camera, exit sign, uncle, car jack) and the DrivingGo prefixes of the
        // mods run.
        internal static void Click(WheelLogic wheel)
        {
            wheel.gameObject.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
        }
    }
}
