using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Laika fan (docs/game/economy.md#laika-fan): once the uncle's story is over, a fan of the Laika
    // (a traffic driver in the Laika shopkeeper's pose) stands by the bins left of the Laika shop in
    // Berlin, looking at the shop. When the player walks up to him he offers to buy the Laika for
    // half of its value (EcoLaikaFanRules) in a line the player clicks away as any other, then asks
    // yes or no the way the uncle asks before the journey; with No dialogs for the Laika dealer the
    // line is left out. Every sale raises the Laika catalogue's part and extra prices by half
    // (EcoPartPrices.Factor multiplies Factor); the number of sales is kept in the mods' own file.
    public static class EcoLaikaFan
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.LaikaFan);
        // Sales read from the file (-1: not read yet).
        static int sales = -1;

        internal static bool On { get { return on.On; } }

        // Called from SceneStart.Attach (start of RouteGenerator.Start), so no patch site of its own.
        // The driver is always added; it reads the switch itself, so the mod acts at once.
        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.GetComponent(typeof(LaikaFanDriver)) != null) { return; }
            LaikaFanDriver driver = rg.gameObject.AddComponent(typeof(LaikaFanDriver)) as LaikaFanDriver;
            driver.Generator = rg;
        }

        internal static int Sales
        {
            get
            {
                if (sales < 0) { sales = ReadSales(); }
                return sales;
            }
        }

        // The factor on the catalogue's part and extra prices (1 with no sale).
        internal static decimal Factor()
        {
            return EcoLaikaFanRules.Factor(Sales);
        }

        // The sales file; the debug console build keeps its own (EcoLaikaFanRules.DebugFileName).
        internal static string FilePath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName);
#if DEV_CONSOLE
                return Path.Combine(dir, EcoLaikaFanRules.DebugFileName);
#else
                return Path.Combine(dir, EcoLaikaFanRules.FileName);
