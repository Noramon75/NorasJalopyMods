using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Dialogs hidden (keys NoDialogs.*, one per speaker): the lines of a switched-off speaker are not
    // shown and not heard, but the game still runs them, so everything that waits for a line goes on
    // as before (docs/game/dialogs.md). After every Director.BubbleOn / YellBubbleOn of a speaker the
    // patch calls Bubble with the speaker's kind; a hidden line is typed at once without letter
    // sounds, its bubble, text, tail, and click icon stay invisible, the speaker's voice is not
    // played, and Dialogs continue by themselves continues it after HiddenWait seconds.
    public static class QolNoDialogs
    {
        public const int Uncle = 1, Reception = 2, Guests = 3, Border = 4, Shops = 5, LaikaDealer = 6;

        // A hidden line continues this soon (QolAutoDialogs.Click).
        public const float HiddenWait = 0.1f;

        static readonly ModSwitch[] off =
        {
            null,
            new ModSwitch(ModKeys.NoDialogsUncle),
            new ModSwitch(ModKeys.NoDialogsReception),
            new ModSwitch(ModKeys.NoDialogsGuests),
            new ModSwitch(ModKeys.NoDialogsBorder),
            new ModSwitch(ModKeys.NoDialogsShops),
            new ModSwitch(ModKeys.NoDialogsLaikaDealer),
        };

        // The speaker's switch of the given kind is on (his lines are left out).
        internal static bool Off(int kind) { return kind > 0 && kind < off.Length && off[kind].On; }

        // The current line is hidden (set at every bubble, kept until the next one).
        internal static bool Hidden;

        static Director director;
        static DialogueStuffs stuffs;
        static readonly FieldInfo pauseField = typeof(DialogueStuffs).GetField("letterPauseOriginal", BindingFlags.NonPublic | BindingFlags.Instance);
        static float pause = -1f;

        // After Director.BubbleOn / YellBubbleOn in a speaker's code.
        public static void Bubble(int kind)
        {
            bool hide = kind > 0 && kind < off.Length && off[kind].On;
            if (!hide && !Hidden) { return; }
            if (!Find()) { Hidden = false; return; }
            Hidden = hide;
            if (pauseField != null)
            {
                if (pause < 0f) { pause = (float)pauseField.GetValue(stuffs); }
                pauseField.SetValue(stuffs, hide ? 0f : pause);
            }
            if (hide)
            {
                // No letter sounds (TypeText plays them only while sound[0] is set; BubbleOn fills it
                // anew for the next shown line), and no bubble pop.
                if (stuffs.sound != null && stuffs.sound.Length > 0) { stuffs.sound[0] = null; }
                if (stuffs.audio != null) { stuffs.audio.Stop(); }
                Log(Level.Debug, "Dialogs hidden: line of speaker " + kind + " hidden");
            }
            NoDialogsView.Ensure(director);
        }

        // Hints instead of hidden lines that tell the player what to do, as white notes in the upper
        // centre (like Route info): the border guard's papers, fine (amount and reasons, QolNoDialogsRules), and route lines, a shopkeeper's "I can't
        // afford that" and "we do not buy that". The patch passes the Language.Get calls of these lines through BorderLine
        // and ShopLine, so the note comes when the guard or shopkeeper would say it.
        const string PapersHint = "Hand over your passport at the guard's window.";
        const string RouteHint = "Choose a route in the travel book first.";
        const string ShopHint = "The shop does not have enough money for that.";
        const string ShopRefusal = "The shop does not buy that.";
        const float HintRepeat = 8f;
        static string lastHint;
        static float lastHintAt = -100f;

        public static string BorderLine(string key, string sheet)
        {
            if (off[Border].On) { Hint(key == "ba_gen_journ_19" ? RouteHint : key == "ba_gen_greet_01" ? PapersHint : FineHint(key == "ba_gen_journ_24")); }
            return Language.Get(key, sheet);
        }

        // The fine of the post the car stands at, as the guard's hidden lines name it. The lines
        // run in the post's coroutines, which do not pass the post: the post nearest the car.
        static string FineHint(bool shortOfMoney)
        {
            GameObject car = Scene.CarObject();
            CarLogic logic = Scene.LogicOf(car);
            BorderLogic border = null;
            if (car != null)
            {
                float best = float.MaxValue;
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(BorderLogic)))
                {
                    var b = (BorderLogic)o;
                    float d = (b.transform.position - car.transform.position).sqrMagnitude;
                    if (d < best) { best = d; border = b; }
                }
            }
            if (border == null) { return QolNoDialogsRules.FineHint(logic == null ? 0 : logic.penaltyFare, EcoMoneyCents.On, 0, 0, 0, shortOfMoney); }
            int fare = logic == null ? 0 : logic.penaltyFare;
            bool goods = border.bannedGoodsFound + border.stolenGoodsFound > 0;
            // The offences only when this payment takes them: without goods, or paid together.
            int offences = !goods || PaidTogether(border, logic, WalletOf(border)) ? QolNoDialogsRules.Offences(fare, BigHardModeRules.FinePerOffence(BigHardMode.HardLevel)) : 0;
            return QolNoDialogsRules.FineHint(QolAutoPayFines.FineDue(border, logic), EcoMoneyCents.On, border.bannedGoodsFound, border.stolenGoodsFound, offences, shortOfMoney);
        }

        // One payment instead of two with the guard hidden: the game charges the found goods
        // (BorderLogic.FinePaid) and then, in NoSearch, asks again for an owed driving fine
        // (DrivingFine), a second hidden speech and a second wallet handover. Prefix of FinePaid:
        // with goods found and a driving fine owed, the driving fine is taken from the wallet and
        // cleared first, so FinePaid's charge for the goods ends the check. Only when the funds
        // cover both (in Hard mode always: every fine is paid in full); otherwise the game's two
        // payments stay. FinePaid's UpdateWealth then shows the whole sum on the wallet note.
        public static void BeforeFinePaid(BorderLogic border)
        {
            CarLogic logic = Scene.LogicOf(border.carLogic != null ? border.carLogic : Scene.CarObject());
            // The wallet handed over (BorderLogic.walletObj is private; ActionRelay takes the player's one).
            Wallet wallet = WalletOf(border);
            if (!PaidTogether(border, logic, wallet)) { return; }
            int fare = logic.penaltyFare;
            wallet.totalWealth -= fare;
            logic.penaltyFare = 0;
            Log(Level.Info, "Dialogs hidden: driving fine of " + fare + " paid with the goods fine");
        }

        // Whether the goods fine and the owed driving fine are paid together (QolNoDialogsRules.Together),
        // with the funds FinePaid tests (BigHardMode.FineFunds). Also the fine's sum (QolAutoPayFines.FineDue).
        internal static bool PaidTogether(BorderLogic border, CarLogic logic, Wallet wallet)
        {
            if (!off[Border].On || border == null || logic == null || wallet == null) { return false; }
            int goods = border.bannedGoodsFound + border.stolenGoodsFound;
            return QolNoDialogsRules.Together(BigHardMode.GoodsFine(goods, border), logic.penaltyFare,
                BigHardModeRules.FineFunds(BigHardMode.HardLevel, wallet.totalWealth));
        }

        // The player's wallet (Director.wallet), as Border fines paid automatically hands it over.
        internal static Wallet WalletOf(BorderLogic border)
        {
            var director = border == null || border.director == null ? null : border.director.GetComponent(typeof(Director)) as Director;
            return director == null || director.wallet == null ? null : director.wallet.GetComponent(typeof(Wallet)) as Wallet;
        }

        public static string ShopLine(string key, string sheet)
        {
            if (off[Shops].On) { Hint(key.StartsWith("sk_nonesell") ? ShopRefusal : ShopHint); }
            return Language.Get(key, sheet);
        }

        static void Hint(string text)
        {
            float now = Time.realtimeSinceStartup;
            if (text == lastHint && now - lastHintAt < HintRepeat) { return; }
            lastHint = text;
            lastHintAt = now;
            MessageOverlay.AddNote(text, now);
            Log(Level.Debug, "Dialogs hidden: hint \"" + text + "\"");
        }

        // Prefix of UncleLogic.AudioSpeech (the uncle's voice for a line): true skips it.
        public static bool MuteUncle(UncleLogic uncle) { return Hidden; }

        // The speaker's voice after a line starts (shopkeeper, border guard, Laika dealer, receptionist).
        public static void Voice(AudioSource source)
        {
            if (!Hidden && source != null) { source.Play(); }
        }

        static bool Find()
        {
            if (stuffs != null && director != null) { return true; }
            GameObject d = GameObject.FindWithTag("Director");
            director = d == null ? null : d.GetComponent(typeof(Director)) as Director;
            stuffs = director == null || director.dialogueHolder == null ? null : director.dialogueHolder.GetComponent(typeof(DialogueStuffs)) as DialogueStuffs;
            return stuffs != null;
        }

        internal static DialogueStuffs Stuffs { get { return stuffs; } }
    }

    // Keeps a hidden line invisible: the game scales the text in after BubbleOn and turns its labels
    // on again (BubbleOnFollowUp), so this runs after every frame's updates and switches the bubble's
    // widgets, the tail, and the click icon off while the line is hidden, and back on after it.
    public class NoDialogsView : MonoBehaviour
    {
        Director director;
        readonly List<Behaviour> widgets = new List<Behaviour>();
        readonly List<Renderer> renderers = new List<Renderer>();

        internal static void Ensure(Director director)
        {
            if (director.GetComponent(typeof(NoDialogsView)) == null)
            {
                var view = director.gameObject.AddComponent(typeof(NoDialogsView)) as NoDialogsView;
                view.director = director;
            }
        }

        void LateUpdate()
        {
            if (director == null) { return; }
            if (QolNoDialogs.Hidden)
            {
                if (director.dialogueHolder != null) { director.dialogueHolder.transform.localScale = Vector3.zero; }
                if (director.dialogueBubble != null)
                {
                    foreach (Component c in director.dialogueBubble.GetComponentsInChildren(typeof(UIWidget), true))
                    {
                        var w = (Behaviour)c;
                        if (w.enabled) { w.enabled = false; if (!widgets.Contains(w)) { widgets.Add(w); } }
                    }
                }
                Hide(director.dialogueBubbleTail);
                DialogueStuffs stuffs = QolNoDialogs.Stuffs;
                if (stuffs != null) { Hide(stuffs.spriteHolder); }
            }
            else if (widgets.Count > 0 || renderers.Count > 0)
            {
                foreach (Behaviour w in widgets) { if (w != null) { w.enabled = true; } }
                foreach (Renderer r in renderers) { if (r != null) { r.enabled = true; } }
                widgets.Clear();
                renderers.Clear();
            }
        }

        void Hide(GameObject go)
        {
            if (go == null) { return; }
            foreach (Component c in go.GetComponents(typeof(Renderer)))
            {
                var r = (Renderer)c;
                if (r.enabled) { r.enabled = false; if (!renderers.Contains(r)) { renderers.Add(r); } }
            }
        }
    }
}
