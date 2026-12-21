using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Back seat bundle hidden.
    public static class GfxRemoveBackSeatBundle
    {
        static readonly ModSwitch backSeat = new ModSwitch(ModKeys.RemoveBackSeatBundle);
        static readonly HashSet<int> cars = new HashSet<int>();

        // Start of CarLogic.Update: hides the bundle on the back seat (GameObject "backseatJunk",
        // a mesh without collider or script) once per car.
        public static void Tick(CarLogic car)
        {
            if (!backSeat.On || !cars.Add(car.GetInstanceID())) { return; }
            GameObject junk = GameObject.Find("backseatJunk");
            if (junk == null) { return; }
            junk.SetActive(false);
            Log(Level.Info, "Back seat bundle removed");
        }
    }
}
