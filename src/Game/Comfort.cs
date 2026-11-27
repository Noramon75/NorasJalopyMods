using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // Quality of life mods: repaired parts gain value, the alarm clock at home stays silent, the
    // bundle on the back seat is hidden.
    public static class Comfort
    {
        static bool? partValue;
        static bool? silentAlarm;
        static bool? backSeat;
        static bool? mirror;
        const string WingMirror = "WingMirror";
        static readonly HashSet<int> cars = new HashSet<int>();

        // Replaces part.ReEnableFunctionality() after a repair with the repair kit or the tool rack.
        // The game sets the sell value from the condition (ObjectPickup.SetPriceTag) but not after
        // these repairs, so a repaired part kept its old value.
        public static void Repaired(EngineComponent part)
        {
            part.ReEnableFunctionality();
            if (partValue == null) { partValue = Settings.On(ModKeys.RepairedPartsValue); }
            if (!partValue.Value) { return; }
            ObjectPickup pickup = part.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (pickup == null) { return; }
            pickup.SetPriceTag();
            Messages.Show(ModKeys.RepairedPartsValue, "Repaired parts gain value: new sell value " + pickup.sellValue);
        }

        // Replaces clock.AlarmGo() in AlarmClock.Start (the clock at home rings when the game starts).
        // Nothing is saved, so the game's own state stays as it is.
        public static void Alarm(AlarmClock clock)
        {
            if (silentAlarm == null) { silentAlarm = Settings.On(ModKeys.SilentAlarmClock); }
            if (!silentAlarm.Value) { clock.AlarmGo(); return; }
            Messages.Show(ModKeys.SilentAlarmClock, "Silent alarm clock: the alarm did not ring");
        }

        // Start of MirrorLogic.Start. MirrorLogic moves every clickable flap of the car: the wing
        // mirror ("WingMirror"), the rear-view mirror, and both sun visors ("Mirror L/R Sunguard",
        // user's in-game log 2026-11-27). A click toggles between two positions (currentPos 0 and 1,
        // rotations positionRotation[0] and [1]); after loading each is in position 0. With the
        // mod only the wing mirror starts in position 1.
        public static void Mirror(MirrorLogic m)
        {
            if (mirror == null) { mirror = Settings.On(ModKeys.MirrorPosition); }
            if (!mirror.Value || m.currentPos != 0 || m.positionRotation == null || m.positionRotation.Length < 2) { return; }
            Transform t = m.transform.parent;
            if (t == null || t.name.IndexOf(WingMirror, System.StringComparison.Ordinal) < 0) { return; }
            t.localRotation = Quaternion.Euler(m.positionRotation[1]);
            m.currentPos = 1;
            Messages.Show(ModKeys.MirrorPosition + "." + t.name, "Mirror " + t.name + " set to its second position");
        }

        // Start of CarLogic.Update: hides the bundle on the back seat (GameObject "backseatJunk",
        // a mesh without collider or script) once per car.
        public static void Tick(CarLogic car)
        {
            if (backSeat == null) { backSeat = Settings.On(ModKeys.RemoveBackSeatBundle); }
            if (!backSeat.Value || !cars.Add(car.GetInstanceID())) { return; }
            GameObject junk = GameObject.Find("backseatJunk");
            if (junk == null) { return; }
            junk.SetActive(false);
            Messages.Show(ModKeys.RemoveBackSeatBundle, "Back seat bundle removed");
        }
    }
}
