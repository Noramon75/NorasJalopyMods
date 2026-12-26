using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Motel guests give money (always / game / never).
    public static class CheatMotelGuestMoney
    {
        // Replaces Random.Range(0, 100) in MotelLogic.SetGuests, rolled for every other door: up to
        // 20 the guest is shady and slides cash under the door once, 21..75 angry, above silent.
        // "never" turns the shady guests silent (angry ones would raise the border search chance).
        // Hard+ counts as "never" (its guests give no money; Hard halves the cash, BigHardMode.AfterCashSlid).
        public static int GuestRoll(int min, int max)
        {
            string mode = BigHardMode.IsHardPlus ? "never" : Settings.Value(ModKeys.MotelGuestMoney);
            if (mode == "always")
            {
                Log(Level.Info, "Motel guests: every guest gives money");
                return 0;
            }
            int roll = Random.Range(min, max);
            if (mode == "never" && roll <= 20)
            {
                Log(Level.Info, "Motel guests: no guest gives money");
                return 99;
            }
            return roll;
        }
    }
}
