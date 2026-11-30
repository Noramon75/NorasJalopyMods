using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace NorasJalopyMods
{
    // The mod "???" (Graphics & Sound > Sounds; key MotelNeighbours): behind some of the other
    // guests' motel room doors the guests are busy: a knock there is answered by the bed squeaking
    // three times, and nobody comes to the door. Like the guest types of MotelLogic.SetGuests
    // (shady, angry, silent), it is fixed per door: each door is rolled once, at its first knock.
    // A prefix in doorKnocking.Trigger decides before the game's knock.
    //
    // doorKnocking.Trigger knocks when the door is locked and closed (an unlocked or open door is
    // opened or closed instead) and its private knockTimerRestrict is off; it then plays knockAudio,
    // starts the restriction, and lets the guest answer by personalityType (1 shady: money once,
    // 2 angry; MotelLogic.SetGuests). On a busy door, personalityType is 0 for each knock,
    // so nobody answers, and the squeak follows. The squeak is CarPerformance.shakeSFX
    // ("178847__j1987__squeeks", the car's springy squeak when its load changes).
    public static class GfxMotelNeighbours
    {
        // A door is busy with a chance of 1 in Chance.
        public const int Chance = 20;

        static bool? on;
        // Per door (instance id): busy or not. A loaded game or another town's motel has new door
        // objects, so their doors are rolled anew, as the game rolls the guest types after a load.
        static readonly Dictionary<int, bool> busy = new Dictionary<int, bool>();
        static readonly FieldInfo KnockRestrict = typeof(doorKnocking).GetField("knockTimerRestrict", BindingFlags.NonPublic | BindingFlags.Instance);

        public static void BeforeKnock(doorKnocking door)
        {
            if (on == null) { on = Settings.On(ModKeys.MotelNeighbours); }
            if (!on.Value || (object)door == null) { return; }
            try { Decide(door); }
            catch (System.Exception e) { Settings.Log("motel neighbours: " + e.Message); }
        }

        static void Decide(doorKnocking door)
        {
            if (!WillKnock(door) || OwnRoom(door)) { return; }
            if (!Busy(door)) { return; }
            AudioClip squeak = Squeak();
            if (squeak == null) { Settings.Log("motel neighbours: no squeak sound found"); return; }
            Squeaking runner = door.gameObject.AddComponent(typeof(Squeaking)) as Squeaking;
            if (runner == null) { return; }
            runner.Begin(door, squeak);
            Messages.Log(ModKeys.MotelNeighbours, "???: did you hear that?");
        }

        static bool Busy(doorKnocking door)
        {
            int id = door.GetInstanceID();
            bool result;
            if (!busy.TryGetValue(id, out result))
            {
                result = Random.Range(0, Chance) == 0;
                busy[id] = result;
                if (Messages.Enabled) { Settings.Log("motel neighbours: " + door.name + " rolled " + (result ? "busy" : "not busy")); }
            }
            return result;
        }

        // The game's own test for a knock (doorKnocking.Trigger).
        static bool WillKnock(doorKnocking door)
        {
            if (door.doorHandle != null)
            {
                EnvironmentDoors handle = door.doorHandle.GetComponent(typeof(EnvironmentDoors)) as EnvironmentDoors;
                if (handle != null && (!handle.isLocked || handle.open)) { return false; }
            }
            object restrict = KnockRestrict == null ? null : KnockRestrict.GetValue(door);
            return !(restrict is bool && (bool)restrict);
        }

        // The door of the player's room (MotelLogic.roomNumber, chosen when the motel starts, so it
        // is known before check-in as well); its doorKnocking sits two levels above roomDoors[i].
        static bool OwnRoom(doorKnocking door)
        {
            MotelLogic motel = Object.FindObjectOfType(typeof(MotelLogic)) as MotelLogic;
            if (motel == null || motel.roomDoors == null || motel.roomNumber < 0 || motel.roomNumber >= motel.roomDoors.Length) { return false; }
            GameObject own = motel.roomDoors[motel.roomNumber];
            Transform holder = own == null || own.transform.parent == null ? null : own.transform.parent.parent;
            return holder != null && holder == door.transform;
        }

        static AudioClip Squeak()
        {
            CarPerformance car = Object.FindObjectOfType(typeof(CarPerformance)) as CarPerformance;
            return car == null ? null : car.shakeSFX;
        }
    }

    // On the knocked door for one squeak: gives the guest back their answer after this knock and
    // plays the squeak three times once the knock has sounded.
    public class Squeaking : MonoBehaviour
    {
        // The knock sound (door-knock) lasts 1.0 s; the squeak starts just before it ends.
        const float AfterKnock = 0.9f;
        const float Volume = 0.6f;

        doorKnocking door;
        AudioClip clip;
        int personality;

        public void Begin(doorKnocking knocked, AudioClip squeak)
        {
            door = knocked;
            clip = squeak;
            personality = knocked.personalityType;
            knocked.personalityType = 0;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            // The game's Trigger runs right after the prefix, in the same frame.
            yield return null;
            if (door != null) { door.personalityType = personality; }
            yield return new WaitForSeconds(AfterKnock);
            AudioSource source = GetComponent(typeof(AudioSource)) as AudioSource;
            for (int i = 0; i < 3 && source != null && clip != null; i++)
            {
                source.PlayOneShot(clip, Volume);
                yield return new WaitForSeconds(Mathf.Max(0.3f, clip.length * 0.8f));
            }
            Destroy(this);
        }
    }
}
