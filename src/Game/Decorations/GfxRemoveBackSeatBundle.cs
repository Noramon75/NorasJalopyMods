using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Hide back seat bundle.
    public static class GfxRemoveBackSeatBundle
    {
        static bool? backSeat;
        static readonly HashSet<int> cars = new HashSet<int>();

        // Start of CarLogic.Update: hides the bundle on the back seat (GameObject "backseatJunk",
        // a mesh without collider or script) once per car.
        public static void Tick(CarLogic car)
        {
            if (backSeat == null) { backSeat = Settings.On(ModKeys.RemoveBackSeatBundle); }
            if (!backSeat.Value || !cars.Add(car.GetInstanceID())) { return; }
            GameObject junk = GameObject.Find("backseatJunk");
            if (junk == null) { return; }
            junk.SetActive(false);
            Log(Level.Info, "Back seat bundle removed");
        }
    }
}
