using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NorasJalopyMods
{
    // "await <state> [seconds]": waits for a game state instead of a fixed pause, for game test cases
    // (the case player waits for the answer line). The answer comes when the state holds, or after
    // the time-out (default 30 s, real time): "await <state>: reached after 2.4 s" or
    // "await <state>: timeout after 30 s". The states are read from the game's own fields, polled
    // every 0.1 s. "Speaking" is the speakers' own flags: every speaker (BorderLogic, MotelLogic, Shop,
    // UncleLogic, LaikaBuilding, doorKnocking) sets isTalking while its conversation runs and
    // dialogueSpeechComplete once its last line has been clicked away.
    //   check           a border check runs (Director.isSatAtBorder)
    //   papers          a guard waits for the papers (BorderLogic.readyToTakePapers) and has finished speaking
    //   fine            a guard waits for the wallet to pay a fine (BorderLogic.readyToTakeWallet) and has
    //                   finished speaking: readyToTakeWallet is set when the fine speech starts (goods found,
    //                   the sum, "pay"), and a wallet handed during it leaves the barrier shut (NoSearch then
    //                   only queues itself behind the running speech)
    //   quiet           no speaker is speaking
    //   line            a dialog line is typed out and waits for the click (its left-click icon is shown,
    //                   QolAutoDialogs.ClickIconShown), for a case that clicks through a dialog itself
    //   said <key>      a line with that text key (the dialogue log's "message id") has been said since the
    //                   await began, and no speaker is speaking any more
    //   outcome         the check at the car's post has an outcome: "fine" there, or its barrier open
    //   barrier         the barrier of the post nearest the car stands open (borderCrossed, the gate at gatePos[1])
    //   barrier-closed  every barrier stands closed (the gate at gatePos[0])
    //   still           the car stands (below 0.5 km/h)
    //   glided          no car glide runs (car glide)
    //   jack-ready      the jack under the car can be clicked (its handle's collider is on, after JackEngaged's tween)
    //   jacked / lowered   the jack under the car is up / no jack under the car is up
    //   bricks          a hub of the car is on bricks and the car is kinematic (Jack lowers without a tyre)
    //   iron-free       the tyre iron is not busy (TyreIron.actionGo clear, the click's spam stop run out)
    //   driving / seated / out   the player is in driving mode / sits in the car / is out of it and in
    //                   control again (the game's exit tween has ended)
    //   uncle-in / uncle-out   the uncle sits in the car (UncleLogic.isSat) / has got out and walks
    //                   (his CharacterController is on again after the exit animation)
    internal static class DevAwait
    {
        internal const string Usage = "await <state> [seconds] | await said <key> [seconds]";
        internal static readonly string[] States = { "check", "papers", "fine", "quiet", "line", "said", "outcome", "barrier", "barrier-closed", "still", "driving", "seated", "out", "uncle-in", "uncle-out", "glided", "jack-ready", "jacked", "lowered", "bricks", "iron-free" };
        const float DefaultSeconds = 30f, MaxSeconds = 600f;
        // The gate's distance from its end place that counts as there (the tween takes 5 s).
        const float GateThere = 0.05f;
        // The dialogue log's lines (AutoDialogLog.Line), counted, the last ones kept for "said".
        const int HeardKept = 64;
        static readonly List<string> heard = new List<string>();
        static int heardCount;

        // Called with each line of the dialogue log.
        internal static void Heard(string line)
        {
            heard.Add(line);
            heardCount++;
            if (heard.Count > HeardKept) { heard.RemoveAt(0); }
        }

        internal static string Run(string[] a)
        {
            string state = a.Length < 2 ? "" : a[1].ToLowerInvariant();
            int at = state == "said" ? 3 : 2;
            if (a.Length < at || a.Length > at + 1) { return DevHelp.Usage("await"); }
            if (Array.IndexOf(States, state) < 0) { return "await: state " + string.Join(", ", States); }
            string key = state == "said" ? a[2] : null;
            float seconds = DefaultSeconds;
            if (a.Length == at + 1 && (!float.TryParse(a[at], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) || seconds <= 0f || seconds > MaxSeconds))
            {
                return "await: seconds above 0 and at most " + MaxSeconds.ToString("0", CultureInfo.InvariantCulture);
            }
            if (DevConsole.Instance == null) { return "no console object"; }
            string name = key == null ? state : state + " " + key;
            DevConsole.Instance.StartCoroutine(Wait(state, key, name, seconds));
            return "await " + name + ": waiting up to " + seconds.ToString("0.#", CultureInfo.InvariantCulture) + " s";
        }

        static IEnumerator Wait(string state, string key, string name, float seconds)
        {
            float start = Time.realtimeSinceStartup;
            int since = heardCount;
            while (true)
            {
                bool holds;
                try { holds = state == "said" ? Said(key, since) && !Speaking() : Holds(state); }
                catch (Exception e) { DevConsole.Instance.Report("await " + name + ": " + e.GetType().Name + " " + e.Message); yield break; }
                float waited = Time.realtimeSinceStartup - start;
                if (holds) { DevConsole.Instance.Report("await " + name + ": reached after " + waited.ToString("0.0", CultureInfo.InvariantCulture) + " s"); yield break; }
                if (waited >= seconds) { DevConsole.Instance.Report("await " + name + ": timeout after " + seconds.ToString("0.#", CultureInfo.InvariantCulture) + " s"); yield break; }
                float next = Time.realtimeSinceStartup + 0.1f;
                while (Time.realtimeSinceStartup < next) { yield return null; }
            }
        }

        static bool Holds(string state)
        {
            switch (state)
            {
                case "check":
                    RouteGenerator route = Scene.Route();
                    Director director = route == null ? null : route.GetComponent(typeof(Director)) as Director;
                    return director != null && director.isSatAtBorder;
                case "papers": return AnyPost(b => b.readyToTakePapers && Done(b.isTalking, b.dialogueSpeechComplete));
                case "fine": return AnyPost(FineAsked);
                case "quiet": return !Speaking();
                case "line": return QolAutoDialogs.ClickIconShown();
                case "outcome":
                    BorderLogic at = PostAtCar();
                    return at != null && (FineAsked(at) || (at.borderCrossed && GateAt(at, 1)));
                case "barrier":
                    // Only the post at the car: a barrier of another post may still stand open from an
                    // earlier check (outbound barriers stay open after the car has passed).
                    BorderLogic post = PostAtCar();
                    return post != null && post.borderCrossed && GateAt(post, 1);
                case "glided": return !DevGlide.Running;
                case "jack-ready": return JackUnderCar(j => j.jackBar != null && j.jackBar.collider != null && j.jackBar.collider.enabled);
                case "jacked": return JackUnderCar(j => j.isJackedUp);
                case "lowered": return !JackUnderCar(j => j.isJackedUp);
                case "bricks":
                    CarLogic braked = Scene.LogicOf(Scene.CarObject());
                    CarPerformance perf = braked == null ? null : braked.GetComponent(typeof(CarPerformance)) as CarPerformance;
                    Rigidbody frame = braked == null ? null : Scene.Body(braked.transform);
                    return perf != null && frame != null && frame.isKinematic
                        && (perf.frontLeftBricks != null || perf.frontRightBricks != null || perf.rearLeftBricks != null || perf.rearRightBricks != null);
                case "uncle-in":
                case "uncle-out":
                {
                    UncleLogic uncle = Scene.Uncle();
                    if (uncle == null) { return false; }
                    if (state == "uncle-in") { return uncle.isSat; }
                    var walker = uncle.GetComponent(typeof(CharacterController)) as CharacterController;
                    return !uncle.isSat && walker != null && walker.enabled;
                }
                case "iron-free":
                    DragRigidbody hands = PlayerHands.Get();
                    if (hands != null && hands.tyreIronBoltSpamStopper > 0f) { return false; }
                    foreach (TyreIron iron in UnityEngine.Object.FindObjectsOfType(typeof(TyreIron))) { if (iron.actionGo) { return false; } }
                    return true;
                case "barrier-closed": return !AnyPost(b => !GateAt(b, 0));
                case "still":
                    CarLogic car = Scene.LogicOf(Scene.CarObject());
                    Rigidbody body = car == null ? null : Scene.Body(car.transform);
                    return body != null && body.velocity.magnitude * 3.6f < 0.5f;
            }
            RigidbodyController player = null;
            Player.Controller(ref player);
            if (player == null) { return false; }
            bool sat = player.driving || Player.IsSat(player.seatObj);
            return state == "driving" ? player.driving : state == "seated" ? sat : !sat && InControl(player);
        }

        // Out of the car and in control again: DoorExitLogic.Trigger makes the player's rigidbody
        // kinematic and tweens him to the exit, and RestoreControl turns it back once the tween has
        // ended. A teleport before that is undone by the running tween.
        internal static bool InControl(RigidbodyController player)
        {
            return player.rigidbody == null || !player.rigidbody.isKinematic;
        }

        // The jack under the car (CarLogic.jackInUse) passes the test.
        static bool JackUnderCar(Func<CarJack, bool> test)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            CarJack jack = car == null || car.jackInUse == null ? null : car.jackInUse.GetComponent(typeof(CarJack)) as CarJack;
            return jack != null && test(jack);
        }

        static bool AnyPost(Func<BorderLogic, bool> test)
        {
            foreach (BorderLogic b in UnityEngine.Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                if (test(b)) { return true; }
            }
            return false;
        }

        // The guard waits for the wallet and his fine speech is over (its last line "pay" clicked away).
        static bool FineAsked(BorderLogic b) { return b.readyToTakeWallet && Done(b.isTalking, b.dialogueSpeechComplete); }

        static bool Done(bool talking, bool complete) { return !talking && complete; }

        // Some speaker's conversation runs (its isTalking flag).
        static bool Speaking()
        {
            foreach (BorderLogic s in UnityEngine.Object.FindObjectsOfType(typeof(BorderLogic))) { if (s.isTalking) { return true; } }
            foreach (MotelLogic s in UnityEngine.Object.FindObjectsOfType(typeof(MotelLogic))) { if (s.isTalking) { return true; } }
            foreach (Shop s in UnityEngine.Object.FindObjectsOfType(typeof(Shop))) { if (s.isTalking) { return true; } }
            foreach (UncleLogic s in UnityEngine.Object.FindObjectsOfType(typeof(UncleLogic))) { if (s.isTalking) { return true; } }
            foreach (LaikaBuilding s in UnityEngine.Object.FindObjectsOfType(typeof(LaikaBuilding))) { if (s.isTalking) { return true; } }
            foreach (doorKnocking s in UnityEngine.Object.FindObjectsOfType(typeof(doorKnocking))) { if (s.isTalking) { return true; } }
            return false;
        }

        // A dialogue log line since the await began names the key ("message id: a, b; values: ...").
        static bool Said(string key, int since)
        {
            int news = Math.Min(heardCount - since, heard.Count);
            for (int i = heard.Count - news; i < heard.Count; i++)
            {
                string line = heard[i];
                int ids = line.IndexOf("message id: ", StringComparison.Ordinal);
                if (ids < 0) { continue; }
                int end = line.IndexOf(';', ids);
                string list = end < 0 ? line.Substring(ids + 12) : line.Substring(ids + 12, end - ids - 12);
                foreach (string k in list.Split(','))
                {
                    if (k.Trim() == key) { return true; }
                }
            }
            return false;
        }

        // The border post nearest to the car, or null.
        static BorderLogic PostAtCar()
        {
            GameObject car = Scene.CarObject();
            if (car == null) { return null; }
            BorderLogic pick = null;
            float best = float.MaxValue;
            foreach (BorderLogic b in UnityEngine.Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                float d = (b.transform.position - car.transform.position).sqrMagnitude;
                if (d < best) { pick = b; best = d; }
            }
            return pick;
        }

        // The gate at gatePos[i] (local), the places BorderLogic tweens it between.
        static bool GateAt(BorderLogic b, int i)
        {
            if (b.gate == null || b.gatePos == null || b.gatePos.Length <= i) { return i == 0; }
            return (b.gate.transform.localPosition - b.gatePos[i]).magnitude < GateThere;
        }
    }
}
