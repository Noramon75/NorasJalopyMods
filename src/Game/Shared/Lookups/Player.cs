using UnityEngine;

namespace NorasJalopyMods
{
    // The player's controller and seat checks that several mods share. The controller is cached
    // in the caller's own field (a missing one is searched again on every call): some callers
    // read their field elsewhere without searching, so one shared cache could change what they see.
    internal static class Player
    {
        internal static RigidbodyController Controller(ref RigidbodyController cache)
        {
            if (cache == null) { cache = Object.FindObjectOfType(typeof(RigidbodyController)) as RigidbodyController; }
            return cache;
        }

        // The SeatLogic of a seat object (the controller's seatObj, or the driver's seat of a
        // control such as IgnitionLogic.seatObj).
        internal static SeatLogic Seat(GameObject seatObj)
        {
            return seatObj == null ? null : seatObj.GetComponent(typeof(SeatLogic)) as SeatLogic;
        }

        // Someone sits in the seat (SeatLogic.isSat).
        internal static bool IsSat(GameObject seatObj)
        {
            SeatLogic seat = Seat(seatObj);
            return seat != null && seat.isSat;
        }
    }
}
