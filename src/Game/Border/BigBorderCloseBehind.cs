using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Barrier closes behind the car, a part of Hard mode's border control (docs/game/border.md).
    // The homebound posts carry the game's closeBorder trigger (about 7 m past the post), which
    // calls BorderLogic.CloseGate once the released car enters it; the outbound posts have none,
    // so their barrier stays open. Watch runs from the BorderUpdate hook (prefix of
    // BorderLogic.Update) for every post without a closeBorder child: on the frame borderCrossed
    // turns true (OpenGate released the car, which stands at the window before the gate) it
    // records the gate plane, a point at the gate and the horizontal direction from the car to
    // the gate; once every corner of the car's bounds lies more than
    // HelperBorderTuning.CloseBehindMargin beyond that plane it calls CloseGate once. The bounds
    // are the world box of the car's solid colliders (body, wheels, the load on the roof rack), a
    // box at least as large as the car, so the barrier never closes onto it.
    public static class BigBorderCloseBehind
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderCloseBehind);

        sealed class Post
        {
            internal bool crossed;
            internal bool armed;
            internal float px, pz, nx, nz;
            internal Collider[] car;
        }

        // Per post (instance id). Instance ids are unique in a game session, so posts of an earlier
        // scene never match a new one.
        static readonly Dictionary<int, Post> posts = new Dictionary<int, Post>();
        static readonly Dictionary<int, bool> ownCloser = new Dictionary<int, bool>();

        internal static bool On { get { return on.On; } }

        internal static void Watch(BorderLogic border)
        {
            int id = border.GetInstanceID();
            if (HasOwnCloser(border, id)) { return; }
            Post post;
            // A post seen for the first time takes its state without arming: a crossing that
            // started while the mod was off has no plane recorded at the window.
            if (!posts.TryGetValue(id, out post)) { post = new Post { crossed = border.borderCrossed }; posts[id] = post; }
            bool now = border.borderCrossed;
            bool rose = now && !post.crossed;
            post.crossed = now;
            if (rose) { Arm(border, post); }
            if (!post.armed) { return; }
            if (!now) { post.armed = false; return; }

            Bounds box;
            if (!CarBounds(post.car, out box)) { return; }
            if (!BigBorderCloseBehindRules.Passed(box.min.x, box.max.x, box.min.z, box.max.z, post.px, post.pz, post.nx, post.nz, HelperBorderTuning.CloseBehindMargin)) { return; }
            post.armed = false;
            post.car = null;
            Log(Level.Info, "Barrier closes behind the car: the car passed " + border.name + ", the barrier closes");
            border.CloseGate();
        }

        static bool HasOwnCloser(BorderLogic border, int id)
        {
            bool own;
            if (!ownCloser.TryGetValue(id, out own))
            {
                own = border.GetComponentInChildren(typeof(closeBorder)) != null;
                ownCloser[id] = own;
            }
            return own;
        }

        static void Arm(BorderLogic border, Post post)
        {
            GameObject carObject = border.carLogic != null ? border.carLogic : Scene.CarObject();
            if (carObject == null || border.gate == null) { return; }
            Vector3 gate = border.gate.transform.position;
            Vector3 car = carObject.transform.position;
            if (!BigBorderCloseBehindRules.Direction(car.x, car.z, gate.x, gate.z, out post.nx, out post.nz)) { return; }
            post.px = gate.x;
            post.pz = gate.z;
            post.car = SolidColliders(carObject);
            post.armed = post.car.Length > 0;
            Log(Level.Debug, "Barrier closes behind the car: " + border.name + " released, watching " + post.car.Length + " colliders of the car");
        }

        // The solid colliders below the car's rigidbody (body, wheels, the load on the roof rack);
        // also used by Border zone.
        internal static Collider[] SolidColliders(GameObject carObject)
        {
            Rigidbody body = Scene.Body(carObject.transform);
            Transform root = body != null ? body.transform : carObject.transform;
            var solid = new List<Collider>();
            foreach (Collider c in root.GetComponentsInChildren(typeof(Collider)))
            {
                if (!c.isTrigger) { solid.Add(c); }
            }
            return solid.ToArray();
        }

        // The world box of the car's enabled solid colliders; false without any.
        internal static bool CarBounds(Collider[] colliders, out Bounds box)
        {
            box = new Bounds();
            bool any = false;
            if (colliders == null) { return false; }
            foreach (Collider c in colliders)
            {
                if (c == null || !c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy) { continue; }
                if (!any) { box = c.bounds; any = true; }
                else { box.Encapsulate(c.bounds); }
            }
            return any;
        }
    }
}
