using System;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: the car jack and the wheel change, each step as the player's click does it
    // (DragRigidbody.Update), so the game's own code and the mods' hooks run.
    //   car jack                 the jack in use and every jack in the scene, the jacked side, the
    //                            release flags, per wheel the tyre, its bolt, and bricks, the car body
    //   car jack left|right      the held jack under that side of the car: the click on the side's
    //                            jack point (a CarJackReceiver tagged "CarJack" whose ObjectInteractions
    //                            target the jack's PickUp set): jackInstalledAt and targetDropOff, the
    //                            jack's layers to "Default", JackEngaged, the jack out of the hands
    //   car jack up|down         the click on the jack's handle (CarJackRelay.Trigger, which sends JackUp;
    //                            JackUp lowers a raised jack through JackDown)
    //   car wheel loosen|tighten <fl|fr|rl|rr>   the tyre iron's click on the wheel's bolt (TyreIron.Action)
    //   car wheel off <wheel>    the click on a loosened wheel: its PickUp (RemoveFromEngine, into the hand)
    //   car wheel on <wheel>     the held wheel's click on the empty hub (DropOffCheck or DropOffCheck2)
    // A held item is moved into the first hand slot first, as the game's hand keys do.
    internal static class DevJack
    {
        static readonly string[] WheelKeys = { "fl", "fr", "rl", "rr" };

        internal static string Jack(string[] a)
        {
            string act = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            CarPerformance perf = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return "no car"; }
            if (a.Length > 2) { return DevHelp.Usage("car jack"); }
            switch (act)
            {
                case "": return State(car, perf);
                case "left": return Place(car, 1);
                case "right": return Place(car, 2);
                case "up": return Handle(car, true);
                case "down": return Handle(car, false);
                default: return DevHelp.Usage("car jack");
            }
        }

        internal static string Wheel(string[] a)
        {
            if (a.Length != 3) { return DevHelp.Usage("car wheel"); }
            int w = Array.IndexOf(WheelKeys, a[2].ToLowerInvariant());
            if (w < 0) { return DevHelp.Usage("car wheel"); }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            CarPerformance perf = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return "no car"; }
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null) { return "no hands"; }
            switch (a[1].ToLowerInvariant())
            {
                case "loosen": return Bolt(hands, perf, w, true);
                case "tighten": return Bolt(hands, perf, w, false);
                case "off": return Off(hands, perf, w);
                case "on": return On(hands, perf, w);
                default: return DevHelp.Usage("car wheel");
            }
        }

        static string State(CarLogic car, CarPerformance perf)
        {
            var sb = new StringBuilder();
            CarJack used = car.jackInUse == null ? null : car.jackInUse.GetComponent(typeof(CarJack)) as CarJack;
            sb.Append("jack in use ");
            if (used == null) { sb.Append("none"); }
            else
            {
                CarJackReceiver at = used.jackInstalledAt == null ? null : used.jackInstalledAt.GetComponent(typeof(CarJackReceiver)) as CarJackReceiver;
                sb.Append(used.name).Append(" at ").Append(at == null ? "-" : at.type == 1 ? "left" : at.type == 2 ? "right" : "type " + at.type)
                    .Append(used.isJackedUp ? ", up" : ", down").Append(", handle ").Append(Ready(used) ? "ready" : "not ready")
                    .Append(", flags FL/FR/RL/RR ").Append(Bit(used.preventJackReleaseFL)).Append(Bit(used.preventJackReleaseFR)).Append(Bit(used.preventJackReleaseRL)).Append(Bit(used.preventJackReleaseRR))
                    .Append(used.isTutorial ? ", tutorial" : "");
            }
            sb.Append(", side jacked ").Append(car.sideJackedUp == 1 ? "left" : car.sideJackedUp == 2 ? "right" : "none");
            Rigidbody body = Scene.Body(car.transform);
            sb.Append(", car ").Append(body == null ? "-" : body.isKinematic ? "kinematic" : "dynamic");
            DragRigidbody hands = PlayerHands.Get();
            foreach (CarJack j in UnityEngine.Object.FindObjectsOfType(typeof(CarJack)))
            {
                string where = hands != null && PlayerHands.Holds(hands, j.gameObject) ? "in the hands" : j.gameObject == car.jackInUse ? "under the car" : DevCommands.At(j.transform.position);
                sb.Append("\njack ").Append(j.name).Append(": ").Append(where).Append(", ").Append(DevCommands.PlayerDistance(j.transform.position).ToString("0")).Append(" units");
            }
            GameObject[] tyres = Tyres(perf);
            GameObject[] bricks = { perf.frontLeftBricks, perf.frontRightBricks, perf.rearLeftBricks, perf.rearRightBricks };
            for (int i = 0; i < 4; i++)
            {
                sb.Append('\n').Append(WheelKeys[i]).Append(": ");
                BoltLogic bolt = BoltOf(tyres[i]);
                if (tyres[i] == null) { sb.Append("no wheel"); }
                else
                {
                    sb.Append(tyres[i].name).Append(", bolt ").Append(bolt == null ? "-" : (bolt.boltStateLoose ? "loose" : "tight") + (bolt.isLoose ? " (isLoose)" : "") + (BoltReachable(bolt) && car.sideJackedUp == SideOf(i) ? ", can be turned" : ""));
                    var pickup = tyres[i].GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                    if (pickup != null && pickup.enabled) { sb.Append(", can be taken off"); }
                }
                if (bricks[i] != null) { sb.Append(", on bricks"); }
                Transform hub = Hub(perf, i + 1);
                if (hub != null && tyres[i] == null) { sb.Append(", hub ").Append(hub.collider != null && hub.collider.enabled ? "open" : "closed"); }
            }
            if (hands != null)
            {
                sb.Append("\nhands:");
                foreach (GameObject h in PlayerHands.Held(hands)) { sb.Append(' ').Append(h == null ? "-" : h.name); }
            }
            return sb.ToString();
        }

        static string Place(CarLogic car, int type)
        {
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null) { return "no hands"; }
            if (car.jackInUse != null) { return "a jack is already under the car (" + car.jackInUse.name + ")"; }
            CarJack jack = null;
            int slot = -1;
            GameObject[] held = PlayerHands.Held(hands);
            for (int s = 0; s < held.Length && jack == null; s++)
            {
                jack = held[s] == null ? null : held[s].GetComponent(typeof(CarJack)) as CarJack;
                if (jack != null) { slot = s; }
            }
            if (jack == null) { return "no jack in the hands (item hold " + NearestJackName() + ")"; }
            GameObject point = null;
            foreach (GameObject g in GameObject.FindGameObjectsWithTag("CarJack"))
            {
                var r = g.GetComponent(typeof(CarJackReceiver)) as CarJackReceiver;
                if (r != null && r.type == type) { point = g; break; }
            }
            if (point == null) { return "no jack point for the " + (type == 1 ? "left" : "right") + " side"; }
            var aim = point.GetComponent(typeof(ObjectInteractions)) as ObjectInteractions;
            if (aim == null || aim.target != jack.gameObject) { return "the jack point does not target this jack (the jack's PickUp sets it; pick the jack up again)"; }
            if (slot == 1) { hands.Swap2With1(); }
            if (slot == 2) { hands.Swap3With1(); }
            // DragRigidbody.Update's branch for a collider tagged "CarJack".
            iTween.Stop(jack.gameObject);
            jack.jackInstalledAt = point;
            var pickup = jack.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (pickup != null) { pickup.targetDropOff = point; }
            foreach (Component t in jack.GetComponentsInChildren(typeof(Transform))) { t.gameObject.layer = LayerMask.NameToLayer("Default"); }
            jack.SendMessage("JackEngaged", SendMessageOptions.DontRequireReceiver);
            if (hands.isHolding2 != null) { hands.Holding2ToHands(); } else { hands.isHolding1 = null; }
            return "jack " + jack.name + " under the " + (type == 1 ? "left" : "right") + " side; the handle is ready after about 1.2 s (car jack up)";
        }

        static string Handle(CarLogic car, bool up)
        {
            CarJack jack = car.jackInUse == null ? null : car.jackInUse.GetComponent(typeof(CarJack)) as CarJack;
            if (jack == null) { return "no jack under the car (car jack left|right)"; }
            if (up == jack.isJackedUp) { return "the jack is already " + (up ? "up" : "down"); }
            if (!Ready(jack)) { return "the handle cannot be clicked yet (its collider is off)"; }
            var relay = jack.jackBar.GetComponent(typeof(CarJackRelay)) as CarJackRelay;
            if (relay == null) { return "the handle has no CarJackRelay"; }
            relay.Trigger();
            if (!up && jack.isJackedUp) { return "the jack is stuck (a wheel of the side is missing or loose); car jack shows the wheels"; }
            return up ? "jacking up the " + Side(jack) + " side; the tyre iron goes into the hand" : "jack down on the " + Side(jack) + " side";
        }

        static string Bolt(DragRigidbody hands, CarPerformance perf, int w, bool loosen)
        {
            GameObject tyre = Tyres(perf)[w];
            BoltLogic bolt = BoltOf(tyre);
            if (bolt == null) { return "no wheel with a bolt at " + WheelKeys[w]; }
            if (bolt.boltStateLoose == loosen) { return "the bolt is already " + (loosen ? "loose" : "tight"); }
            CarLogic car = perf.GetComponent(typeof(CarLogic)) as CarLogic;
            if (!BoltReachable(bolt) || car == null || car.sideJackedUp != SideOf(w)) { return "the bolt cannot be turned (its side is not jacked up)"; }
            TyreIron iron = null;
            int slot = -1;
            GameObject[] held = PlayerHands.Held(hands);
            for (int s = 0; s < held.Length && iron == null; s++)
            {
                iron = held[s] == null ? null : held[s].GetComponent(typeof(TyreIron)) as TyreIron;
                if (iron != null) { slot = s; }
            }
            if (iron == null) { return "no tyre iron in the hands (jacking up puts it there)"; }
            if (hands.tyreIronBoltSpamStopper > 0f || iron.actionGo) { return "the tyre iron is still busy"; }
            if (slot == 1) { hands.Swap2With1(); }
            if (slot == 2) { hands.Swap3With1(); }
            iTween.Stop(iron.gameObject);
            iron.targetBolt = bolt.gameObject;
            iron.StartCoroutine("Action");
            hands.tyreIronBoltSpamStopper = 1.25f;
            return (loosen ? "loosening " : "tightening ") + WheelKeys[w] + " (about 2.5 s)";
        }

        static string Off(DragRigidbody hands, CarPerformance perf, int w)
        {
            GameObject tyre = Tyres(perf)[w];
            if (tyre == null) { return "no wheel at " + WheelKeys[w]; }
            var pickup = tyre.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (pickup == null || !pickup.enabled) { return "the wheel cannot be taken off (loosen its bolt first)"; }
            if (hands.isHolding1 != null && hands.isHolding2 != null && hands.isHolding3 != null) { return "all three hand slots are full"; }
            hands.pickingUp = true;
            tyre.SendMessage("PickUp", SendMessageOptions.DontRequireReceiver);
            return "taking off " + WheelKeys[w] + " (" + tyre.name + ", about 1 s)";
        }

        static string On(DragRigidbody hands, CarPerformance perf, int w)
        {
            if (Tyres(perf)[w] != null) { return "a wheel is already at " + WheelKeys[w]; }
            Transform hub = Hub(perf, w + 1);
            if (hub == null) { return "no hub for " + WheelKeys[w]; }
            var holder = hub.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
            if (hub.collider == null || !hub.collider.enabled) { return "the hub cannot be clicked (its collider is off)"; }
            GameObject wheel = null;
            int slot = -1;
            GameObject[] held = PlayerHands.Held(hands);
            for (int s = 0; s < held.Length && wheel == null; s++)
            {
                var c = held[s] == null ? null : held[s].GetComponent(typeof(EngineComponent)) as EngineComponent;
                if (c != null && c.bolt != null) { wheel = held[s]; slot = s; }
            }
            if (wheel == null) { return "no wheel in the hands (car wheel off, or item hold Wheel)"; }
            if (hands.droppingOff) { return "the hands are still putting something down"; }
            if (slot == 1) { hands.Swap2With1(); }
            if (slot == 2) { hands.Swap3With1(); }
            // DragRigidbody.Update's branch for a collider tagged "Dropoff".
            iTween.Stop(wheel);
            hands.StartCoroutine(holder != null && holder.targetObject == wheel ? hands.DropOffCheck2(hub.gameObject) : hands.DropOffCheck(hub.gameObject));
            return "fitting " + wheel.name + " at " + WheelKeys[w] + "; car wheel tighten " + WheelKeys[w] + " fastens it";
        }

        static bool Ready(CarJack jack)
        {
            Collider handle = jack.jackBar == null ? null : jack.jackBar.collider;
            return handle != null && handle.enabled;
        }

        // 1 for the left wheels (fl, rl), 2 for the right ones, as CarLogic.sideJackedUp and
        // BoltLogic.carBoltSide count them.
        static int SideOf(int wheel) { return wheel == 0 || wheel == 2 ? 1 : 2; }

        // The click needs a fitted bolt with its collider and tag; TyreIron.Action then turns it only
        // while its side is jacked up (carBoltSide == CarLogic.sideJackedUp).
        static bool BoltReachable(BoltLogic bolt)
        {
            return bolt.isFitted && bolt.tag == "TyreIronBolt" && bolt.collider != null && bolt.collider.enabled;
        }

        static BoltLogic BoltOf(GameObject tyre)
        {
            var part = tyre == null ? null : tyre.GetComponent(typeof(EngineComponent)) as EngineComponent;
            return part == null || part.bolt == null ? null : part.bolt.GetComponent(typeof(BoltLogic)) as BoltLogic;
        }

        static GameObject[] Tyres(CarPerformance perf)
        {
            return new[] { perf.frontLeftTyre, perf.frontRightTyre, perf.rearLeftTyre, perf.rearRightTyre };
        }

        // The hub a wheel is fitted to: the HoldingLogic of the car with that wheelID (1 to 4).
        internal static Transform Hub(CarPerformance perf, int wheel)
        {
            foreach (Component c in perf.transform.root.GetComponentsInChildren(typeof(HoldingLogic), true))
            {
                if (((HoldingLogic)c).wheelID == wheel) { return c.transform; }
            }
            return null;
        }

        static string NearestJackName()
        {
            CarJack best = null;
            float d = float.MaxValue;
            foreach (CarJack j in UnityEngine.Object.FindObjectsOfType(typeof(CarJack)))
            {
                float dj = DevCommands.PlayerDistance(j.transform.position);
                if (dj < d) { d = dj; best = j; }
            }
            return best == null ? "<jack>" : best.name;
        }

        static string Side(CarJack jack)
        {
            var at = jack.jackInstalledAt == null ? null : jack.jackInstalledAt.GetComponent(typeof(CarJackReceiver)) as CarJackReceiver;
            return at != null && at.type == 2 ? "right" : "left";
        }

        static string Bit(bool b) { return b ? "1" : "0"; }
    }
}
