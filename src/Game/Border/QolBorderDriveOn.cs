using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Drive on after border control (hook BorderUpdate). docs/border-and-money.md.
    public static class QolBorderDriveOn
    {
        static bool? driveOn;

        internal static bool DriveOn
        {
            get
            {
                if (driveOn == null) { driveOn = Settings.On(ModKeys.BorderDriveOn); }
                return driveOn.Value;
            }
        }

        // Drive on after border control. The border hands the car back only in OpenGate's main
        // branch (with a route chosen): it clears Director.isSatAtBorder, lifts the border state
        // (BorderControlStateOff: driver's door, preventIgnition), starts the gate's 5 s tween, and
        // sets borderCrossed, which nothing else sets or clears. So a border whose borderCrossed
        // turns true has just let the car pass, whoever opened the gate (NoSearch's tween, the
        // route check in Update, Automatic route selection). The car arrived in BorderControlState,
        // which ran DrivingStop (handbrake applied); the engine keeps running, since preventIgnition
        // blocks the key until the release.
        const float DriveOnWindow = 3f;
        static readonly Dictionary<int, bool> crossed = new Dictionary<int, bool>();
        internal static BorderLogic releasedBorder;
        static float releasedUntil;
        static string lastBlocked;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void WatchRelease(BorderLogic border)
        {
            int id = border.GetInstanceID();
            bool now = border.borderCrossed;
            bool before;
            bool known = crossed.TryGetValue(id, out before);
            crossed[id] = now;
            if (known && now && !before)
            {
                releasedBorder = border;
                releasedUntil = Time.time + DriveOnWindow;
                lastBlocked = null;
                DriveOnShow("Release", "border released the car");
            }
            if ((object)releasedBorder != (object)border) { return; }

            GameObject carObject = border.carLogic != null ? border.carLogic : Scene.CarObject();
            var car = Scene.LogicOf(carObject);
            WheelLogic wheel = SteeringWheel.Of(car);
            string blocked = SteeringWheel.Blocked(wheel, car);
            if (blocked == null)
            {
                if (QolExtraButtons.GamePaused()) { return; }
                releasedBorder = null;
                DriveOnShow("Drive", "driving mode entered");
                SteeringWheel.Click(wheel);
                return;
            }
            // Seat and engine are the player's choice: nothing is done for them. The other reasons
            // (the handbrake lever still moving and the like) may clear within a few seconds.
            bool final = blocked == "already driving" || blocked == "not in the driver's seat" || blocked == "engine off" || blocked == "no steering wheel";
            if (final || Time.time > releasedUntil)
            {
                releasedBorder = null;
                DriveOnShow("NoDrive", "driving mode not entered (" + blocked + ")");
                return;
            }
            if (Messages.Enabled && blocked != lastBlocked) { lastBlocked = blocked; Settings.Log("Drive on after border control: waiting (" + blocked + ")"); }
        }

        static void DriveOnShow(string key, string text)
        {
            Messages.Log(ModKeys.BorderDriveOn + "." + key, "Drive on after border control: " + text);
        }
    }
}
