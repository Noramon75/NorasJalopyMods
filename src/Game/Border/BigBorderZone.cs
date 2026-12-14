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
    // BorderLogic.Update) for every post, outbound and homebound, and keeps a box around the post
    // (HelperBorderTuning.Zone*), aligned with the driving direction through the gate, taken when a
    // check starts: from the car, which stands at the window then, to the gate. Once the post has
    // released the car, the car leaving the box backwards or to the side, or the player on foot
    // leaving it by any edge, re-arms the post; after a normal pass (the car with the player in it
    // beyond the far edge) the box stays watched, and whoever comes back into it and leaves again
    // re-arms the post too (BigBorderZoneRules.Next). There is no protection against a player who
    // walks back past the closed barrier while the car is beyond it: the car stays locked out.
    //
    // Re-arming undoes what the check left behind, so the next drive into the post's trigger runs
    // the game's own OnTriggerEnter again: borderCrossed false (OnTriggerEnter returns at once while
    // it is set), the papers and wallet requests and the search counters cleared,
    // Director.isSatAtBorder false, the uncle allowed to talk again, and on an outbound post
    // RouteGenerator.borderOpen back to true when this crossing's OpenGate took it (without it
    // OnTriggerEnter only says the border is closed). The barrier closes with the game's CloseGate
    // once the car is ZoneCloseClearance away from the gate. The guard's window is left as it is:
    // the game never turns it back either, and the next check turns it to the open position again.
    //
    // Unity calls OnTriggerEnter only when the car enters the trigger, so a car still standing in
    // it would never be checked again: once the player sits in the driver's seat, the mod calls the
    // post's OnTriggerEnter itself with the car's collider (the object tagged CarLogic, the one the
    // game's check looks for), which keeps the game's own choice between the onward, homebound, and
    // fine branches. An open driver's door is shut first (CloseDriverDoor).
    public static class BigBorderZone
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderZone);

        internal sealed class Post
        {
            internal State state;
            // The zone: the gate point and the driving direction. Measured is false while it is
            // only guessed from the post's trigger (before the first check, for the debug box).
            internal bool known, measured;
            internal float px, py, pz, nx, nz;
            // The previous Director.isSatAtBorder seen at this post, for the rising edge.
            internal bool satBefore;
            // RouteGenerator.borderOpen while the check ran, and whether OpenGate took it.
            internal bool openBefore, tookOpen;
            internal bool closePending, restartPending;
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
                // was off has no zone taken at the window.
                post = new Post { state = State.Idle, satBefore = director.isSatAtBorder };
                posts[id] = post;
                Guess(border, post);
            }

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
                Measure(border, post, carObject);
                post.closePending = false;
                post.restartPending = false;
                Log(Level.Debug, "Border zone: check started at " + border.name);
            }
            if (post.state == State.Checking && !border.borderCrossed && route != null) { post.openBefore = route.borderOpen; }

            if (post.known)
            {
                Vector3 car = carObject.transform.position;
                Edge carEdge = BigBorderZoneRules.Outside(car.x, car.z, post.px, post.pz, post.nx, post.nz,
                    HelperBorderTuning.ZoneNearEdge, HelperBorderTuning.ZoneFarEdge, HelperBorderTuning.ZoneHalfWidth);
                bool onFoot;
                Edge footEdge = Edge.None;
                Transform body = PlayerOnFoot(out onFoot);
                if (onFoot && body != null)
                {
                    Vector3 p = body.position;
                    footEdge = BigBorderZoneRules.Outside(p.x, p.z, post.px, post.pz, post.nx, post.nz,
                        HelperBorderTuning.ZoneNearEdge, HelperBorderTuning.ZoneFarEdge, HelperBorderTuning.ZoneHalfWidth);
                }

                State before = post.state;
                Who who;
                Edge edge;
                post.state = BigBorderZoneRules.Next(before, checkStarted, border.borderCrossed, carEdge, onFoot, footEdge, out who, out edge);
                if (before == State.Checking && post.state == State.Released)
                {
                    post.tookOpen = !border.isReturnBorder && post.openBefore && route != null && !route.borderOpen;
                }
                if (post.state != before) { Log(Level.Debug, "Border zone: " + border.name + " " + before + " -> " + post.state); }
                if (who != Who.None) { Rearm(border, post, director, route, who, edge); }
            }

            if (post.closePending) { CloseWhenClear(border, post, carObject); }
            if (post.restartPending && post.state == State.Idle) { Restart(border, post, director, carObject); }
#if DEV_CONSOLE
            DevBorderZone.Draw(border, post);
