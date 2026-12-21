using System.Collections;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Jack lowers without a tyre (key JackOnBricks). When a bolt of a raised wheel is loosened, TyreIron
    // sets the jack's preventJackRelease flag of that wheel, and CarJack.JackDown then refuses (the
    // stuck animation) while a tyre of the jacked side is missing or has a loose bolt. With the mod
    // the jack goes down when a tyre of the side is missing and the side's fitted tyre is tight.
    //
    // The car then rests on bricks as after loading a save without that tyre: the loader
    // (CarPerformance.LoadTyreComponents) puts tyreCatalogue[0] under the hub and makes the car
    // kinematic, and fitting a tyre on that hub removes the bricks (HoldingLogic). Without a tyre the
    // hub's WheelCollider stays, so the car first settles on the lowered jack's side as on a wheel;
    // once it is still, the bricks appear under every empty hub and the car turns kinematic. Only
    // JackDown makes the car non-kinematic again, so it stays on the bricks until the side is jacked
    // up, the tyres are fitted and tight, and the jack is lowered; while any hub is empty the car is
    // put back on its bricks after every JackDown, also of the other side.
    //
    // CarLogic.LeftTyresRestricted and RightTyresRestricted, which JackDown calls, read both tyres of
    // the side without a null check and throw when one is missing (in the game too, after loading a
    // save with bricks); the mod runs them null-safe.
    public static class QolJackOnBricks
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.JackOnBricks);

        // Seconds after the jack is down before the car counts as still, and the longest wait for it.
        const float SettleStart = 0.5f;
        const float SettleMax = 4f;
        // Squared speed (units per second) under which the car counts as still.
        const float StillSquared = 0.0025f;

        // True while Down runs the game's JackDown itself.
        static bool inside;

        // Prefix of CarJack.JackDown: true skips the method. With the mod on, the game's JackDown runs
        // from here, with the jack's release flags cleared when the rule lets the jack down, so that
        // the car can be put on bricks afterwards. The flags come back afterwards: the flag of a
        // removed wheel keeps a tyre fitted later on that hub from going down with a loose bolt.
        public static bool Down(CarJack jack)
        {
            if (!on.On || inside || jack == null || jack.carLogic == null || jack.jackInstalledAt == null) { return false; }
            var logic = jack.carLogic.GetComponent(typeof(CarLogic)) as CarLogic;
            var perf = jack.carLogic.GetComponent(typeof(CarPerformance)) as CarPerformance;
            var receiver = jack.jackInstalledAt.GetComponent(typeof(CarJackReceiver)) as CarJackReceiver;
            if (logic == null || perf == null || receiver == null || (receiver.type != 1 && receiver.type != 2)) { return false; }

            bool left = receiver.type == 1;
            GameObject front = left ? perf.frontLeftTyre : perf.frontRightTyre;
            GameObject rear = left ? perf.rearLeftTyre : perf.rearRightTyre;
            bool clear = !InTutorial(jack) && QolJackOnBricksRules.Lowers(front == null, rear == null, Loose(front), Loose(rear));
            bool wasUp = jack.isJackedUp;
            bool fl = jack.preventJackReleaseFL, fr = jack.preventJackReleaseFR, rl = jack.preventJackReleaseRL, rr = jack.preventJackReleaseRR;
            if (clear)
            {
                jack.preventJackReleaseFL = jack.preventJackReleaseFR = jack.preventJackReleaseRL = jack.preventJackReleaseRR = false;
            }
            inside = true;
            try { jack.JackDown(); }
            finally
            {
                inside = false;
                if (clear)
                {
                    jack.preventJackReleaseFL = fl; jack.preventJackReleaseFR = fr; jack.preventJackReleaseRL = rl; jack.preventJackReleaseRR = rr;
                }
            }
            if (wasUp && !jack.isJackedUp && AnyMissing(perf))
            {
                if (clear) { Log(Level.Info, "Jack: lowered without a tyre, the car goes on bricks"); }
                logic.StartCoroutine(Settle(perf, Scene.Body(perf.transform)));
            }
            return true;
        }

        // The uncle's tyre tutorial is running: the jack is the tutorial's (CarJack.isTutorial) and
        // the uncle has neither finished the tyre part nor the whole tutorial. The flag alone does not
        // tell it: the garage jack at home is the tutorial's jack, and the game clears isTutorial only
        // when it is placed while Scene1_Logic.tyreTutorialFinished is set, which no save keeps; after
        // a load at home the jack stays a tutorial jack although the tutorial is over
        // (hasGivenTutorial, loaded from uncleTutorialCompleted).
        static bool InTutorial(CarJack jack)
        {
            if (!jack.isTutorial) { return false; }
            UncleLogic uncle = Scene.Uncle();
            var story = uncle == null ? null : uncle.GetComponent(typeof(Scene1_Logic)) as Scene1_Logic;
            // Without the uncle (gone after his story) there is no tutorial either.
            return story != null && !story.hasGivenTutorial && !story.tyreTutorialFinished;
        }

        // Prefixes of CarLogic.LeftTyresRestricted and RightTyresRestricted: true skips the method.
        public static bool Left(CarLogic logic) { return Restrict(logic, true); }

        public static bool Right(CarLogic logic) { return Restrict(logic, false); }

        // The game's method without its null dereference: the removal colliders of the fitted tyres go
        // off, the wheel colliders' sphere colliders and the side's axle colliders as in the game.
        static bool Restrict(CarLogic logic, bool left)
        {
            if (!on.On || logic == null) { return false; }
            var perf = logic.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return false; }
            GameObject front = left ? perf.frontLeftTyre : perf.frontRightTyre;
            GameObject rear = left ? perf.rearLeftTyre : perf.rearRightTyre;
            if (front != null && rear != null) { return false; }
            RemovalCollider(front);
            RemovalCollider(rear);
            Sphere(left ? logic.frontLeftWheelCollider : logic.frontRightWheelCollider);
            Sphere(left ? logic.rearLeftWheelCollider : logic.rearRightWheelCollider);
            int first = left ? 0 : 2;
            Axle(logic, first);
            Axle(logic, first + 1);
            return true;
        }

        static void RemovalCollider(GameObject tyre)
        {
            if (tyre == null || tyre.transform.childCount == 0) { return; }
            var box = tyre.transform.GetChild(0).GetComponent(typeof(BoxCollider)) as BoxCollider;
            if (box != null) { box.enabled = false; }
        }

        static void Sphere(GameObject wheel)
        {
            var sphere = wheel == null ? null : wheel.GetComponent(typeof(SphereCollider)) as SphereCollider;
            if (sphere != null) { sphere.enabled = true; }
        }

        static void Axle(CarLogic logic, int index)
        {
            if (logic.axleObjs == null || index >= logic.axleObjs.Length || logic.axleObjs[index] == null) { return; }
            Collider collider = logic.axleObjs[index].collider;
            if (collider != null) { collider.enabled = false; }
        }

        // As JackDown reads it: a fitted tyre without its EngineComponent or bolt counts as loose.
        static bool Loose(GameObject tyre)
        {
            if (tyre == null) { return false; }
            var part = tyre.GetComponent(typeof(EngineComponent)) as EngineComponent;
            var bolt = part == null || part.bolt == null ? null : part.bolt.GetComponent(typeof(BoltLogic)) as BoltLogic;
            return bolt == null || bolt.isLoose;
        }

        static bool AnyMissing(CarPerformance perf)
        {
            return perf.frontLeftTyre == null || perf.frontRightTyre == null || perf.rearLeftTyre == null || perf.rearRightTyre == null;
        }

        // Waits until the lowered car is still, then puts bricks under the empty hubs and makes the car
        // kinematic. Nothing happens when the car was jacked up again meanwhile (JackUp makes it
        // kinematic) or all tyres are back.
        static IEnumerator Settle(CarPerformance perf, Rigidbody body)
        {
            yield return new WaitForSeconds(SettleStart);
            float waited = SettleStart;
            while (body != null && !body.isKinematic && waited < SettleMax
                && (body.velocity.sqrMagnitude > StillSquared || body.angularVelocity.sqrMagnitude > StillSquared))
            {
                waited += Time.deltaTime;
                yield return null;
            }
            if (body == null || perf == null || body.isKinematic || !AnyMissing(perf)) { yield break; }
            if (perf.frontLeftTyre == null && perf.frontLeftBricks == null) { perf.frontLeftBricks = Bricks(perf, 1); }
            if (perf.frontRightTyre == null && perf.frontRightBricks == null) { perf.frontRightBricks = Bricks(perf, 2); }
            if (perf.rearLeftTyre == null && perf.rearLeftBricks == null) { perf.rearLeftBricks = Bricks(perf, 3); }
            if (perf.rearRightTyre == null && perf.rearRightBricks == null) { perf.rearRightBricks = Bricks(perf, 4); }
            body.isKinematic = true;
        }

        // The loader's bricks under the hub of the wheel (HoldingLogic.wheelID 1 to 4: front left,
        // front right, rear left, rear right).
        static GameObject Bricks(CarPerformance perf, int wheel)
        {
            if (perf.tyreCatalogue == null || perf.tyreCatalogue.Length == 0 || perf.tyreCatalogue[0] == null) { return null; }
            Transform hub = Hub(perf, wheel);
            if (hub == null) { return null; }
            var bricks = (GameObject)Object.Instantiate(perf.tyreCatalogue[0], perf.transform.position, perf.transform.rotation);
            bricks.transform.parent = hub;
            bricks.transform.localPosition = Vector3.zero;
            bricks.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
            bricks.transform.parent = null;
            return bricks;
        }

        static Transform Hub(CarPerformance perf, int wheel)
        {
            foreach (Component c in perf.transform.root.GetComponentsInChildren(typeof(HoldingLogic), true))
            {
                if (((HoldingLogic)c).wheelID == wheel) { return c.transform; }
            }
            return null;
        }
    }
}
