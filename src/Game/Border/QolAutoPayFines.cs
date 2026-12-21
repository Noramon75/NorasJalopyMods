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
        // Seconds after readyToTakeWallet before the wallet is handed over anyway when the guard
        // speaks no line at all (no speech started, so dialogueSpeechComplete is never set).
        const float SpeechWait = 6f;
        // Distance from the car to the border window within which a fine is paid: 15 m at about 2.5
        // units per metre, so any stopping position inside the post's check area is in reach.
        const float WindowRange = 37.5f;

        static readonly ModSwitch fines = new ModSwitch(ModKeys.AutoPayFines);
        internal static readonly Dictionary<int, float> walletSince = new Dictionary<int, float>();
        // Posts whose guard has spoken since readyToTakeWallet was set.
        internal static readonly HashSet<int> spoke = new HashSet<int>();
        // Posts for which the distance skip has been logged since readyToTakeWallet was set.
        internal static readonly HashSet<int> farLogged = new HashSet<int>();

        internal static bool Fines
        {
            get
            {
                return fines.On;
            }
        }

        // The fine as FinePaid computes it: the found goods at the rate per good (10, Hard mode's rate
        // in Hard mode, stolen goods there at their shop price: BigHardMode.GoodsFine), without goods the driving fine (penaltyFare, to which each offence already
        // added its rate); with Dialogs hidden paying both together, their sum. Also Dialogs hidden' fine hint.
        internal static int FineDue(BorderLogic border, CarLogic logic)
        {
            int goods = border.bannedGoodsFound + border.stolenGoodsFound;
            int fare = logic == null ? 0 : logic.penaltyFare;
            if (goods <= 0) { return fare; }
            int fine = BigHardMode.GoodsFine(goods, border);
            return QolNoDialogs.PaidTogether(border, logic, QolNoDialogs.WalletOf(border)) ? fine + fare : fine;
        }

        // Pays only when the wallet holds the whole fine, like FinePaid computes it. With too
        // little money nothing happens: FinePaid would run FinePaidInsufficiantFunds, which sets
        // readyToTakeWallet again, and the automation would repeat that every frame.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void PayFine(BorderLogic border, DragRigidbody drag, int id)
        {
            float now = Time.time;
            if (!walletSince.ContainsKey(id)) { walletSince[id] = now; }
            // readyToTakeWallet is set when the fine speech starts; its last line asks for the
            // money. A wallet handed during the speech makes FinePaid run NoSearch, which only
            // queues itself behind the speech and never opens the barrier, so the wallet goes over
            // once the guard has finished speaking.
            // dialogueSpeechComplete may still be set from the greeting in the first frames, so the
            // speech counts as finished only after the guard has been seen speaking.
            if (border.isTalking) { spoke.Add(id); return; }
            bool finished = spoke.Contains(id) && border.dialogueSpeechComplete;
            if (!finished && (spoke.Contains(id) || now - walletSince[id] < SpeechWait)) { return; }

            var director = border.director == null ? null : border.director.GetComponent(typeof(Director)) as Director;
            GameObject walletObject = director == null ? null : director.wallet;
            var wallet = walletObject == null ? null : walletObject.GetComponent(typeof(Wallet)) as Wallet;
            GameObject car = border.carLogic != null ? border.carLogic : Scene.CarObject();
            var logic = Scene.LogicOf(car);
            if (wallet == null || logic == null || walletObject.name != "Wallet" || border.windowRelay == null) { return; }
            float distance = Vector3.Distance(car.transform.position, border.windowRelay.transform.position);
            if (distance > WindowRange)
            {
                if (farLogged.Add(id)) { Log(Level.Debug, "Border: fine not paid, the car is " + distance + " units from the window (limit " + WindowRange + ")"); }
                return;
            }

            int fine = FineDue(border, logic);
            if (fine <= 0 || fine > BigHardModeRules.FineFunds(BigHardMode.HardLevel, wallet.totalWealth)) { return; }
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