#endif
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
            GuardToPost(border);
            post.closePending = true;
            post.restartPending = true;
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

        // The guard back to his place, as the game's fine branches send him (Animator
        // forceStandStill off, AIFollow.target guardPostNode). After a search without goods the game
        // leaves his target at the car's boot (CarLogic.bootStandingLoc), and he notices his arrival
        // there only by walking into the boot's trigger (BootNavRelay.OnTriggerEnter ->
        // GuardArrivedAtBoot): a guard still standing in it when the check starts again never
        // arrives, and the check hangs.
        static void GuardToPost(BorderLogic border)
        {
            if (border.searchGuard == null || border.guardPostNode == null) { return; }
            AIFollow follow = border.searchGuard.GetComponent(typeof(AIFollow)) as AIFollow;
            if (follow == null) { return; }
            Animator animator = border.searchGuard.GetComponent(typeof(Animator)) as Animator;
            if (animator != null) { animator.SetBool("forceStandStill", false); }
            follow.target = border.guardPostNode;
            Log(Level.Debug, "Border zone: the guard of " + border.name + " walks back to his place");
        }

        // The barrier closes once no part of the car is near the gate.
        static void CloseWhenClear(BorderLogic border, Post post, GameObject carObject)
        {
            if (border.borderCrossed || post.state != State.Idle) { post.closePending = false; return; }
            Bounds box;
            if (!CarBounds(carObject, out box)) { return; }
            if (!BigBorderZoneRules.ClearOfGate(box.min.x, box.max.x, box.min.z, box.max.z, post.px, post.pz, post.nx, post.nz, HelperBorderTuning.ZoneCloseClearance)) { return; }
            post.closePending = false;
            Log(Level.Debug, "Border zone: the barrier of " + border.name + " closes");
            border.CloseGate();
        }

        // A re-armed post whose trigger the car never left: the check starts again once the
        // player sits in the driver's seat. A car outside the trigger is checked by the game itself
        // when it drives in (OnTriggerEnter runs in the physics step before Update, so its check
        // has set isSatAtBorder by then and this does nothing).
        static void Restart(BorderLogic border, Post post, Director director, GameObject carObject)
        {
            if (border.borderCrossed || director.isSatAtBorder || !Seated()) { return; }
            if (!NearTrigger(border, carObject)) { return; }
            Collider col = TaggedCollider(carObject);
            if (col == null) { return; }
            post.restartPending = false;
            CloseDriverDoor(carObject);
            Log(Level.Info, "Border zone: the car stands at " + border.name + ", the check starts again");
            border.OnTriggerEnter(col);
        }

        // The player came back in through the driver's door, which stays open until it is clicked
        // again. The check locks the door (CarLogic.BorderControlState) but does not close it, and an
        // open door keeps the guard from the boot. Requiring a shut door before the restart would
        // let a car with an open door pass the post unchecked, so the restart shuts it, the same
        // way as the player's click (DoorLogic.Trigger on an open door closes it; the lock only
        // stops opening).
        static void CloseDriverDoor(GameObject carObject)
        {
            CarLogic car = Scene.LogicOf(carObject);
            DoorLogic door = car == null || car.leftDoor == null ? null : car.leftDoor.GetComponent(typeof(DoorLogic)) as DoorLogic;
            if (door == null || !door.open) { return; }
            Log(Level.Debug, "Border zone: the driver's door closes for the check");
            door.StartCoroutine("Trigger");
        }

        // The zone from the car at the window to the gate.
        static void Measure(BorderLogic border, Post post, GameObject carObject)
        {
            if (border.gate == null) { return; }
            Vector3 gate = border.gate.transform.position;
            Vector3 car = carObject.transform.position;
            float nx, nz;
            if (!BigBorderCloseBehindRules.Direction(car.x, car.z, gate.x, gate.z, out nx, out nz)) { return; }
            Set(post, gate, nx, nz);
            post.measured = true;
        }

        // Before the first check: the direction from the post's trigger to the gate, for the debug
        // box only (Idle ignores the zone).
        static void Guess(BorderLogic border, Post post)
        {
            if (border.gate == null || border.collider == null) { return; }
            Vector3 gate = border.gate.transform.position;
            Vector3 from = border.collider.bounds.center;
            float nx, nz;
            if (!BigBorderCloseBehindRules.Direction(from.x, from.z, gate.x, gate.z, out nx, out nz)) { return; }
            Set(post, gate, nx, nz);
        }

        static void Set(Post post, Vector3 gate, float nx, float nz)
        {
            post.px = gate.x;
            post.py = gate.y;
            post.pz = gate.z;
            post.nx = nx;
            post.nz = nz;
            post.known = true;
        }

        // The check that just started belongs to this post: of all posts (a town has an outbound
        // and a homebound one) its trigger is the nearest to the car, within ZoneNearEdge. Run only
        // on the frame Director.isSatAtBorder rises.
        static bool Nearest(BorderLogic border, GameObject carObject)
        {
            Vector3 car = carObject.transform.position;
            float own = TriggerDistance(border, car);
            if (own > HelperBorderTuning.ZoneNearEdge) { return false; }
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

        // The car touches the post's trigger, give or take ZoneTriggerSlack.
        static bool NearTrigger(BorderLogic border, GameObject carObject)
        {
            Collider trigger = border.collider;
            if (trigger == null) { return false; }
            Bounds box;
            if (!CarBounds(carObject, out box)) { return false; }
            Bounds area = trigger.bounds;
            area.Expand(2f * HelperBorderTuning.ZoneTriggerSlack);
            return area.Intersects(box);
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

        // The collider the game's OnTriggerEnter accepts: one on an object tagged CarLogic.
        static Collider TaggedCollider(GameObject carObject)
        {
            if (carObject.collider != null) { return carObject.collider; }
            foreach (Collider c in carObject.GetComponentsInChildren(typeof(Collider)))
            {
                if (c.gameObject.tag == "CarLogic") { return c; }
            }
            return null;
        }

        static bool Seated()
        {
            Player.Controller(ref player);
            return player != null && (player.driving || Player.IsSat(player.seatObj));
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