#endif
            }
        }

        static int ReadSales()
        {
            try
            {
                string path = FilePath;
                return File.Exists(path) ? EcoLaikaFanRules.ParseSales(File.ReadAllText(path, Encoding.UTF8)) : 0;
            }
            catch (Exception e)
            {
                Log(Level.Warn, "Laika fan: sales file not read: " + e.Message);
                return 0;
            }
        }

        internal static void WriteSales(int n)
        {
            string path = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            FileUtil.WriteAtomic(path, new UTF8Encoding(false).GetBytes(EcoLaikaFanRules.FormatSales(n)));
            sales = Math.Max(0, n);
        }

        internal static void ClearSales()
        {
            string path = FilePath;
            if (File.Exists(path)) { File.Delete(path); }
            sales = 0;
        }

        internal static bool StoryFinished()
        {
            UncleLogic uncle = Scene.Uncle();
            return uncle != null && uncle.uncleGoneForever;
        }
    }

    // On the RouteGenerator object (with the Director). Once a second it puts the fan into the
    // current start area (the scene's own, or the one spawned when the player drives home) while
    // the mod is on and the story is over, and removes him otherwise. Every frame it starts the
    // offer when the player walks up.
    public class LaikaFanDriver : MonoBehaviour
    {
        internal static LaikaFanDriver Instance;

        // As the uncle's question before the journey (Scene1_Logic.Update): asked within 5 units,
        // asked again only after the player went further than 6.5 units away.
        internal const float AskRange = 5f;
        internal const float LeaveRange = 6.5f;

        // Talking: his line is being typed; Waiting: it is typed and waits for the click.
        internal enum Phase { Idle, Declined, Talking, Waiting, Asking }

        public RouteGenerator Generator;
        // Debug console: stand before the story's end.
        internal bool Forced { get; set; }
        internal GameObject Fan;
        internal Phase State = Phase.Idle;
        internal EcoLaikaFanRules.Offer Offer;
        internal string LastSale = "";

        int fanFor;
        Transform head;
        float nextCheck;
        float releaseAt = -1f;
        float askAt = -1f;
        bool textDone;
        const float BubbleGone = 0.3f;
        RigidbodyController player;
        readonly LaikaFanQuestion question = new LaikaFanQuestion();

        void Awake() { Instance = this; }

        void OnDestroy()
        {
            if (State == Phase.Asking) { question.Close(); }
            if (Instance == this) { Instance = null; }
        }

        void Update()
        {
            // Real time: the question stops the game's clock.
            float now = Time.realtimeSinceStartup;
            if (releaseAt >= 0f && now >= releaseAt) { releaseAt = -1f; LaikaFanTalk.ReleaseInput(); }
            if (now >= nextCheck)
            {
                nextCheck = now + 1f;
                try { Stand(); }
                catch (Exception e) { Log(Level.Error, "Laika fan: " + e); }
            }
            if (Fan == null) { return; }
            if (State == Phase.Asking) { question.Refresh(); return; }
            if (State == Phase.Talking)
            {
                if (textDone) { LaikaFanTalk.ClickIcon(this); State = Phase.Waiting; }
                return;
            }
            if (State == Phase.Waiting)
            {
                // The bubble shrinks away in 0.2 s of game time (Director.BubbleOff), which the
                // question would freeze half done, so the question comes a little later.
                if (askAt < 0f)
                {
                    if (LaikaFanTalk.Clicked()) { LaikaFanTalk.Clear(this); askAt = now + BubbleGone; }
                }
                else if (now >= askAt) { askAt = -1f; AskNow(); }
                return;
            }
            Vector3 p;
            if (!PlayerAt(out p)) { return; }
            float d = Flat(Fan.transform.position - p).magnitude;
            if (State == Phase.Declined)
            {
                if (d > LeaveRange) { State = Phase.Idle; }
                return;
            }
            if (d < AskRange && CanTalk()) { Talk(); }
        }

        // The Laika building of the start area nearest the player (Scene.NearestHome: the scene's
        // own, or the one spawned when the player drives home, which becomes
        // RouteGenerator.startingEnvironment only at the next sleep there) while the fan should
        // stand there, else null. A start area exists only at route level 0 or 1.
        Transform Place()
        {
            if (!EcoLaikaFan.On || (!Forced && !EcoLaikaFan.StoryFinished())) { return null; }
            if (Generator == null || Generator.routeLevel > 1) { return null; }
            HomeLogic home = Scene.NearestHome();
            GameObject start = home != null ? home.transform.root.gameObject : null;
            if (start == null || !start.name.StartsWith("StartingArea", StringComparison.Ordinal)) { return null; }
            return start.transform.Find("LaikaStartBuilding");
        }

        void Stand()
        {
            // Not while he talks or asks.
            if (State == Phase.Talking || State == Phase.Waiting || State == Phase.Asking) { return; }
            Transform building = Place();
            if (building == null)
            {
                if (Fan != null) { Remove(); }
                return;
            }
            if (Fan != null && fanFor == building.GetInstanceID()) { return; }
            if (Fan != null) { Remove(); }
            string note;
            Fan = LaikaFanFigure.Spawn(building, Generator, this, out head, out note);
            fanFor = building.GetInstanceID();
            State = Phase.Idle;
            Log(Level.Info, Fan != null ? "Laika fan: standing in " + building.root.name + note : "Laika fan: not placed: " + note);
        }

        void Remove()
        {
            if (Fan != null) { UnityEngine.Object.Destroy(Fan); }
            Fan = null;
            fanFor = 0;
            State = Phase.Idle;
        }

        bool PlayerAt(out Vector3 p)
        {
            p = Vector3.zero;
            if (Player.Controller(ref player) == null) { return false; }
            p = player.transform.position;
            return true;
        }

        // Not in the car, not in the pause menu, and no other dialog line open (every line sets
        // DragRigidbody.inputRestrict until its end).
        bool CanTalk()
        {
            if (Time.timeScale < 1f || player == null || player.isSat) { return false; }
            return !LaikaFanTalk.InputRestricted();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // The offer: the car's value now; with no offer he stays silent until the player has
        // walked away.
        internal string Talk()
        {
            if (Fan == null) { return "no fan"; }
            string error;
            Offer = LaikaFanValue.Compute(out error);
            if (Offer == null || Offer.Price <= 0)
            {
                State = Phase.Declined;
                string why = Offer == null ? error : "nothing but original parts";
                Log(Level.Debug, "Laika fan: no offer (" + why + ")");
                return "no offer: " + why;
            }
            Log(Level.Info, "Laika fan: offers " + Offer.Price + " (value " + Offer.Value + ", cargo " + Offer.CargoCount + ")");
            // No dialogs for the Laika dealer leaves his line out; the question names the price.
            if (QolNoDialogs.Off(QolNoDialogs.LaikaDealer))
            {
                AskNow();
                return State == Phase.Asking ? "asks " + Offer.Price + " (line left out: No dialogs)" : "no question panel";
            }
            string line = EcoLaikaFanRules.OfferText(Offer.Price);
            if (!LaikaFanTalk.Say(this, head != null ? head : Fan.transform, line, Fan))
            {
                State = Phase.Declined;
                return "no speech bubble";
            }
            textDone = false;
            askAt = -1f;
            State = Phase.Talking;
            return "offers " + Offer.Price;
        }

        // The typewriter's TextFinished, relayed by the fan's LaikaFanVoice.
        internal void TextDone() { textDone = true; }

        void AskNow()
        {
            if (question.Open(EcoLaikaFanRules.QuestionText(Offer.Price), Answer)) { State = Phase.Asking; return; }
            Log(Level.Warn, "Laika fan: no question panel");
            LaikaFanTalk.Clear(this);
            releaseAt = Time.realtimeSinceStartup + 0.5f;
            State = Phase.Declined;
        }

        // The answer to the open question (the panel's buttons or the debug console).
        internal string Answer(bool yes)
        {
            if (State != Phase.Asking) { return "no open question"; }
            question.Close();
            LaikaFanTalk.Clear(this);
            State = Phase.Declined;
            if (!yes)
            {
                // As the game's StopInputRestrict: interaction comes back half a second after the line.
                releaseAt = Time.realtimeSinceStartup + 0.5f;
                Log(Level.Info, "Laika fan: declined");
                return "declined";
            }
            // The sale keeps the input restricted until the reload (or gives it back if it fails).
            releaseAt = -1f;
            LastSale = LaikaFanSale.Sell(Offer);
            Log(Level.Info, "Laika fan: " + LastSale);
            return LastSale;
        }

        // The fan's place for the debug console.
        internal Transform Head { get { return head; } }
    }

    // On the fan's root object: the receiver of the typewriter's messages (DialogueStuffs.StartTypeText
    // sends StopInputRestrictStopper to its target, TypeText sends TextFinished at the end), and the
    // stand pose once the pose source's animator runs.
    public class LaikaFanVoice : MonoBehaviour
    {
        public LaikaFanDriver Driver;

        void Start()
        {
            Animator animator = GetComponentInChildren(typeof(Animator)) as Animator;
            // The shopkeeper's controller stands while "driving" is false (LaikaBuilding.Start).
            if (animator != null && animator.runtimeAnimatorController != null) { animator.SetBool("driving", false); }
        }

        void TextFinished()
        {
            if (Driver != null) { Driver.TextDone(); }
        }

        void StopInputRestrictStopper() { }
    }

    // The fan's figure: the body of the traffic cars' driver (NPCDriver_01 of the AI car prefabs,
    // RouteGenerator.aiCarPrefabs) in the standing pose of the Laika shopkeeper of the same building
    // (Laika_Driver_02, present but inactive in Berlin unless the shop is open). Both have the same
    // skeleton, bone for bone with the same names and bind rotations, the driver's at half the bone
    // lengths. The driver's own controller knows only the seated pose, and the shopkeeper's clips
    // are Generic and write the bones' local positions too, so on the driver they would double every
    // bone's length. So a hidden copy of the shopkeeper plays his controller (MaleNPC, standing while
    // "driving" is false) and LaikaFanPose carries his bone rotations over to the driver's body.
    internal static class LaikaFanFigure
    {
        // Place in the Laika building's own space (LaikaStartBuilding, scale 2, turned 180°, its shop
        // front the plane x = 6.9 from z -9 to 2): left of the shop seen from the street, in front of
        // the two bins (x 12.4 to 14.8, z -12.7 to -14.0) on the shop's side.
        internal static readonly Vector3 Spot = new Vector3(13.4f, 0f, -11.6f);
        const string TellerName = "Laika_Driver_02";
        const string DriverName = "NPCDriver_01";

        internal static GameObject Spawn(Transform building, RouteGenerator rg, LaikaFanDriver driver, out Transform head, out string note)
        {
            head = null;
            note = "";
            Transform template = building.Find(TellerName);
            if (template == null) { note = "no " + TellerName + " in " + building.name; return null; }
            Transform model = DriverModel(rg);
            if (model == null) { note = "no " + DriverName + " in the AI car prefabs"; return null; }
            Vector3 spot = building.TransformPoint(Spot);
            spot.y = Ground(spot, null);
            // Facing the shop front (the building's +z from the spot); the figures look along their
            // own +z (behind the counter the shopkeeper faces the customers, the building's +x).
            Vector3 shop = building.TransformDirection(Vector3.forward);
            shop.y = 0f;
            var fan = new GameObject("NJM_LaikaFan");
            fan.SetActive(false);
            fan.transform.position = spot;
            fan.transform.rotation = Quaternion.LookRotation(shop.normalized, Vector3.up);
            fan.transform.parent = building;

            // The pose source: the shopkeeper at his own size, hidden; his Animator runs on while
            // hidden (its culling mode stops it with no visible renderer).
            GameObject source = (GameObject)UnityEngine.Object.Instantiate(template.gameObject);
            source.name = "NJM_LaikaFanPose";
            Attach(source.transform, fan.transform, template.lossyScale.y);
            foreach (Component r in source.GetComponentsInChildren(typeof(Renderer), true)) { ((Renderer)r).enabled = false; }
            Animator animator = source.GetComponent(typeof(Animator)) as Animator;
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            source.SetActive(true);

            // The body: the traffic driver at his size in the cars, without his Animator.
            GameObject body = (GameObject)UnityEngine.Object.Instantiate(model.gameObject);
            body.name = "NJM_LaikaFanBody";
            Animator own = body.GetComponent(typeof(Animator)) as Animator;
            if (own != null) { own.enabled = false; UnityEngine.Object.Destroy(own); }
            Attach(body.transform, fan.transform, model.localScale.y);
            body.SetActive(true);

            LaikaFanPose pose = fan.AddComponent(typeof(LaikaFanPose)) as LaikaFanPose;
            string mapped = pose.Bind(source.transform, body.transform);
            LaikaFanVoice voice = fan.AddComponent(typeof(LaikaFanVoice)) as LaikaFanVoice;
            voice.Driver = driver;
            Collider(fan);
            fan.SetActive(true);
            head = FindDeep(body.transform, "Head");
            note += " at " + spot.x.ToString("0.0") + ", " + spot.y.ToString("0.0") + ", " + spot.z.ToString("0.0") + ", " + mapped;
            return fan;
        }

        static void Attach(Transform child, Transform parent, float scale)
        {
            child.parent = parent;
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.Euler(0f, LaikaFanPose.Yaw, 0f);
            child.localScale = Vector3.one * scale;
        }

        // The driver figure of the first AI car prefab that has one (the prefab itself, in its
        // stored T-pose).
        static Transform DriverModel(RouteGenerator rg)
        {
            if (rg == null || rg.aiCarPrefabs == null) { return null; }
            foreach (GameObject car in rg.aiCarPrefabs)
            {
                Transform t = car != null ? FindDeep(car.transform, DriverName) : null;
                if (t != null) { return t; }
            }
            return null;
        }

        // The highest solid ground below the spot (triggers and the given object left out).
        static float Ground(Vector3 spot, Transform self)
        {
            float best = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(spot + Vector3.up * 20f, Vector3.down, 40f))
            {
                if (hit.collider.isTrigger || (self != null && hit.transform.IsChildOf(self))) { continue; }
                if (hit.point.y > best) { best = hit.point.y; }
            }
            return best == float.MinValue ? spot.y : best;
        }

        // A standing body of a person (game units, about 2.5 per metre): a capsule from the feet
        // (the root's origin) on a child of the Default layer, so that the player collides with it.
        internal const float BodyHeight = 4.5f;
        internal const float BodyRadius = 1f;

        static void Collider(GameObject fan)
        {
            var body = new GameObject("NJM_LaikaFanCollider");
            body.layer = 0;
            body.transform.parent = fan.transform;
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one;
            CapsuleCollider capsule = body.AddComponent(typeof(CapsuleCollider)) as CapsuleCollider;
            float s = Mathf.Max(0.0001f, fan.transform.lossyScale.y);
            capsule.center = new Vector3(0f, BodyHeight / 2f / s, 0f);
            capsule.height = BodyHeight / s;
            capsule.radius = BodyRadius / s;
        }

        internal static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) { return root; }
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, name);
                if (found != null) { return found; }
            }
            return null;
        }
    }

    // On the fan's root: after the Animator each frame, every bone of the body takes the rotation of
    // the pose source's bone of the same name, and its local position scaled to the body's bone
    // lengths. Pelvis and legs keep the body's stored pose (straight legs, both feet down; the
    // shopkeeper leans on his counter with one foot raised); the upper back takes the source's
    // rotation in world space, so the upper body stands as the shopkeeper's does. Then the body is
    // moved up or down so that the lower ankle is as high above the root as in the stored pose.
    public class LaikaFanPose : MonoBehaviour
    {
        // Turn of both figures about the root's up axis (debug console; a turn to the right is
        // positive).
        internal static float Yaw = 0f;
        // False: the legs and pelvis follow the shopkeeper as well (debug console).
        internal static bool StraightLegs = true;

        static readonly string[] Held = { "Bone", "LowerBack", "L_Thigh", "L_shin", "L_shin_001", "R_Thigh", "R_Shin", "R_Shin_001", "L_FootIK", "R_FootIK", "L_KneeIK", "R_KneeIK" };
        const string Torso = "UpperBack";

        internal Transform Source, Body;
        Transform[] src, dst;
        Quaternion[] bindRot;
        Vector3[] bindPos;
        bool[] held;
        bool[] world;
        float ratio = 0.5f;
        Transform leftAnkle, rightAnkle;
        float bindAnkle;

        // Pairs the bones by name (the root bones by their place: the first child named JawBone...);
        // the body is in its stored pose here.
        internal string Bind(Transform source, Transform body)
        {
            Source = source;
            Body = body;
            var byName = new Dictionary<string, Transform>();
            foreach (Component c in source.GetComponentsInChildren(typeof(Transform), true))
            {
                Transform t = (Transform)c;
                if (t != source && !byName.ContainsKey(t.name)) { byName[t.name] = t; }
            }
            Transform srcRoot = RootBone(source), dstRoot = RootBone(body);
            var s = new List<Transform>();
            var d = new List<Transform>();
            foreach (Component c in body.GetComponentsInChildren(typeof(Transform), true))
            {
                Transform t = (Transform)c;
                if (t == body || t.GetComponent(typeof(Renderer)) != null) { continue; }
                Transform match;
                if (t == dstRoot) { match = srcRoot; }
                else if (!byName.TryGetValue(t.name, out match)) { continue; }
                if (match == null) { continue; }
                s.Add(match);
                d.Add(t);
            }
            src = s.ToArray();
            dst = d.ToArray();
            bindRot = new Quaternion[dst.Length];
            bindPos = new Vector3[dst.Length];
            held = new bool[dst.Length];
            world = new bool[dst.Length];
            for (int i = 0; i < dst.Length; i++)
            {
                bindRot[i] = dst[i].localRotation;
                bindPos[i] = dst[i].localPosition;
                held[i] = Array.IndexOf(Held, dst[i].name) >= 0;
                world[i] = dst[i].name == Torso;
                if (dst[i].name == "LowerBack" && src[i].localPosition.sqrMagnitude > 1e-8f)
                {
                    ratio = dst[i].localPosition.magnitude / src[i].localPosition.magnitude;
                }
            }
            leftAnkle = LaikaFanFigure.FindDeep(body, "L_shin_001");
            rightAnkle = LaikaFanFigure.FindDeep(body, "R_Shin_001");
            bindAnkle = LowerAnkle();
            return dst.Length + " bones, length ratio " + ratio.ToString("0.###");
        }

        static Transform RootBone(Transform figure)
        {
            foreach (Transform child in figure)
            {
                if (child.name.StartsWith("JawBone", StringComparison.Ordinal)) { return child; }
            }
            return null;
        }

        // The lower ankle's height above the root, in the root's space.
        float LowerAnkle()
        {
            if (leftAnkle == null || rightAnkle == null) { return 0f; }
            return Mathf.Min(transform.InverseTransformPoint(leftAnkle.position).y, transform.InverseTransformPoint(rightAnkle.position).y);
        }

        // Both figures turned by Yaw (after a change from the debug console).
        internal void Turn()
        {
            Quaternion q = Quaternion.Euler(0f, Yaw, 0f);
            if (Source != null) { Source.localRotation = q; }
            if (Body != null) { Body.localRotation = q; }
        }

        void LateUpdate()
        {
            if (dst == null || Body == null || Source == null) { return; }
            Body.localPosition = Vector3.zero;
            // Parents come before their children (GetComponentsInChildren is depth first), so a
            // world rotation is set after its parent's.
            for (int i = 0; i < dst.Length; i++)
            {
                if (src[i] == null || dst[i] == null) { continue; }
                if (StraightLegs && held[i])
                {
                    dst[i].localRotation = bindRot[i];
                    dst[i].localPosition = bindPos[i];
                }
                else if (StraightLegs && world[i])
                {
                    dst[i].rotation = src[i].rotation;
                    dst[i].localPosition = src[i].localPosition * ratio;
                }
                else
                {
                    dst[i].localRotation = src[i].localRotation;
                    dst[i].localPosition = src[i].localPosition * ratio;
                }
            }
            Body.localPosition = new Vector3(0f, bindAnkle - LowerAnkle(), 0f);
        }

        // The pose source's renderers on or off (debug console: compare both figures).
        internal void ShowSource(bool on)
        {
            if (Source == null) { return; }
            foreach (Component r in Source.GetComponentsInChildren(typeof(Renderer), true)) { ((Renderer)r).enabled = on; }
        }

        // Ankle heights above the root (debug console).
        internal string Feet()
        {
            if (leftAnkle == null || rightAnkle == null) { return "no ankle bones"; }
            return "ankles left " + transform.InverseTransformPoint(leftAnkle.position).y.ToString("0.000")
                + " right " + transform.InverseTransformPoint(rightAnkle.position).y.ToString("0.000")
                + " (stored pose " + bindAnkle.ToString("0.000") + "), body raised " + Body.localPosition.y.ToString("0.000")
                + ", yaw " + Yaw.ToString("0") + ", legs " + (StraightLegs ? "straight" : "posed") + ", ratio " + ratio.ToString("0.###");
        }
    }

    // The fan's speech bubble: the game's shared bubble and typewriter (Director.BubbleOn,
    // DialogueStuffs.StartTypeText), as every speaker uses them; cleared as Scene1_Logic.ClearDialogue
    // clears the uncle's lines.
    internal static class LaikaFanTalk
    {
        // The bubble's name line: the name with his level (EcoLaikaFanRules.NameText).
        internal static string Name { get { return EcoLaikaFanRules.NameText(EcoLaikaFan.Sales); } }

        static DragRigidbody Hands()
        {
            Camera cam = Camera.main;
            return cam != null ? cam.GetComponent(typeof(DragRigidbody)) as DragRigidbody : null;
        }

        internal static bool InputRestricted()
        {
            DragRigidbody hands = Hands();
            return hands != null && hands.inputRestrict;
        }

        internal static void RestrictInput()
        {
            DragRigidbody hands = Hands();
            if (hands != null) { hands.inputRestrict = true; }
        }

        internal static void ReleaseInput()
        {
            DragRigidbody hands = Hands();
            if (hands != null) { hands.inputRestrict = false; }
        }

        static DialogueStuffs Stuffs(Component at, out Director director)
        {
            director = at.GetComponent(typeof(Director)) as Director;
            return director != null && director.dialogueHolder != null ? director.dialogueHolder.GetComponent(typeof(DialogueStuffs)) as DialogueStuffs : null;
        }

        internal static bool Say(Component at, Transform mouth, string line, GameObject speaker)
        {
            Director director;
            DialogueStuffs stuffs = Stuffs(at, out director);
            if (stuffs == null) { return false; }
            // Any name key; the name is set right after (TypeText writes it when it starts).
            director.BubbleOn(mouth, "ui_name_06");
            stuffs._name = Name;
            stuffs.word = line;
            stuffs.StartTypeText(speaker);
            return true;
        }

        // The game's click icon below a typed line (as every speaker shows it before waiting).
        internal static void ClickIcon(Component at)
        {
            Director director;
            DialogueStuffs stuffs = Stuffs(at, out director);
            if (stuffs != null) { stuffs.LeftClickAnim(); }
        }

        // The click that ends a typed line, polled as the game's speakers poll it (Fire1 or the two
        // dialog keys of the key binding page, mainMenu.assignedInputStrings 16 and 17), through
        // Auto dialogs; not in the pause menu.
        internal static bool Clicked()
        {
            if (Time.timeScale < 1f) { return false; }
            bool clicked = Input.GetButtonDown("Fire1");
            Camera cam = Camera.main;
            mainMenu menu = cam != null ? cam.GetComponent(typeof(mainMenu)) as mainMenu : null;
            string[] keys = menu != null ? menu.assignedInputStrings : null;
            if (!clicked && keys != null && keys.Length > 17)
            {
                clicked = Key(keys[16]) || Key(keys[17]);
            }
            return QolAutoDialogs.Click(clicked);
        }

        static bool Key(string name)
        {
            if (string.IsNullOrEmpty(name)) { return false; }
            try { return Input.GetKeyDown(name); }
            catch (ArgumentException) { return false; }
        }

        internal static void Clear(Component at)
        {
            Director director;
            DialogueStuffs stuffs = Stuffs(at, out director);
            if (stuffs == null) { return; }
            UILabel label = director.dialogueHolder.GetComponent(typeof(UILabel)) as UILabel;
            if (label != null) { label.text = string.Empty; }
            UILabel name = stuffs._nameHolder != null ? stuffs._nameHolder.GetComponent(typeof(UILabel)) as UILabel : null;
            if (name != null) { name.text = string.Empty; }
            stuffs.LeftClickAnimStop();
            director.BubbleOff();
            stuffs.StopTypeText();
            stuffs.word = string.Empty;
        }
    }

    // The yes/no question: a clone of the uncle's question before the journey (mainMenu.pauseUI[15],
    // "UI Root/UncleStuff": the label "Restart" and the buttons "Accept" and "Back", whose UIButton
    // calls Scene1_Logic.UncleJoinJourney or UncleDontJoinJourney). The clone's buttons answer the
    // fan instead, and it stops the game the same way: Time.timeScale 0, both MouseLooks off, the
    // cursor free, the pause menu blocked; the answer undoes it as UncleJoinJourney does.
    internal sealed class LaikaFanQuestion
    {
        const int UncleQuestion = 15;
        GameObject panel;
        UILabel text, yes, no;
        string line = "";
        mainMenu menu;
        Action<bool> answer;

        internal bool Open(string offer, Func<bool, string> onAnswer)
        {
            answer = b => onAnswer(b);
            if (panel == null && !Build()) { return false; }
            line = offer;
            Texts();
            panel.SetActive(true);
            menu.restrictPause = true;
            Time.timeScale = 0f;
            Look(false);
            menu.lockCursor = false;
            Screen.lockCursor = false;
            return true;
        }

        internal void Close()
        {
            if (panel != null) { panel.SetActive(false); }
            if (menu == null) { return; }
            Time.timeScale = 1f;
            Look(true);
            menu.lockCursor = true;
            Screen.lockCursor = true;
            menu.restrictPause = false;
        }

        // The texts again every frame the panel is shown, in case a script of the cloned widgets
        // writes its own.
        internal void Refresh()
        {
            if (panel != null && panel.activeSelf) { Texts(); }
        }

        void Texts()
        {
            if (text != null && text.text != line) { text.text = line; }
            if (yes != null && yes.text != "Yes") { yes.text = "Yes"; }
            if (no != null && no.text != "No") { no.text = "No"; }
        }

        void Look(bool on)
        {
            Camera cam = Camera.main;
            if (cam == null) { return; }
            MouseLook look = cam.GetComponent(typeof(MouseLook)) as MouseLook;
            if (look != null) { look.enabled = on; }
            MouseLook body = cam.transform.parent != null ? cam.transform.parent.GetComponent(typeof(MouseLook)) as MouseLook : null;
            if (body != null) { body.enabled = on; }
        }

        bool Build()
        {
            menu = UnityEngine.Object.FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (menu == null || menu.pauseUI == null || menu.pauseUI.Length <= UncleQuestion || menu.pauseUI[UncleQuestion] == null) { return false; }
            Transform template = menu.pauseUI[UncleQuestion].transform;
            if (template.name != "UncleStuff") { Log(Level.Warn, "Laika fan: question template is " + template.name); }
            panel = MenuKit.Clone(template, template.parent);
            panel.name = "NJM_LaikaFanQuestion";
            MenuKit.StripTree(panel);
            Transform label = MenuKit.Child(panel.transform, "Restart");
            Transform accept = MenuKit.Child(panel.transform, "Accept");
            Transform back = MenuKit.Child(panel.transform, "Back");
            text = label != null ? label.GetComponent(typeof(UILabel)) as UILabel : null;
            yes = accept != null ? accept.GetComponentInChildren(typeof(UILabel)) as UILabel : null;
            no = back != null ? back.GetComponentInChildren(typeof(UILabel)) as UILabel : null;
            if (text != null) { text.supportEncoding = false; }
            if (accept != null) { MenuClick.On(accept.gameObject).Clicked = () => answer(true); }
            if (back != null) { MenuClick.On(back.gameObject).Clicked = () => answer(false); }
            panel.SetActive(false);
            Log(Level.Debug, "Laika fan: question built (label " + (text != null) + ", yes " + (accept != null) + ", no " + (back != null) + ")");
            return accept != null && back != null;
        }
    }

    // The car's value to the fan: the seven installed parts (CarPerformance) and the fitted extras
    // (ExtraUpgrades, the replacement door by CarPerformance.carDoorRepaired), priced from the
    // catalogue prefabs in memory; the cargo is what lies in the boot's and the roof rack's slots.
    internal static class LaikaFanValue
    {
        internal static EcoLaikaFanRules.Offer Compute(out string error)
        {
            error = null;
            GameObject car = Scene.CarObject();
            CarPerformance perf = car != null ? car.GetComponent(typeof(CarPerformance)) as CarPerformance : null;
            ExtraUpgrades up = car != null ? car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades : null;
            if (perf == null || up == null) { error = "no car"; return null; }
            var items = new List<EcoLaikaFanRules.Item>();
            Part(items, "engine", perf.installedEngine);
            Part(items, "ignition coil", perf.installedIgnitionCoil);
            Part(items, "fuel tank", perf.installedFuelTank);
            Part(items, "carburettor", perf.installedCarburettor);
            Part(items, "air filter", perf.installedAirFilter);
            Part(items, "water tank", perf.waterTankObj);
            Part(items, "battery", perf.installedBattery);
            ExtraPrices prices = ExtraPrices.Find();
            if (up.roofRackInstalled) { items.Add(EcoLaikaFanRules.ExtraItem("roof rack", prices.ById(0))); }
            if (up.bullBarInstalled) { items.Add(EcoLaikaFanRules.ExtraItem("bull bar", prices.ById(1))); }
            if (up.mudGuardsInstalled) { items.Add(EcoLaikaFanRules.ExtraItem("mud guards", prices.ById(2))); }
            if (up.dashUIInstalled) { items.Add(EcoLaikaFanRules.ExtraItem("digital dash", prices.ById(3))); }
            if (up.lightRackInstalled) { items.Add(EcoLaikaFanRules.ExtraItem("light rack", prices.ById(4))); }
            if (up.toolRackInstalled && up.toolRackLevel > 0)
            {
                items.Add(EcoLaikaFanRules.ExtraItem("tool rack level " + up.toolRackLevel, EcoLaikaFanRules.ToolRackPrice(up.toolRackLevel, prices.ToolRack)));
            }
            if (perf.carDoorRepaired) { items.Add(EcoLaikaFanRules.ExtraItem("replacement door", prices.Door)); }
            CarLogic logic = car.GetComponent(typeof(CarLogic)) as CarLogic;
            int cargo = logic == null ? 0 : Cargo(logic.bootInventory) + Cargo(logic.roofInventory);
            return EcoLaikaFanRules.Build(items, cargo);
        }

        static void Part(List<EcoLaikaFanRules.Item> items, string name, GameObject part)
        {
            if (part == null) { return; }
            EngineComponent ec = part.GetComponent(typeof(EngineComponent)) as EngineComponent;
            ObjectPickup pickup = part.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (ec == null || pickup == null) { return; }
            // originalSellValue is the prefab's sell value, taken at the part's start; the field
            // sellValue follows the condition only when the game shows its price.
            float original = pickup.originalSellValue > 0f ? pickup.originalSellValue : pickup.sellValue;
            items.Add(EcoLaikaFanRules.Part(name, ec.loadID, original, ec.condition, ec.durability));
        }

        // The items in a car inventory's slots (InventoryLogic: the single slots, the larger slot
        // classes slot<WxHxD>, the four wheel holders); a basket counts once with what it holds.
        internal static int Cargo(GameObject inventory)
        {
            InventoryLogic logic = inventory != null ? inventory.GetComponent(typeof(InventoryLogic)) as InventoryLogic : null;
            if (logic == null) { return 0; }
            int n = 0;
            foreach (GameObject slot in Slots(logic)) { if (slot != null) { n += slot.transform.childCount; } }
            return n;
        }

        internal static IEnumerable<GameObject> Slots(InventoryLogic logic)
        {
            foreach (FieldInfo field in typeof(InventoryLogic).GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (field.FieldType == typeof(GameObject[]) && (field.Name == "inventorySlots" || field.Name.StartsWith("slot", StringComparison.Ordinal)))
                {
                    GameObject[] slots = field.GetValue(logic) as GameObject[];
                    if (slots == null) { continue; }
                    foreach (GameObject slot in slots) { yield return slot; }
                }
                else if (field.FieldType == typeof(GameObject) && field.Name.StartsWith("wheelHolder", StringComparison.Ordinal))
                {
                    yield return field.GetValue(logic) as GameObject;
                }
            }
        }

        // The catalogue prices (ObjectPickup.buyValue) of the extras, from every catalogue page in
        // memory: ExtraComponent.componentID 0 to 4 (roof rack, bull bar, mud guards, digital dash,
        // light rack), the tool rack's three levels (the base prefab, then the page's
        // prefabExtrasUpgradeLvls 0 and 1), and the replacement door (FixDoorScript.isReplacementDoor).
        internal sealed class ExtraPrices
        {
            readonly float[] byId = new float[5];
            internal readonly float[] ToolRack = new float[3];
            internal float Door;

            internal float ById(int id) { return byId[id]; }

            internal static ExtraPrices Find()
            {
                var p = new ExtraPrices();
                foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(EngineComponentsCataloguePage)))
                {
                    EngineComponentsCataloguePage page = o as EngineComponentsCataloguePage;
                    if (page == null) { continue; }
                    p.Take(page.prefabExtras);
                    p.Take(page.prefabExtrasSelected);
                    List<GameObject> levels = page.prefabExtrasUpgradeLvls;
                    if (levels != null && levels.Count >= 2)
                    {
                        if (p.ToolRack[1] <= 0f) { p.ToolRack[1] = BuyValue(levels[0]); }
                        if (p.ToolRack[2] <= 0f) { p.ToolRack[2] = BuyValue(levels[1]); }
                    }
                }
                return p;
            }

            void Take(List<GameObject> list)
            {
                if (list == null) { return; }
                foreach (GameObject prefab in list)
                {
                    if (prefab == null) { continue; }
                    float price = BuyValue(prefab);
                    if (price <= 0f) { continue; }
                    FixDoorScript door = prefab.GetComponent(typeof(FixDoorScript)) as FixDoorScript;
                    if (door != null && door.isReplacementDoor) { Door = price; continue; }
                    if (prefab.transform.name == HelperLaikaCatalogue.ToolRack) { ToolRack[0] = price; continue; }
                    ExtraComponent extra = prefab.GetComponent(typeof(ExtraComponent)) as ExtraComponent;
                    if (extra != null && extra.componentID >= 0 && extra.componentID < byId.Length && byId[extra.componentID] <= 0f) { byId[extra.componentID] = price; }
                }
            }

            static float BuyValue(GameObject prefab)
            {
                ObjectPickup pickup = prefab != null ? prefab.GetComponent(typeof(ObjectPickup)) as ObjectPickup : null;
                return pickup != null ? pickup.buyValue : 0f;
            }
        }
    }

    // The sale: the game's eyelids close (as mainMenu.RestartDemo closes them, with the game's
    // "loading" text), then the offer is paid into the wallet, the cargo of the boot and the roof
    // rack is taken out, the game saves as at night (mainMenu.SaveData(0)), the car's keys are
    // rewritten to a fresh Laika (EcoLaikaFanRules.ResetKeys), the sale is counted, and the scene
    // is loaded again. The player wakes at home as after any load there, and the starter parts
    // and tyres to rebuild the car with are the game's own objects in the home cabinets
    // (StartingArea/LaikaStartBuilding/SparePartsCabinet and SpareTyresFuelStorage, which hold a
    // full set at every load of the start area). The payment is in the wallet before the save,
    // the keys are rewritten after it, so the reload reads both.
    internal static class LaikaFanSale
    {
        const float CloseSeconds = 1f;
        static bool running;

        internal static string Sell(EcoLaikaFanRules.Offer offer)
        {
            if (offer == null || offer.Price <= 0) { return "no offer"; }
            if (running) { return "a sale is running"; }
            LaikaFanDriver driver = LaikaFanDriver.Instance;
            mainMenu menu = UnityEngine.Object.FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (driver == null || menu == null) { return "no game scene"; }
            running = true;
            driver.StartCoroutine(Run(offer, menu));
            return "sold for " + offer.Price + ": eyes close, save, reset, reload";
        }

        static IEnumerator Run(EcoLaikaFanRules.Offer offer, mainMenu menu)
        {
            LaikaFanTalk.RestrictInput();
            Time.timeScale = 1f;
            Vector3 top = menu.topEyeLid != null ? menu.topEyeLid.transform.localPosition : Vector3.zero;
            Vector3 bottom = menu.bottomEyeLid != null ? menu.bottomEyeLid.transform.localPosition : Vector3.zero;
            if (menu.topEyeLid != null) { iTween.MoveTo(menu.topEyeLid, iTween.Hash("y", 0.5f, "time", CloseSeconds, "islocal", true, "easetype", "easeoutbounce")); }
            if (menu.bottomEyeLid != null) { iTween.MoveTo(menu.bottomEyeLid, iTween.Hash("y", -0.5f, "time", CloseSeconds, "islocal", true, "easetype", "easeoutbounce")); }
            if (menu.loadingText != null)
            {
                menu.loadingText.SetActive(true);
                TweenAlpha.Begin(menu.loadingText, 0.5f, 1f);
            }
            float until = Time.realtimeSinceStartup + CloseSeconds + 0.1f;
            while (Time.realtimeSinceStartup < until) { yield return null; }
            string error = Execute(offer, menu);
            if (error == null) { yield break; }
            // Nothing was reset: the eyes open again.
            running = false;
            Log(Level.Error, "Laika fan: sale failed: " + error);
            if (menu.topEyeLid != null) { iTween.MoveTo(menu.topEyeLid, iTween.Hash("y", top.y, "time", CloseSeconds, "islocal", true)); }
            if (menu.bottomEyeLid != null) { iTween.MoveTo(menu.bottomEyeLid, iTween.Hash("y", bottom.y, "time", CloseSeconds, "islocal", true)); }
            if (menu.loadingText != null) { menu.loadingText.SetActive(false); }
            LaikaFanTalk.ReleaseInput();
        }

        static string Execute(EcoLaikaFanRules.Offer offer, mainMenu menu)
        {
            Director director = menu.director != null ? menu.director.GetComponent(typeof(Director)) as Director : null;
            Wallet wallet = director != null && director.wallet != null ? director.wallet.GetComponent(typeof(Wallet)) as Wallet : null;
            if (wallet == null) { return "no wallet"; }
            int before = wallet.totalWealth;
            wallet.totalWealth = before + offer.Price;
            director.totalWealth = wallet.totalWealth;
            int cleared = ClearCargo();
            try { menu.SaveData(0); }
            catch (Exception e)
            {
                wallet.totalWealth = before;
                director.totalWealth = before;
                return "save: " + e.Message;
            }
            // From here the save holds the payment; the reset goes on whatever happens.
            int changed = 0;
            foreach (EcoLaikaFanRules.KeyChange k in EcoLaikaFanRules.ResetKeys())
            {
                try
                {
                    switch (k.Op)
                    {
                        case EcoLaikaFanRules.KeyOp.Int: ES2.Save(k.Value, k.Key); changed++; break;
                        case EcoLaikaFanRules.KeyOp.Bool: ES2.Save(k.Value != 0, k.Key); changed++; break;
                        default: if (ES2.Exists(k.Key)) { ES2.Delete(k.Key); changed++; } break;
                    }
                }
                catch (Exception e) { Log(Level.Error, "Laika fan: key " + k.Key + ": " + e.Message); }
            }
            try { EcoLaikaFan.WriteSales(EcoLaikaFan.Sales + 1); }
            catch (Exception e) { Log(Level.Error, "Laika fan: sales file: " + e.Message); }
            Log(Level.Info, "Laika fan: sold for " + offer.Price + ", money " + before + " -> " + wallet.totalWealth + ", " + cleared + " cargo items removed, " + changed + " save keys reset, sales " + EcoLaikaFan.Sales + "; reloading");
            Application.LoadLevel(Application.loadedLevel);
            return null;
        }

        // Takes every item out of the slots of the boot and the roof rack (out of its slot first, so
        // the save that follows in the same frame no longer finds it) and destroys it.
        static int ClearCargo()
        {
            GameObject car = Scene.CarObject();
            CarLogic logic = car != null ? car.GetComponent(typeof(CarLogic)) as CarLogic : null;
            if (logic == null) { return 0; }
            int n = 0;
            foreach (GameObject inventory in new[] { logic.bootInventory, logic.roofInventory })
            {
                InventoryLogic inv = inventory != null ? inventory.GetComponent(typeof(InventoryLogic)) as InventoryLogic : null;
                if (inv == null) { continue; }
                foreach (GameObject slot in LaikaFanValue.Slots(inv))
                {
                    if (slot == null) { continue; }
                    for (int i = slot.transform.childCount - 1; i >= 0; i--)
                    {
                        Transform item = slot.transform.GetChild(i);
                        item.parent = null;
                        UnityEngine.Object.Destroy(item.gameObject);
                        n++;
                    }
                }
            }
            return n;
        }
    }
}
