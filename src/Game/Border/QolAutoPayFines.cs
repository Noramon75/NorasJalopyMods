using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Border fines paid automatically (HelperBorderWindow, hook BorderUpdate): the wallet is handed over
    // the way the player does it. docs/game/border.md.
    public static class QolAutoPayFines
    {
        // Seconds the greeting or fine speech gets before the wallet is handed over anyway.
        const float SpeechWait = 6f;
        // Distance from the car to the border window within which a fine is paid.
        const float WindowRange = 25f;

        static readonly ModSwitch fines = new ModSwitch(ModKeys.AutoPayFines);
        internal static readonly Dictionary<int, float> walletSince = new Dictionary<int, float>();

        internal static bool Fines
        {
            get
            {
                return fines.On;
            }
        }

        // Pays only when the wallet holds the whole fine, like FinePaid computes it. With too
        // little money nothing happens: FinePaid would run FinePaidInsufficiantFunds, which sets
        // readyToTakeWallet again, and the automation would repeat that every frame.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void PayFine(BorderLogic border, DragRigidbody drag, int id)
        {
            float now = Time.time;
            if (!walletSince.ContainsKey(id)) { walletSince[id] = now; }
            if (!border.dialogueSpeechComplete && now - walletSince[id] < SpeechWait) { return; }

            var director = border.director == null ? null : border.director.GetComponent(typeof(Director)) as Director;
            GameObject walletObject = director == null ? null : director.wallet;
            var wallet = walletObject == null ? null : walletObject.GetComponent(typeof(Wallet)) as Wallet;
            GameObject car = border.carLogic != null ? border.carLogic : Scene.CarObject();
            var logic = Scene.LogicOf(car);
            if (wallet == null || logic == null || walletObject.name != "Wallet" || border.windowRelay == null) { return; }
            if (Vector3.Distance(car.transform.position, border.windowRelay.transform.position) > WindowRange) { return; }

            int fine = border.bannedGoodsFound + border.stolenGoodsFound > 0 ? (border.bannedGoodsFound + border.stolenGoodsFound) * 10 : logic.penaltyFare;
            if (fine <= 0 || fine > wallet.totalWealth) { return; }
            if (drag.isHolding2 == walletObject || drag.isHolding3 == walletObject) { return; }

            // ActionRelay takes the wallet only from the hand's slot (isHolding1) and leaves it there
            // (the player's own click does too). It goes there for this one call, and the slot then
            // gets back what it held, so an item in the hand stays there.
            GameObject held = drag.isHolding1;
            drag.isHolding1 = walletObject;
            Log(Level.Info, "Border: fine of " + fine + " paid");
            border.ActionRelay();
            if (drag.isHolding1 == walletObject) { drag.isHolding1 = held; }
        }
    }
}
