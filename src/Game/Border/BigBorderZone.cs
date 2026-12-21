using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;
using Edge = NorasJalopyMods.BigBorderZoneRules.Edge;
using State = NorasJalopyMods.BigBorderZoneRules.State;
using Who = NorasJalopyMods.BigBorderZoneRules.Who;

namespace NorasJalopyMods
{
    // Border zone, a part of Hard mode's border control (docs/game/border.md). In the game a post
    // stays open for good once it has released the car (borderCrossed), so goods put down before
    // the check can be fetched afterwards. Watch runs from the BorderUpdate hook (prefix of
    // BorderLogic.Update) for every post, outbound and homebound, and keeps the post's zone box
    // (HelperBorderBoxes.Frame): the lane between the booth and the fence, from just past the
    // barrier back to a little behind the rear of a car standing at the guard's window. Once the
    // post has released the car, the car with the player in it leaving the box backwards or to the
    // side, or the player on foot leaving it by any edge, re-arms the post; after a normal pass
    // (the car with the player in it beyond the far edge) the box stays watched, and whoever comes
    // back into it and leaves again re-arms the post too (BigBorderZoneRules.Next). There is no
    // protection against a player who walks back past the closed barrier while the car is beyond
    // it: the car stays locked out.
    //
    // Re-arming undoes what the check left behind, so the next drive into the post's trigger (the
    // check box) runs the game's own OnTriggerEnter again: borderCrossed false (OnTriggerEnter
    // returns at once while it is set), the papers and wallet requests and the search counters
    // cleared, Director.isSatAtBorder false, the uncle allowed to talk again, and on an outbound
    // post RouteGenerator.borderOpen back to true when this crossing's OpenGate took it (without it
    // OnTriggerEnter only says the border is closed). The car that left the zone backwards is
    // outside the trigger, so Unity raises that entry when it drives up again. The barrier closes
    // with the game's CloseGate once the car is ZoneCloseClearance away from the gate. The guard's
    // window is turned to the open position by the next check; its click collider is switched on
    // again here.
    public static class BigBorderZone
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderZone);

        internal sealed class Post
        {
            internal State state;
            // The zone's frame; null while the post's gate is not known.
            internal HelperBorderBoxes.Frame frame;
            // The previous Director.isSatAtBorder seen at this post, for the rising edge.
            internal bool satBefore;
            // RouteGenerator.borderOpen while the check ran, and whether OpenGate took it.
            internal bool openBefore, tookOpen;
            internal bool closePending;
            internal Who lastWho;
            internal Edge lastEdge;
            internal int rearms;
        }

        // Per post (instance id). Instance ids are unique in a game session, so posts of an earlier
        // scene never match a new one.
        static readonly Dictionary<int, Post> posts = new Dictionary<int, Post>();
        static RigidbodyController player;
        static GameObject carCache;
        static Collider[] carColliders;
        static float collidersAt;

        internal static bool On { get { return on.On; } }

        internal static Post Of(BorderLogic border)
        {
            Post post;
            return border != null && posts.TryGetValue(border.GetInstanceID(), out post) ? post : null;
        }

        internal static void Watch(BorderLogic border)
        {
            int id = border.GetInstanceID();
            Director director = border.director != null ? border.director.GetComponent(typeof(Director)) as Director : null;
            if (director == null) { return; }
            Post post;
            if (!posts.TryGetValue(id, out post))
            {
                // A post seen for the first time starts idle: a crossing that began while the mod
                // was off has no check behind it.
                post = new Post { state = State.Idle, satBefore = director.isSatAtBorder };
                posts[id] = post;
            }
            // Every time, since the frame follows a town the game moves.
            post.frame = HelperBorderBoxes.Of(border);

            GameObject carObject = border.carLogic;
            if (carObject == null) { carObject = carCache; }
            if (carObject == null) { carObject = Scene.CarObject(); }
            if (carObject == null) { return; }
            RouteGenerator route = Scene.Route();

            bool sat = director.isSatAtBorder;
            bool rose = sat && !post.satBefore;
            post.satBefore = sat;
            bool checkStarted = rose && !border.borderCrossed && Nearest(border, carObject);
            if (checkStarted)
            {
                post.closePending = false;
                Log(Level.Debug, "Border zone: check started at " + border.name);
                // Where the car stopped (the direction is the post's own, HelperBorderBoxes).
                HelperBorderBoxes.Frame f = post.frame;
                if (f != null)
                {
                    Vector3 at = carObject.transform.position;
                    float carAlong, carSide;
                    BigBorderZoneRules.Local(at.x, at.z, f.gx, f.gz, f.nx, f.nz, out carAlong, out carSide);
                    Log(Level.Debug, "Border zone: the car at along " + Metres(carAlong) + " side " + Metres(carSide) + " m from the gate at the check start, "
                        + (Outside(f, at) == Edge.None ? "in the zone" : "outside the zone (" + Outside(f, at) + ")"));
                }
            }
            if (post.state == State.Checking && !border.borderCrossed && route != null) { post.openBefore = route.borderOpen; }

            if (post.frame != null)
            {
                HelperBorderBoxes.Frame f = post.frame;
                Vector3 car = carObject.transform.position;
                Edge carEdge = Outside(f, car);
                bool onFoot;
                Edge footEdge = Edge.None;
                Transform body = PlayerOnFoot(out onFoot);
                if (onFoot && body != null) { footEdge = Outside(f, body.position); }

                State before = post.state;
                Who who;
                Edge edge;
                post.state = BigBorderZoneRules.Next(before, checkStarted, border.borderCrossed, carEdge, onFoot, footEdge, out who, out edge);
                if (before == State.Checking && post.state == State.Released)
                {
                    post.tookOpen = !border.isReturnBorder && post.openBefore && route != null && !route.borderOpen;
                }
                if (post.state != before)
                {
                    // Where the car and the player stood at the change (metres from the gate), so a
                    // re-arm can be told from the log.
                    float carAlong, carSide;
                    BigBorderZoneRules.Local(car.x, car.z, f.gx, f.gz, f.nx, f.nz, out carAlong, out carSide);
                    string at = "car at along " + Metres(carAlong) + " side " + Metres(carSide) + " m (" + (carEdge == Edge.None ? "inside" : carEdge.ToString().ToLowerInvariant()) + ")";
                    if (onFoot && body != null) { at += ", player " + (footEdge == Edge.None ? "inside" : footEdge.ToString().ToLowerInvariant()); }
                    Log(Level.Debug, "Border zone: " + border.name + " " + before + " -> " + post.state + ", " + at
                        + "; zone along " + Metres(f.MinAlong) + ".." + Metres(f.MaxAlong) + " side " + Metres(f.MinSide) + ".." + Metres(f.MaxSide));
                }
                if (who != Who.None) { Rearm(border, post, director, route, who, edge); }
            }

            if (post.closePending) { CloseWhenClear(border, post, carObject); }
        }

        static string Metres(float units) { return (units / 2.5f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }

        internal static Edge Outside(HelperBorderBoxes.Frame f, Vector3 at)
        {
            return BigBorderZoneRules.Outside(at.x, at.z, f.gx, f.gz, f.nx, f.nz, f.MinAlong, f.MaxAlong, f.MinSide, f.MaxSide);
        }

        static void Rearm(BorderLogic border, Post post, Director director, RouteGenerator route, Who who, Edge edge)
        {
            StopSearch(border);
            post.lastWho = who;
            post.lastEdge = edge;
            post.rearms++;
            border.borderCrossed = false;
            border.readyToTakePapers = false;
            border.readyToTakeWallet = false;
            border.searchState = 0;
            border.bannedGoodsFound = 0;
            border.stolenGoodsFound = 0;
            director.isSatAtBorder = false;
            post.satBefore = false;
            if (post.tookOpen && route != null) { route.borderOpen = true; }
            post.tookOpen = false;
            UncleLogic uncle = Scene.Uncle();
            if (uncle != null) { uncle.restrictTalk = false; }
            HelperBorderGuard.ToPost(border, "Border zone");
            // The guard's window is clickable only while its collider is on. ActionRelay turns it
            // off when the passport is handed over and only the fine steps turn it on again;
            // PapersPlease never does, so without this the passport of the next check cannot be
            // handed over by hand.
            if (border.windowRelay != null && border.windowRelay.collider != null) { border.windowRelay.collider.enabled = true; }
            post.closePending = true;
            Log(Level.Info, "Border zone: " + (who == Who.Car ? "the car" : "the player") + " left " + border.name + " by the "
                + edge.ToString().ToLowerInvariant() + " edge, the barrier closes and the check starts again");
        }

        // A search still running when the post is re-armed (one that IgnoreArrival did not catch,
        // or the walk to the boot) would end in NoSearch, whose OpenGate opens the barrier again and
        // marks the post crossed before the restarted check.
        static void StopSearch(BorderLogic border)
        {
            border.StopCoroutine("GuardToBoot");
            border.StopCoroutine("BannedGoodsSearch");
            border.StopCoroutine("NoSearch");
        }

        // GuardArrivedAtBoot after the check (the post crossed): skipped. After a search without
        // goods the guard's target stays at the car's boot (CarLogic.bootStandingLoc), and when the
        // car moves under him (a door opened or shut shakes it) he walks into the boot's trigger
        // again; the game then searches the boot a second time and ends in NoSearch and OpenGate,
        // which lands after a re-arm and opens the barrier on its own.
        internal static bool IgnoreArrival(BorderLogic border)
        {
            if (!on.On || border == null || !border.borderCrossed || Of(border) == null) { return false; }
            Log(Level.Debug, "Border zone: the guard of " + border.name + " reached the boot again after the check, no second search");
            return true;
        }

        // The barrier closes once no part of the car is within the post's clearance of the gate.
        static void CloseWhenClear(BorderLogic border, Post post, GameObject carObject)
        {
            if (border.borderCrossed || post.state != State.Idle || post.frame == null) { post.closePending = false; return; }
            Bounds box;
            if (!CarBounds(carObject, out box)) { return; }
            if (!BigBorderZoneRules.ClearOfGate(box.min.x, box.max.x, box.min.z, box.max.z, post.frame.gx, post.frame.gz, post.frame.nx, post.frame.nz, HelperBorderTuning.ZoneCloseClearance)) { return; }
            post.closePending = false;
            Log(Level.Debug, "Border zone: the barrier of " + border.name + " closes");
            border.CloseGate();
        }

        // The check that just started belongs to this post: of all posts (a town has an outbound
        // and a homebound one) its trigger is the nearest to the car. Run only on the frame
        // Director.isSatAtBorder rises.
        static bool Nearest(BorderLogic border, GameObject carObject)
        {
            Vector3 car = carObject.transform.position;
            float own = TriggerDistance(border, car);
            foreach (BorderLogic other in Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                if ((object)other != (object)border && TriggerDistance(other, car) < own) { return false; }
            }
            return true;
        }

        static float TriggerDistance(BorderLogic border, Vector3 car)
        {
            Vector3 at = border.collider != null ? border.collider.bounds.center : border.transform.position;
            at.y = car.y;
            return Vector3.Distance(at, car);
        }

        // The car's solid colliders, gathered again every few seconds (the load on the roof rack changes).
        static bool CarBounds(GameObject carObject, out Bounds box)
        {
            if ((object)carObject != (object)carCache || carColliders == null || Time.time > collidersAt + 2f)
            {
                carCache = carObject;
                carColliders = BigBorderCloseBehind.SolidColliders(carObject);
                collidersAt = Time.time;
            }
            return BigBorderCloseBehind.CarBounds(carColliders, out box);
        }

        // The player's body while he is out of the car; onFoot false while he sits in it.
        static Transform PlayerOnFoot(out bool onFoot)
        {
            Player.Controller(ref player);
            onFoot = player != null && !player.driving && !Player.IsSat(player.seatObj);
            return player != null ? player.transform : null;
        }
    }
}
