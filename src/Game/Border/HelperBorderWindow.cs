using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // The border window for Automatic passport handover and Automatic fine payment (hook
    // BorderUpdate): the passport and the fine are handed over the way the player does it: the item
    // goes into DragRigidbody.isHolding1 and BorderLogic.ActionRelay (the window click) runs, so the
    // game's own flow (search, speech, gate) continues unchanged. docs/game/border.md.
    public static class HelperBorderWindow
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Step(BorderLogic border)
        {
            int id = border.GetInstanceID();
            if (!border.readyToTakePapers) { QolAutoPassport.handed.Remove(id); }
            if (!border.readyToTakeWallet) { QolAutoPayFines.walletSince.Remove(id); QolAutoPayFines.spoke.Remove(id); QolAutoPayFines.farLogged.Remove(id); }
            if (!border.readyToTakePapers && !border.readyToTakeWallet) { return; }

            Camera camera = Camera.main;
            DragRigidbody drag = camera == null ? null : camera.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
            if (drag == null) { return; }

            // Passport: only while no fine is pending (ActionRelay would test the wallet branch next).
            if (QolAutoPassport.Passport && border.readyToTakePapers && !border.readyToTakeWallet && !QolAutoPassport.handed.ContainsKey(id))
            {
                GameObject pass = GameObject.Find("PassportStuff");
                if (pass != null && (drag.isHolding1 == null || drag.isHolding1 == pass) && drag.isHolding2 != pass && drag.isHolding3 != pass)
                {
                    QolAutoPassport.handed[id] = true;
                    drag.isHolding1 = pass;
                    Log(Level.Info, "Border: passport handed over");
                    border.ActionRelay();
                }
                return;
            }

            if (QolAutoPayFines.Fines && border.readyToTakeWallet && !border.readyToTakePapers) { QolAutoPayFines.PayFine(border, drag, id); }
        }
    }
}
