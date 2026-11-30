using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Keep items when getting in (docs/game/player.md). SeatLogic.Trigger, the click on the
    // driver's seat, starts the coroutine "DropAllItems" of the player's DragRigidbody by name; the
    // call is replaced by this hook. With the mod on the coroutine is not started, so the held
    // items stay in the hands. DropAllItems does nothing but drop them; the
    // bed and the magazine (MagazineLogic) start it too and are not touched.
    public static class QolKeepItemsInCar
    {
        static bool? enabled;

        // Same stack as MonoBehaviour.StartCoroutine(string): the discarded result is null.
        public static Coroutine Start(MonoBehaviour behaviour, string method)
        {
            if (enabled == null) { enabled = Settings.On(ModKeys.KeepItemsInCar); }
            if (enabled.Value) { Log(Level.Info, "Keep items when getting in: the held items stay in the hands"); return null; }
            return behaviour.StartCoroutine(method);
        }
    }
}
