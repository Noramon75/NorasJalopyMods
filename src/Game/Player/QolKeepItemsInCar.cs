using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Items stay in hand when getting into the car (docs/game/player.md). SeatLogic.Trigger, the click on the
    // driver's seat, starts the coroutine "DropAllItems" of the player's DragRigidbody by name; the
    // call is replaced by this hook. With the mod on the coroutine is not started, so the held
    // items stay in the hands. DropAllItems does nothing but drop them; the
    // bed and the magazine (MagazineLogic) start it too and are not touched.
    public static class QolKeepItemsInCar
    {
        static readonly ModSwitch enabled = new ModSwitch(ModKeys.KeepItemsInCar);

        // Same stack as MonoBehaviour.StartCoroutine(string): the discarded result is null.
        public static Coroutine Start(MonoBehaviour behaviour, string method)
        {
            if (enabled.On) { Log(Level.Info, "Items stay in hand when getting into the car: the held items stay in the hands"); return null; }
            return behaviour.StartCoroutine(method);
        }
    }
}
