using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Unpaid jack unusable (key HardUnpaidJack), a part of Hard+ (docs/game/items.md). The game
    // lets a jack from a shop's shelf or basket lift the car before it is paid for; the player's
    // click on the jack's handle reaches CarJack.JackUp through CarJackRelay.Trigger, and neither
    // looks at ObjectPickup.isPurchased. The prefix on JackUp returns an empty coroutine for an
    // unpaid jack: the jack stays down, the car stays on its wheels.
    public static class BigHardUnpaidJack
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.HardUnpaidJack);

        // Prefix of CarJack.JackUp (a coroutine starter): null runs the original, an empty
        // enumerator refuses.
        public static System.Collections.IEnumerator Refuse(UnityEngine.MonoBehaviour jack)
        {
            var refused = HelperUnpaidTool.Refuse(on.On, jack);
            if (refused != null) { Log(Level.Debug, "Unpaid jack unusable: " + jack.name + " is not paid for"); }
            return refused;
        }
    }
}
