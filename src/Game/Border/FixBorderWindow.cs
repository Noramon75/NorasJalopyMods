using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Error at the border window with empty hands (key BorderWindowFix). A click on the
    // guard's window runs BorderLogic.ActionRelay, which compares the name of the item in hand 1
    // with "PassportStuff" (while the guard waits for the papers) and with "Wallet" (while he waits
    // for the fine) without testing for an empty hand: clicking the window with nothing in the hand
    // throws a NullReferenceException (docs/game/border.md). With the fix an empty hand has the
    // empty name, so neither item matches and the click does nothing.
    public static class FixBorderWindow
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderWindowFix);

        // Replaces the "get_name" call on DragRigidbody.isHolding1 in BorderLogic.ActionRelay.
        public static string HeldName(Object held)
        {
            if (held == null && on.On) { return ""; }
            return held.name;
        }
    }
}
