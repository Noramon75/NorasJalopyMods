using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Laika driver (QoL > Car): the game's own driver figure sits in the driver's seat
    // of the player's car, hands in his lap, and on the steering wheel while the player drives.
    // "in the car" shows him while the player sits in the car, "third person" only while the
    // view from behind the car (Camera views) is shown as well. He appears one second after the
    // player sat down, once the game's getting-in movement is over, and disappears at once when
    // the player gets up. Hidden means his renderers are off; the Animator keeps running, so he is in pose when he appears.
    //
    // The car (FrameHolder) carries an inactive figure Laika_Driver (Animator with the controller
    // MaleNPC, which has only standing idles). Its skeleton is the uncle's, bone for bone, except
    // that the root bone is called JawBone_001 instead of JawBone. The clips are Generic and bind
    // to bones by path, so the root bone is renamed to JawBone and the figure gets the uncle's
    // controller in its state Uncle_car_Stationary_idle (the uncle seated in the stopped car,
    // hands in his lap). The uncle sits in the passenger seat placed at UncleCarTransform (a child
    // of Frame, with the clip's own offset to the seat); the figure gets the same placement moved
    // by the distance from R_Seat to L_Seat, then sideways so that its pelvis is above L_Seat (the
    // uncle's pose leaves it about 0.12 FrameHolder units towards the middle).
    // The uncle's legs are posed for the passenger side; on the driver's side a leg can pass
    // through the steering wheel, so after the Animator a thigh that would cross the wheel's disc
    // is turned down about the car's right axis until thigh and shin pass below the rim (in both
    // poses, so the legs do not change when the player starts driving).
    // While the player drives, the arms are bent onto the rim of the steering wheel by a two-bone
    // solve after the Animator (upper arm, forearm, wrist): left hand at ten, right hand at two
    // o'clock, elbows down and out; the rest of the body keeps the seated pose. The left arm is
    // solved onto the rim, and its hand from the seated pose fits it; the right arm, down to the
    // finger and thumb bones (the thumb hangs from the forearm in this skeleton), is then made its
    // mirror image across the car's middle plane (the wheel is symmetric to it). A mirrored frame
    // is turned proper again by flipping one axis; how a right bone's axes relate to the mirrored
    // left bone's is taken once from the skinned mesh's bind pose, which is symmetric. The
    // shoulders of the seated pose are not symmetric to the wheel, so the right arm is then
    // solved again to put its wrist at the mirror image of the left wrist (across the wheel's
    // middle plane), and the hand, fingers, and thumb get back their mirrored orientation. (The traffic
    // drivers' wheel pose, LadaDriver, fits the same skeleton at half size, but it raises the knees
    // and arms towards the first-person camera and is made for the Lada's wheel.)
    // The figure stays a child of FrameHolder (positive scale); Frame below it is mirrored.
    public static class QolLaikaDriver
    {
        const string GameScene = "Scn2_CheckpointBravo";

        // From SceneStart.Attach (start of RouteGenerator.Start).
        internal static void Attach()
        {
            string mode = Settings.Value(ModKeys.LaikaDriver);
            if (mode != "thirdperson" && mode != "seated") { return; }
            if (Application.loadedLevelName != GameScene) { return; }
            GameObject car = Scene.CarObject();
            Transform frame = car == null ? null : car.transform;
            // Frame < TweenHolder < FrameHolder.
            Transform holder = frame != null && frame.parent != null ? frame.parent.parent : null;
            if (holder == null) { Log(Level.Warn, "laika driver: no car found"); return; }
            if (holder.GetComponent(typeof(LaikaDriverSeat)) != null) { return; }
            LaikaDriverSeat seat = holder.gameObject.AddComponent(typeof(LaikaDriverSeat)) as LaikaDriverSeat;
            seat.Init(holder, frame, mode == "thirdperson");
        }

        internal static void Report(Level level, string text)
        {
            Log(level, "Laika driver: " + text);
        }
    }

    // On FrameHolder: finds the figure and the uncle's controller (retried until the scene has
    // them), seats the figure, and switches its arms with the driving mode.
    public class LaikaDriverSeat : MonoBehaviour
    {
        const string DriverName = "Laika_Driver";
        const string LapState = "Uncle_car_Stationary_idle";
        const string LapRoot = "JawBone";
        const float RetryInterval = 1f;
        const int MaxTries = 30;
        // Frames after a pose change before the bones are measured.
        const int SettleFrames = 3;
        // Seconds after sitting down before the figure appears (the game's getting-in movement).
        const float ShowDelay = 1f;
        // Grip points on the rim: angle above the horizontal, and the share of the wheel mesh's
        // largest extent at the middle of the rim (game 1.0: the mesh is a flat ring around its
        // origin, outer radius 1.11, most rim vertices at 1.07 mesh units).
        internal static float GripAngle = 30f;
        const float RimShare = 0.96f;
        // The wrist stays this share of the hand's length short of the rim, towards the shoulder,
        // so that the rim lies under the palm and the knuckles and the fingers close around it
        // (with the fingers curled, Curl): from 0.9 on the rim went through the fingers, at 0.7
        // and less the finger tips stood out past it. The debug console's "driver short" sets it
        // for trying.
        internal static float WristShort = 0.8f;
        // Clearance of a leg below the rim, as a share of the rim's radius, and the most a thigh is
        // turned down.
        const float LegClearance = 0.15f;
        const float MaxLegTurn = 30f;

        Transform holder;
        Transform frame;
        bool thirdPersonOnly;
        Renderer[] renderers;
        // Head and hair (the helmet): hidden in the first-person view, where the camera sits in
        // the driver's place and looking back would show only the inside of the helmet.
        bool[] isHead;
        bool shown;
        bool shownThird;
        float seatedSince = -1f;
        Transform driver;
        Transform rootBone;
        Transform pelvis;
        Animator animator;
        // The neck bone (with the head below it), shrunk to nothing in the first-person view, so
        // neither head nor neck stands up from the shoulders there; its scale as the model has it.
        Transform neck;
        Vector3 neckScale;
        bool neckShrunk;
        RuntimeAnimatorController lapController;
        RigidbodyController player;
        Vector3 lapPosition;
        Quaternion lapRotation;
        // Arms: upper arm, forearm, hand (the left forearm bone is called L_HandIK).
        Transform[] leftArm;
        // The thumbs hang from the forearms in this skeleton, not from the hands; their resting
        // place on the forearm, since the hand's twist moves them.
        Transform leftThumb;
        Transform rightThumb;
        Vector3 leftThumbRest;
        Vector3 rightThumbRest;
        Transform[] rightArm;
        // Mirrored right arm: left and right bones in parent-first order, and per pair the turn from
        // the mirrored left bone's frame to the right bone's own (from the bind pose).
        Transform[] mirrorLeft;
        Transform[] mirrorRight;
        Quaternion[] mirrorFix;
        // Legs: thigh, knee (shin bone), ankle.
        Transform[] leftLeg;
        Transform[] rightLeg;
        Transform wheel;
        // Rim radius in world units.
        float rim;
        bool lapPelvisKnown;
        bool ready;
        bool reportAfterSettle;
        int pose = -1;
        int settle;
        int tries;
        float nextTry;

        public void Init(Transform holder, Transform frame, bool thirdPersonOnly)
        {
            this.holder = holder;
            this.frame = frame;
            this.thirdPersonOnly = thirdPersonOnly;
        }

        void Update()
        {
            try { Tick(); }
            catch (System.Exception e) { Log(Level.Error, "laika driver: " + e.Message); enabled = false; }
        }

        void Tick()
        {
            if (!ready)
            {
                if (Time.time < nextTry) { return; }
                nextTry = Time.time + RetryInterval;
                tries++;
                ready = Setup(tries >= MaxTries);
                if (!ready && tries >= MaxTries) { enabled = false; }
                return;
            }
            if (!lapPelvisKnown) { return; }
            bool seated = Seated();
            if (!seated) { seatedSince = -1f; }
            else if (seatedSince < 0f) { seatedSince = Time.time; }
            bool third = GfxThirdPerson.Active;
            bool show = seated && Time.time - seatedSince >= ShowDelay && (!thirdPersonOnly || third);
            if (show != shown) { Show(show, third); QolLaikaDriver.Report(Level.Info, show ? "shown" : "hidden"); }
            else if (show && third != shownThird) { Show(true, third); }
            int wanted = player != null && player.driving ? 1 : 0;
            if (wanted != pose) { SetPose(wanted); }
        }

        // The first bone below the given one whose name contains the text (any case).
        static Transform Bone(Transform from, string text)
        {
            if (from == null) { return null; }
            foreach (Transform child in from)
            {
                if (child.name.ToLowerInvariant().IndexOf(text, System.StringComparison.Ordinal) >= 0) { return child; }
                Transform found = Bone(child, text);
                if (found != null) { return found; }
            }
            return null;
        }

        // The player sits in a seat of this car, or drives it.
        bool Seated()
        {
            if (Player.Controller(ref player) == null) { return false; }
            if (player.driving) { return true; }
            GameObject seat = player.seatObj;
            return seat != null && seat.transform.IsChildOf(holder) && Player.IsSat(seat);
        }

        void Show(bool show, bool third)
        {
            shown = show;
            shownThird = third;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) { renderers[i].enabled = show && (third || !isHead[i]); }
            }
        }

        bool Setup(bool last)
        {
            if (driver == null) { driver = holder.Find(DriverName); }
            if (driver == null) { QolLaikaDriver.Report(Level.Warn, "no figure " + DriverName + " in the car"); enabled = false; return false; }
            if (lapController == null) { lapController = UncleController(); }
            if (lapController == null)
            {
                if (last) { QolLaikaDriver.Report(Level.Warn, "the uncle's animations were not found"); }
                return false;
            }

            Transform uncleSeat = frame.Find("UncleCarTransform");
            Transform left = frame.Find("L_Seat");
            Transform right = frame.Find("R_Seat");
            rootBone = driver.Find("JawBone_001");
            pelvis = rootBone == null ? null : rootBone.Find("Bone/LowerBack");
            animator = driver.GetComponent(typeof(Animator)) as Animator;
            neck = Bone(pelvis, "neck") ?? Bone(pelvis, "head");
            if (neck != null) { neckScale = neck.localScale; }
            if (uncleSeat == null || left == null || right == null || pelvis == null || animator == null)
            {
                QolLaikaDriver.Report(Level.Warn, "car or figure parts missing (uncle seat " + (uncleSeat != null) + ", seats " + (left != null) + "/" + (right != null) + ", skeleton " + (pelvis != null) + ", animator " + (animator != null) + ")");
                enabled = false;
                return false;
            }

            // The uncle's placement, moved from the passenger's to the driver's seat (FrameHolder space).
            Vector3 shift = holder.InverseTransformPoint(left.position) - holder.InverseTransformPoint(right.position);
            lapPosition = holder.InverseTransformPoint(uncleSeat.position) + shift;
            lapRotation = Quaternion.Inverse(holder.rotation) * uncleSeat.rotation;
            leftArm = Chain(pelvis, "UpperBack/L_Arm", "UpperBack/L_Arm/L_HandIK", "UpperBack/L_Arm/L_HandIK/L_Hand");
            rightArm = Chain(pelvis, "UpperBack/R_Arm", "UpperBack/R_Arm/R_ForeArm", "UpperBack/R_Arm/R_ForeArm/R_Hand");
            leftThumb = pelvis.Find("UpperBack/L_Arm/L_HandIK/L_ThumbKnuckle");
            rightThumb = pelvis.Find("UpperBack/R_Arm/R_ForeArm/R_ThumbKnuckle");
            if (leftThumb != null) { leftThumbRest = leftThumb.localPosition; }
            if (rightThumb != null) { rightThumbRest = rightThumb.localPosition; }
            PrepareMirror();
            leftLeg = Chain(pelvis, "L_Thigh", "L_Thigh/L_shin", "L_Thigh/L_shin/L_shin_001");
            rightLeg = Chain(pelvis, "R_Thigh", "R_Thigh/R_Shin", "R_Thigh/R_Shin/R_Shin_001");
            CarLogic car = frame.GetComponent(typeof(CarLogic)) as CarLogic;
            wheel = car == null ? null : car.steeringWheel;
            rim = wheel == null ? 0f : RimRadius(wheel);

            // The figure's own scripts stay off; only its Animator runs.
            string scripts = "";
            foreach (Component c in driver.GetComponents(typeof(MonoBehaviour)))
            {
                scripts += c.GetType().Name + " ";
                ((MonoBehaviour)c).enabled = false;
            }
            animator.applyRootMotion = false;
            // Hidden figures keep animating, so the pose is ready when he appears.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Component[] found = driver.GetComponentsInChildren(typeof(Renderer), true);
            renderers = new Renderer[found.Length];
            isHead = new bool[found.Length];
            for (int i = 0; i < found.Length; i++)
            {
                renderers[i] = (Renderer)found[i];
                renderers[i].enabled = false;
                string n = renderers[i].name.ToLowerInvariant();
                isHead[i] = n.IndexOf("head", System.StringComparison.Ordinal) >= 0 || n.IndexOf("hair", System.StringComparison.Ordinal) >= 0;
            }
            driver.gameObject.SetActive(true);
            Log(Level.Info, "laika driver: figure found (scripts off: " + scripts + "), animations " + lapController.name + ", right arm mirrored " + (mirrorLeft != null) + ", seat at " + lapPosition + ", shift " + shift + ", neck " + (neck == null ? "-" : neck.name));
            rootBone.name = LapRoot;
            animator.runtimeAnimatorController = lapController;
            animator.Rebind();
            animator.Play(LapState, 0, 0f);
            driver.localRotation = lapRotation;
            driver.localPosition = lapPosition;
            SetPose(0);
            return true;
        }

        // 0 hands in the lap, 1 hands on the steering wheel; the arms follow in LateUpdate.
        void SetPose(int wanted)
        {
            pose = wanted;
            settle = SettleFrames;
            reportAfterSettle = true;
        }

        // Debug console (driver arm): 1 hides the left arm, 2 the right one, 0 none.
        internal static int HiddenArm = 0;
        Vector3 armScale = Vector3.one;
        int armHidden;

        void HideArm()
        {
            if (leftArm == null || rightArm == null) { return; }
            if (armHidden != 0 && armHidden != HiddenArm) { (armHidden == 1 ? leftArm : rightArm)[0].localScale = armScale; armHidden = 0; }
            if (HiddenArm == 0 || armHidden == HiddenArm) { if (armHidden != 0) { (armHidden == 1 ? leftArm : rightArm)[0].localScale = Vector3.zero; } return; }
            Transform upper = (HiddenArm == 1 ? leftArm : rightArm)[0];
            armScale = upper.localScale;
            upper.localScale = Vector3.zero;
            armHidden = HiddenArm;
        }

        // After the Animator: the arms onto the wheel while driving, and the first placement onto
        // the seat once the seated pose has been applied.
        void LateUpdate()
        {
            if (!ready) { return; }
            bool shrink = shown && !shownThird && neck != null;
            if (shrink) { neck.localScale = Vector3.zero; }
            else if (neckShrunk) { neck.localScale = neckScale; }
            neckShrunk = shrink;
            if (shown && wheel != null && rim > 0f)
            {
                ClearWheel(leftLeg);
                ClearWheel(rightLeg);
            }
            if (shown && pose == 1 && wheel != null && rim > 0f)
            {
                Grip(leftArm, -1f);
                if (mirrorLeft != null) { MirrorRightArm(); }
                else { Grip(rightArm, 1f); }
            }
            // After the solve, which reads both arms (the right one mirrors the left).
            HideArm();
            if (settle <= 0 || --settle > 0) { return; }
            Vector3 hips = holder.InverseTransformPoint(pelvis.position);
            if (pose == 0 && !lapPelvisKnown)
            {
                // Sideways onto the driver's seat (FrameHolder x).
                Transform seat = frame.Find("L_Seat");
                float dx = holder.InverseTransformPoint(seat.position).x - hips.x;
                lapPosition.x += dx;
                driver.localPosition = lapPosition;
                lapPelvisKnown = true;
                settle = SettleFrames;
                return;
            }
            if (reportAfterSettle)
            {
                reportAfterSettle = false;
                Describe(pose == 0 ? "Lap" : "Wheel");
            }
        }

        // Where the pose puts the body, in FrameHolder space, for checking it against the seat
        // and the steering wheel.
        void Describe(string topic)
        {
            CarLogic car = frame.GetComponent(typeof(CarLogic)) as CarLogic;
            Transform head = pelvis.Find("UpperBack/Neck/Head");
            Transform leftHand = pelvis.Find("UpperBack/L_Arm/L_HandIK/L_Hand");
            Transform rightHand = pelvis.Find("UpperBack/R_Arm/R_ForeArm/R_Hand");
            Transform seat = frame.Find("L_Seat");
            string arms = leftArm == null || rightArm == null ? "-" : (leftArm[1].position - leftArm[0].position).magnitude.ToString("0.000") + "+" + (leftArm[2].position - leftArm[1].position).magnitude.ToString("0.000")
                + " / " + (rightArm[1].position - rightArm[0].position).magnitude.ToString("0.000") + "+" + (rightArm[2].position - rightArm[1].position).magnitude.ToString("0.000");
            QolLaikaDriver.Report(Level.Debug, topic.ToLowerInvariant() + " pose: pelvis " + At(pelvis) + ", head " + At(head) + ", hands " + At(leftHand) + " " + At(rightHand)
                + "; seat " + At(seat) + ", steering wheel " + At(car == null ? null : car.steeringWheel) + ", rim " + rim.ToString("0.000") + ", arms " + arms
                + (wheel == null ? "" : ", grips " + AtPoint(GripPoint(-1f, 0f)) + " " + AtPoint(GripPoint(1f, 0f)))
                + ", knees " + At(leftLeg == null ? null : leftLeg[1]) + " " + At(rightLeg == null ? null : rightLeg[1])
                + ", leg turns " + leftTurn.ToString("0.0") + " " + rightTurn.ToString("0.0")
                + ", bone scale thigh " + Size(pelvis.Find("L_Thigh")) + " upper arm " + Size(leftArm == null ? null : leftArm[0]));
        }

        // Debug console (driver pose): the steering wheel (pivot, the middle of its drawn mesh,
        // its axis), the grip points, and per arm shoulder, elbow, wrist, and finger tip, in
        // FrameHolder space, with the wrist's distance to its grip point.
        internal string PoseReport()
        {
            if (wheel == null || leftArm == null || rightArm == null) { return "driver: no wheel or arms"; }
            Renderer r = wheel.GetComponentInChildren(typeof(Renderer)) as Renderer;
            var sb = new System.Text.StringBuilder();
            sb.Append("wheel pivot ").Append(At(wheel)).Append(", drawn middle ").Append(r == null ? "-" : AtPoint(r.bounds.center))
              .Append(", axis ").Append(holder.InverseTransformDirection(wheel.forward).ToString("F2")).Append(", rim ").Append(rim.ToString("0.000")).Append(", pose ").Append(pose);
            sb.Append("\nsettings: grip ").Append(GripAngle).Append(", short ").Append(WristShort).Append(", curl ").Append(CurlKnuckle).Append(" ").Append(CurlFinger)
              .Append(", twist ").Append(HandTwist).Append(", elbow ").Append(ElbowTurn).Append(", thumb ").Append(ThumbKnuckle).Append(" ").Append(ThumbJoint);
            for (int s = 0; s < 2; s++)
            {
                Transform[] arm = s == 0 ? leftArm : rightArm;
                Vector3 grip = GripPoint(s == 0 ? -1f : 1f, 0f);
                Transform tip = arm[2];
                while (tip.childCount > 0) { tip = tip.GetChild(tip.childCount - 1); }
                sb.Append("\n").Append(s == 0 ? "left" : "right").Append(": grip ").Append(AtPoint(grip)).Append(", shoulder ").Append(At(arm[0])).Append(", elbow ").Append(At(arm[1]))
                  .Append(", wrist ").Append(At(arm[2])).Append(", tip ").Append(At(tip)).Append(" (").Append(tip.name).Append(")")
                  .Append(", wrist to grip ").Append((holder.InverseTransformPoint(arm[2].position) - holder.InverseTransformPoint(grip)).ToString("F3"));
            }
            return sb.ToString();
        }

        string At(Transform t)
        {
            return t == null ? "-" : AtPoint(t.position);
        }

        string AtPoint(Vector3 world)
        {
            Vector3 p = holder.InverseTransformPoint(world);
            return "(" + p.x.ToString("0.00") + ", " + p.y.ToString("0.00") + ", " + p.z.ToString("0.00") + ")";
        }

        static string Size(Transform t)
        {
            return t == null ? "-" : t.lossyScale.x.ToString("0.000");
        }

        static Transform[] Chain(Transform from, string upper, string lower, string end)
        {
            Transform a = from.Find(upper), b = from.Find(lower), c = from.Find(end);
            return a == null || b == null || c == null ? null : new[] { a, b, c };
        }

        // The wheel turns about its forward axis; the rim is the largest extent across it.
        static float RimRadius(Transform wheel)
        {
            MeshFilter mf = wheel.GetComponent(typeof(MeshFilter)) as MeshFilter;
            if (mf == null || mf.sharedMesh == null) { mf = wheel.GetComponentInChildren(typeof(MeshFilter)) as MeshFilter; }
            if (mf == null || mf.sharedMesh == null) { return 0f; }
            Vector3 e = mf.sharedMesh.bounds.extents;
            Vector3 s = mf.transform.lossyScale;
            return Mathf.Max(Mathf.Abs(e.x * s.x), Mathf.Abs(e.y * s.y)) * RimShare;
        }

        // A point on the rim on the side (-1 left, 1 right) at GripAngle above the horizontal,
        // moved outwards by out (world units). The car's right and up are used, not the wheel's
        // own axes, so the hands stay put while the wheel turns.
        Vector3 GripPoint(float side, float outwards)
        {
            Vector3 axis = wheel.forward;
            Vector3 right = (holder.right - Vector3.Project(holder.right, axis)).normalized;
            Vector3 up = (holder.up - Vector3.Project(holder.up, axis)).normalized;
            float a = GripAngle * Mathf.Deg2Rad;
            Vector3 radial = right * (side * Mathf.Cos(a)) + up * Mathf.Sin(a);
            return wheel.position + radial * (rim + outwards);
        }

        float leftTurn;
        float rightTurn;

        // Turns the thigh down until the leg passes below the rim where it crosses the wheel's
        // plane (a few rounds, since the turn moves the crossing point).
        void ClearWheel(Transform[] leg)
        {
            if (leg == null) { return; }
            Vector3 n = wheel.forward;
            Vector3 c = wheel.position;
            Vector3 up = (holder.up - Vector3.Project(holder.up, n)).normalized;
            float outer = rim / RimShare;
            float clear = outer * (1f + LegClearance);
            float turned = 0f;
            for (int round = 0; round < 4; round++)
            {
                float excess = 0f;
                Vector3 at = Vector3.zero;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 a = leg[i].position, b = leg[i + 1].position;
                    float da = Vector3.Dot(a - c, n), db = Vector3.Dot(b - c, n);
                    if (da * db > 0f || Mathf.Approximately(da, db)) { continue; }
                    Vector3 q = a + (b - a) * (da / (da - db));
                    Vector3 radial = (q - c) - n * Vector3.Dot(q - c, n);
                    if (radial.magnitude > clear) { continue; }
                    float e = Vector3.Dot(radial, up) + clear;
                    if (e > excess) { excess = e; at = q; }
                }
                if (excess <= 0f) { break; }
                float reach = (at - leg[0].position).magnitude;
                if (reach < 1e-4f) { break; }
                float angle = Mathf.Min(excess / reach * Mathf.Rad2Deg, MaxLegTurn - turned);
                if (angle <= 0f) { break; }
                leg[0].rotation = Quaternion.AngleAxis(angle, holder.right) * leg[0].rotation;
                turned += angle;
            }
            if (leg == leftLeg) { leftTurn = turned; } else { rightTurn = turned; }
        }

        // Bends the arm so that the wrist sits just short of the rim (the hand then lies on it).
        void Grip(Transform[] arm, float side)
        {
            if (arm == null) { return; }
            Transform knuckle = arm[2].childCount > 0 ? arm[2].GetChild(0) : null;
            float hand = knuckle == null ? 0f : (knuckle.position - arm[2].position).magnitude;
            Vector3 onRim = GripPoint(side, 0f);
            Vector3 target = onRim + (arm[0].position - onRim).normalized * (hand * WristShort);
            Vector3 pole = -holder.up + holder.right * (side * 0.5f);
            if (ElbowTurn != 0f) { pole = TurnElbow(arm[0].position, target, pole, side); }
            Reach(arm[0], arm[1], arm[2], target, pole);
            Transform thumb = side < 0f ? leftThumb : rightThumb;
            if (thumb != null) { thumb.localPosition = side < 0f ? leftThumbRest : rightThumbRest; }
            // The hand turned about the wheel's axis at the wrist (counterclockwise as the driver
            // sees it for a positive angle), the thumb with it; the right hand gets the mirror
            // image (MirrorRightArm).
            if (HandTwist != 0f)
            {
                Quaternion q = Quaternion.AngleAxis(HandTwist, wheel.forward);
                arm[2].rotation = q * arm[2].rotation;
                if (thumb != null)
                {
                    thumb.position = arm[2].position + q * (thumb.position - arm[2].position);
                    thumb.rotation = q * thumb.rotation;
                }
            }
            Curl(knuckle, onRim);
            CurlThumb(thumb, onRim);
        }

        // Thumb bent at its two joints about the rim's tangent at the grip, towards the rim for
        // positive angles (degrees): turned with the hand it already lies along the rim, so it
        // closes only slightly at the knuckle. The debug console's "driver thumb" sets them for
        // trying.
        internal static float ThumbKnuckle = 1f;
        internal static float ThumbJoint = 0f;

        void CurlThumb(Transform thumb, Vector3 onRim)
        {
            if (thumb == null || thumb.childCount == 0 || (ThumbKnuckle == 0f && ThumbJoint == 0f)) { return; }
            Transform joint = thumb.GetChild(0);
            Vector3 axis = wheel.forward;
            Vector3 radial = onRim - wheel.position;
            radial -= Vector3.Project(radial, axis);
            Vector3 tangent = Vector3.Cross(axis, radial).normalized;
            // Which way closes: the one a small turn at the knuckle brings the tip nearer the rim.
            // The tip is taken one segment past the last bone (it has no child).
            Quaternion k0 = thumb.rotation;
            float near = 0f;
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? 1f : -1f;
                thumb.rotation = Quaternion.AngleAxis(sign * 10f, tangent) * k0;
                Vector3 tip = joint.position + (joint.position - thumb.position);
                float d = (tip - onRim).sqrMagnitude;
                near = i == 0 ? d : (d < near ? -1f : 1f);
            }
            Quaternion j0 = Quaternion.Inverse(k0) * joint.rotation;
            thumb.rotation = Quaternion.AngleAxis(near * ThumbKnuckle, tangent) * k0;
            joint.rotation = Quaternion.AngleAxis(near * ThumbJoint, tangent) * (thumb.rotation * j0);
        }

        // Degrees the hand is turned about the wheel's axis at the wrist: clockwise by 10 as the
        // driver sees it, so that the palm follows the rim's curve instead of crossing it. The
        // debug console's "driver twist" sets it for trying.
        internal static float HandTwist = -10f;

        // Degrees the elbow is turned about the line from the shoulder to the wrist, outwards
        // (away from the car's middle) for a positive angle; the wrist stays where it is. The
        // debug console's "driver elbow" sets it for trying.
        internal static float ElbowTurn = 10f;

        // The pole turned by ElbowTurn about the shoulder-wrist line; the way that moves it towards
        // the arm's side counts as outwards.
        Vector3 TurnElbow(Vector3 shoulder, Vector3 target, Vector3 pole, float side)
        {
            Vector3 dir = (target - shoulder).normalized;
            Vector3 outwards = holder.right * side;
            Vector3 plus = Quaternion.AngleAxis(1f, dir) * pole;
            float sign = Vector3.Dot(plus - pole, outwards) >= 0f ? 1f : -1f;
            return Quaternion.AngleAxis(sign * ElbowTurn, dir) * pole;
        }

        // Fingers bent around the rim: the knuckle and the finger joint turn about the rim's
        // tangent at the grip (see Curl for which way). The knuckle stays straight and the finger
        // joint alone closes over the rim: bent at the knuckle as well, the fingers stood off the
        // rim, and from about 70 degrees there their tips came up through it. Degrees; the debug
        // console's "driver curl" sets them for trying.
        internal static float CurlKnuckle = 0f;
        internal static float CurlFinger = 30f;

        void Curl(Transform knuckle, Vector3 onRim)
        {
            if (knuckle == null || knuckle.childCount == 0) { return; }
            Transform finger = knuckle.GetChild(0);
            Vector3 axis = wheel.forward;
            Vector3 radial = onRim - wheel.position;
            radial -= Vector3.Project(radial, axis);
            Vector3 tangent = Vector3.Cross(axis, radial).normalized;
            // Both ways are tried in full; the one kept leaves the finger tip nearest to the rim's
            // far side, behind it as seen from the driver and a little inwards, so the fingers close
            // around the rim instead of bending outwards. The tip is taken one finger segment past
            // the finger bone (the bone has no child).
            Vector3 behind = onRim - axis * (rim * 0.08f) - radial.normalized * (rim * 0.05f);
            Quaternion k0 = knuckle.rotation, f0 = finger.rotation;
            float best = float.MaxValue, bestSign = 1f;
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? 1f : -1f;
                knuckle.rotation = Quaternion.AngleAxis(sign * CurlKnuckle, tangent) * k0;
                finger.rotation = Quaternion.AngleAxis(sign * CurlFinger, tangent) * f0;
                Vector3 tip = finger.position + (finger.position - knuckle.position);
                float d = (tip - behind).sqrMagnitude;
                if (d < best) { best = d; bestSign = sign; }
            }
            knuckle.rotation = Quaternion.AngleAxis(bestSign * CurlKnuckle, tangent) * k0;
            finger.rotation = Quaternion.AngleAxis(bestSign * CurlFinger, tangent) * f0;
        }

        // The right arm as the mirror image of the left one (see the class comment).
        void MirrorRightArm()
        {
            int n = mirrorLeft.Length;
            for (int i = 0; i < n; i++) { mirrorRight[i].rotation = Mirror(mirrorLeft[i].rotation, holder.right) * mirrorFix[i]; }
            // The wrist onto the mirror image of the left wrist; the elbow keeps its mirrored side.
            Vector3 n0 = holder.right;
            Vector3 c = wheel.position;
            Vector3 l = leftArm[2].position;
            Vector3 target = l - n0 * (2f * Vector3.Dot(l - c, n0));
            Reach(rightArm[0], rightArm[1], rightArm[2], target, rightArm[1].position - rightArm[0].position);
            // Hand, fingers, and thumb (pairs from the forearm's children on) as mirrored above.
            for (int i = 2; i < n; i++) { mirrorRight[i].rotation = Mirror(mirrorLeft[i].rotation, holder.right) * mirrorFix[i]; }
            // The thumb's place, moved by the hand's twist, mirrored about the wrist.
            if (leftThumb != null && rightThumb != null)
            {
                rightThumb.localPosition = rightThumbRest;
                if (HandTwist != 0f) { rightThumb.position = rightArm[2].position + Reflect(leftThumb.position - leftArm[2].position, n0); }
            }
        }

        // Left and right arm bones by name, parent first.
        static readonly string[,] MirrorPairs =
        {
            { "UpperBack/L_Arm", "UpperBack/R_Arm" },
            { "UpperBack/L_Arm/L_HandIK", "UpperBack/R_Arm/R_ForeArm" },
            { "UpperBack/L_Arm/L_HandIK/L_ThumbKnuckle", "UpperBack/R_Arm/R_ForeArm/R_ThumbKnuckle" },
            { "UpperBack/L_Arm/L_HandIK/L_ThumbKnuckle/L_Thumb", "UpperBack/R_Arm/R_ForeArm/R_ThumbKnuckle/R_Thumb" },
            { "UpperBack/L_Arm/L_HandIK/L_Hand", "UpperBack/R_Arm/R_ForeArm/R_Hand" },
            { "UpperBack/L_Arm/L_HandIK/L_Hand/L_Knuckle", "UpperBack/R_Arm/R_ForeArm/R_Hand/R_Knuckle" },
            { "UpperBack/L_Arm/L_HandIK/L_Hand/L_Knuckle/L_Finger", "UpperBack/R_Arm/R_ForeArm/R_Hand/R_Knuckle/R_Finger" },
        };

        // Reads the bind pose of the bones from the skinned mesh that uses them; leaves the mirror
        // off (the right arm is then solved on its own) when anything is missing.
        void PrepareMirror()
        {
            int n = MirrorPairs.GetLength(0);
            var left = new Transform[n];
            var right = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                left[i] = pelvis.Find(MirrorPairs[i, 0]);
                right[i] = pelvis.Find(MirrorPairs[i, 1]);
                if (left[i] == null || right[i] == null) { QolLaikaDriver.Report(Level.Warn, "arm bone missing: " + MirrorPairs[i, 0]); return; }
            }
            foreach (Component c in driver.GetComponentsInChildren(typeof(SkinnedMeshRenderer), true))
            {
                SkinnedMeshRenderer skin = (SkinnedMeshRenderer)c;
                Transform[] used = skin.bones;
                Matrix4x4[] bind = skin.sharedMesh == null ? null : skin.sharedMesh.bindposes;
                if (used == null || bind == null || bind.Length != used.Length) { continue; }
                var bindLeft = new Matrix4x4[n];
                var bindRight = new Matrix4x4[n];
                bool all = true;
                for (int i = 0; i < n && all; i++)
                {
                    int l = System.Array.IndexOf(used, left[i]), r = System.Array.IndexOf(used, right[i]);
                    if (l < 0 || r < 0) { all = false; break; }
                    bindLeft[i] = bind[l].inverse;
                    bindRight[i] = bind[r].inverse;
                }
                if (!all) { continue; }
                // The model's sideways axis in mesh space: from the right to the left hand.
                Vector3 side = (Vector3)(bindLeft[4].GetColumn(3) - bindRight[4].GetColumn(3));
                if (side.sqrMagnitude < 1e-10f) { continue; }
                side.Normalize();
                var fix = new Quaternion[n];
                for (int i = 0; i < n; i++)
                {
                    fix[i] = Quaternion.Inverse(Mirror(Rotation(bindLeft[i]), side)) * Rotation(bindRight[i]);
                }
                mirrorLeft = left;
                mirrorRight = right;
                mirrorFix = fix;
                return;
            }
            QolLaikaDriver.Report(Level.Warn, "no bind pose for the arm bones");
        }

        static Quaternion Rotation(Matrix4x4 m)
        {
            return Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));
        }

        // The frame mirrored across the plane with the normal n, made proper again by flipping its
        // x axis: forward and up are mirrored, right follows from them.
        static Quaternion Mirror(Quaternion q, Vector3 n)
        {
            return Quaternion.LookRotation(Reflect(q * Vector3.forward, n), Reflect(q * Vector3.up, n));
        }

        static Vector3 Reflect(Vector3 v, Vector3 n)
        {
            return v - n * (2f * Vector3.Dot(v, n));
        }

        static Transform FirstChild(Transform t)
        {
            return t == null || t.childCount == 0 ? null : t.GetChild(0);
        }

        // Two-bone solve: the upper bone turns so that the elbow lies in the plane of shoulder,
        // target, and pole at the distance the bone lengths give, then the lower bone turns so
        // that the end reaches the target (or points at it when it is out of reach).
        static void Reach(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 pole)
        {
            Vector3 s = upper.position, e = lower.position, h = end.position;
            float a = (e - s).magnitude, b = (h - e).magnitude;
            if (a < 1e-5f || b < 1e-5f) { return; }
            Vector3 toTarget = target - s;
            if (toTarget.sqrMagnitude < 1e-10f) { return; }
            float d = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + 1e-4f, a + b - 1e-4f);
            Vector3 dir = toTarget.normalized;
            Vector3 bend = pole - Vector3.Project(pole, dir);
            if (bend.sqrMagnitude < 1e-8f) { bend = (e - s) - Vector3.Project(e - s, dir); }
            if (bend.sqrMagnitude < 1e-8f) { return; }
            bend.Normalize();
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            Vector3 elbow = s + dir * (a * cos) + bend * (a * Mathf.Sqrt(1f - cos * cos));
            upper.rotation = Quaternion.FromToRotation(e - s, elbow - s) * upper.rotation;
            e = lower.position;
            h = end.position;
            lower.rotation = Quaternion.FromToRotation(h - e, s + dir * d - e) * lower.rotation;
        }

        static RuntimeAnimatorController UncleController()
        {
            UncleLogic uncle = Scene.Uncle();
            Animator a = uncle == null ? null : uncle.GetComponent(typeof(Animator)) as Animator;
            if (a != null && a.runtimeAnimatorController != null) { return a.runtimeAnimatorController; }
            return ControllerNamed("Uncle");
        }

        static RuntimeAnimatorController ControllerNamed(string name)
        {
            foreach (Object o in Resources.FindObjectsOfTypeAll(typeof(RuntimeAnimatorController)))
            {
                if (o.name == name) { return (RuntimeAnimatorController)o; }
            }
            return null;
        }
    }
}
