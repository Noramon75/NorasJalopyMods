using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Uncle rides along (QoL > Uncle): after the story the uncle sits in the
    // passenger seat again, and his suitcase there is hidden (docs/game/uncle.md).
    //
    // The story is over when UncleLogic.uncleGoneForever is set: in the night in Istanbul on the
    // way out, saved as uncleStoryCompleted and read back on every load (mainMenu.LoadUncleDetails).
    // After a load UncleLogic.UncleGoneForeverLogic moves the uncle far below the map and his
    // suitcase into the car (CarLogic.suitcaseHolder, on the passenger seat), where the letters can
    // be read. The mod takes part only when the flag is set within the first seconds after the scene
    // starts, so after a load of a finished story; the session of the farewell itself stays as it is.
    //
    // The uncle shown is a copy of his model: his transforms (bones included) and renderers, with
    // an Animator using his avatar and controller in the state Uncle_car_Stationary_idle (he plays it
    // in the stopped car), no scripts and no colliders. The real uncle is not touched, so none of his
    // story, dialogue, or motel code can react. The copy is a child of FrameHolder (positive scale;
    // Frame is mirrored) at Frame/UncleCarTransform, where the game seats him (as for the Laika
    // driver). The player can sit only in the driver's seat, so it never needs to give way.
    public static class QolUncleRidesAlong
    {
        const string GameScene = "Scn2_CheckpointBravo";

        // From SceneStart.Attach (start of RouteGenerator.Start).
        internal static void Attach()
        {
            if (!Settings.On(ModKeys.UncleRidesAlong)) { return; }
            if (Application.loadedLevelName != GameScene) { return; }
            GameObject car = Scene.CarObject();
            Transform frame = car == null ? null : car.transform;
            // Frame < TweenHolder < FrameHolder.
            Transform holder = frame != null && frame.parent != null ? frame.parent.parent : null;
            if (holder == null) { Log(Level.Warn, "uncle rides along: no car found"); return; }
            if (holder.GetComponent(typeof(UncleRider)) != null) { return; }
            UncleRider rider = holder.gameObject.AddComponent(typeof(UncleRider)) as UncleRider;
            rider.Init(holder, frame);
        }
    }

    // On FrameHolder: decides once whether the story was finished at the load, then builds the copy
    // and keeps the suitcase hidden (checked once a second).
    public class UncleRider : MonoBehaviour
    {
        const float Interval = 1f;
        // A finished story is loaded within this time after the scene starts (UncleGoneForeverLogic
        // runs 3.5 s after the load).
        const float DecideWithin = 20f;
        const string SeatedState = "Uncle_car_Stationary_idle";

        Transform holder;
        Transform frame;
        float started;
        float next;
        bool decided;
        GameObject copy;
        Renderer[] suitcaseRenderers;
        Collider[] suitcaseColliders;

        // The copy sits in the car (Uncle knows it all speaks for him then).
        internal static bool Riding;

        internal void Init(Transform holder, Transform frame)
        {
            Riding = false;
            this.holder = holder;
            this.frame = frame;
            started = Time.realtimeSinceStartup;
        }

        void Update()
        {
            if (Time.realtimeSinceStartup < next) { return; }
            next = Time.realtimeSinceStartup + Interval;
            UncleLogic uncle = Scene.Uncle();
            if (!decided)
            {
                if (uncle != null && uncle.uncleGoneForever)
                {
                    decided = true;
                    Log(Level.Info, "uncle rides along: the story is finished, the uncle rides along");
                }
                else if (Time.realtimeSinceStartup - started > DecideWithin)
                {
                    Log(Level.Info, "uncle rides along: the story is not finished, nothing changes");
                    enabled = false;
                }
                return;
            }
            if (uncle == null) { return; }
            if (copy == null && !Build(uncle)) { return; }
            Riding = true;
            HideSuitcase(uncle);
        }

        // The suitcase with the letters lies on the passenger seat; hidden, and not clickable while
        // hidden.
        void HideSuitcase(UncleLogic uncle)
        {
            if (uncle.suitcase == null) { return; }
            if (suitcaseRenderers == null)
            {
                suitcaseRenderers = uncle.suitcase.GetComponentsInChildren<Renderer>(true);
                suitcaseColliders = uncle.suitcase.GetComponentsInChildren<Collider>(true);
                Log(Level.Info, "uncle rides along: suitcase hidden (" + suitcaseRenderers.Length + " renderers, " + suitcaseColliders.Length + " colliders)");
                string children = "";
                foreach (Transform child in uncle.suitcase.transform) { children += child.name + " (" + child.GetComponentsInChildren<Renderer>(true).Length + ") "; }
                Log(Level.Debug, "uncle rides along: suitcase " + uncle.suitcase.name + " under " + (uncle.suitcase.transform.parent == null ? "-" : uncle.suitcase.transform.parent.name) + ", parts " + children);
            }
            foreach (Renderer r in suitcaseRenderers) { if (r != null && r.enabled) { r.enabled = false; } }
            foreach (Collider c in suitcaseColliders) { if (c != null && c.enabled) { c.enabled = false; } }
        }

        bool Build(UncleLogic uncle)
        {
            Transform seat = frame.Find("UncleCarTransform");
            Animator source = uncle.GetComponent(typeof(Animator)) as Animator;
            if (seat == null || source == null || source.runtimeAnimatorController == null)
            {
                Log(Level.Warn, "uncle rides along: seat or the uncle's animations missing (seat " + (seat != null) + ", animator " + (source != null) + ")");
                enabled = false;
                return false;
            }

            // His own objects that are not part of his body.
            var skip = new List<Transform>();
            if (uncle.spriteTarget != null) { skip.Add(uncle.spriteTarget.transform); }
            if (uncle.carNavBlocker != null) { skip.Add(uncle.carNavBlocker.transform); }
            if (uncle.suitcase != null) { skip.Add(uncle.suitcase.transform); }

            copy = new GameObject("NorasJalopyMods.UncleRider");
            copy.layer = uncle.gameObject.layer;
            Transform root = copy.transform;
            var map = new Dictionary<Transform, Transform>();
            map[uncle.transform] = root;
            foreach (Transform child in uncle.transform) { CopyTransforms(child, root, map, skip); }

            var renderers = new List<Renderer>();
            foreach (SkinnedMeshRenderer s in uncle.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Transform at;
                if (!s.enabled || !s.gameObject.activeInHierarchy || !map.TryGetValue(s.transform, out at)) { continue; }
                SkinnedMeshRenderer d = at.gameObject.AddComponent(typeof(SkinnedMeshRenderer)) as SkinnedMeshRenderer;
                d.sharedMesh = s.sharedMesh;
                d.sharedMaterials = s.sharedMaterials;
                Transform[] bones = s.bones;
                var mapped = new Transform[bones.Length];
                for (int i = 0; i < bones.Length; i++) { mapped[i] = bones[i] != null && map.ContainsKey(bones[i]) ? map[bones[i]] : null; }
                d.bones = mapped;
                if (s.rootBone != null && map.ContainsKey(s.rootBone)) { d.rootBone = map[s.rootBone]; }
                d.localBounds = s.localBounds;
                d.quality = s.quality;
                d.updateWhenOffscreen = true;
                d.castShadows = s.castShadows;
                d.receiveShadows = s.receiveShadows;
                renderers.Add(d);
            }
            foreach (MeshRenderer m in uncle.GetComponentsInChildren<MeshRenderer>(true))
            {
                Transform at;
                MeshFilter f = m.GetComponent(typeof(MeshFilter)) as MeshFilter;
                if (f == null || !m.enabled || !m.gameObject.activeInHierarchy || !map.TryGetValue(m.transform, out at)) { continue; }
                MeshFilter df = at.gameObject.AddComponent(typeof(MeshFilter)) as MeshFilter;
                df.sharedMesh = f.sharedMesh;
                MeshRenderer dr = at.gameObject.AddComponent(typeof(MeshRenderer)) as MeshRenderer;
                dr.sharedMaterials = m.sharedMaterials;
                dr.castShadows = m.castShadows;
                dr.receiveShadows = m.receiveShadows;
                renderers.Add(dr);
            }
            Renderer[] copyRenderers = renderers.ToArray();

            Animator animator = copy.AddComponent(typeof(Animator)) as Animator;
            animator.avatar = source.avatar;
            animator.runtimeAnimatorController = source.runtimeAnimatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // At the game's passenger seat, as a child of FrameHolder, at the uncle's own size.
            root.parent = holder;
            root.localPosition = holder.InverseTransformPoint(seat.position);
            root.localRotation = Quaternion.Inverse(holder.rotation) * seat.rotation;
            Vector3 size = uncle.transform.lossyScale;
            Vector3 h = holder.lossyScale;
            root.localScale = new Vector3(size.x / h.x, size.y / h.y, size.z / h.z);
            animator.Rebind();
            animator.Play(SeatedState, 0, 0f);
            string names = "";
            foreach (Renderer r in copyRenderers) { names += r.name + " "; }
            Log(Level.Info, "uncle rides along: uncle copied (" + map.Count + " transforms, " + copyRenderers.Length + " renderers: " + names + "), seat at " + root.localPosition + ", scale " + root.localScale);
            return true;
        }

        static void CopyTransforms(Transform source, Transform parent, Dictionary<Transform, Transform> map, List<Transform> skip)
        {
            if (skip.Contains(source)) { return; }
            GameObject go = new GameObject(source.name);
            go.layer = source.gameObject.layer;
            Transform t = go.transform;
            t.parent = parent;
            t.localPosition = source.localPosition;
            t.localRotation = source.localRotation;
            t.localScale = source.localScale;
            map[source] = t;
            foreach (Transform child in source) { CopyTransforms(child, t, map, skip); }
        }

        void OnDestroy()
        {
            Riding = false;
            if (copy != null) { Destroy(copy); }
        }
    }
}
