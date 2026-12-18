using System;
using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // The frame of a border post for the mods that work with its boxes (Border zone, Ground search
    // at the border, the display of the boxes): the gate's place, the driving direction through it,
    // the lane, and the guard's window, all read from the post's own objects, so every post, outbound
    // and homebound, has its own. Taken the first time a post is seen and kept; the gate moves when
    // it opens, so its closed place is used (BorderLogic.gatePos[0], local to the gate's parent).
    //
    // The driving direction is the horizontal perpendicular of the barrier's arm (the mesh under
    // the gate with the longest horizontal axis), turned to the side of the approach (from the
    // post's trigger to the gate). A post whose mesh gives no believable arm
    // (HelperBorderTuning.ZoneArmMin and ZoneArmMax) takes the direction from the trigger to the
    // gate.
    //
    // The three boxes (HelperBorderTuning): the check box is the post's own trigger collider; the
    // zone box (Frame.MinAlong .. Frame.MaxAlong, Frame.MinSide .. Frame.MaxSide, measured from the
    // gate) is taken from the guard's window: from behind a car standing at the window to just past
    // the barrier, and from the booth's window plane a fixed width into the lane, towards the
    // gate's side (BigBorderZoneRules.ZoneBox); the search box is the square around the post
    // (BigBorderGroundSearch). A post can have its own zone and search box (Presets) where the
    // derived ones do not fit its buildings.
    public static class HelperBorderBoxes
    {
        public sealed class Frame
        {
            // The gate's closed place and the driving direction through it (horizontal).
            public float gx, gy, gz, nx, nz;
            // Whether the direction comes from the barrier's arm (else from the trigger to the gate).
            public bool fromArm;
            // The guard's window along the driving direction from the gate and to its side (left
            // positive): the zone box is taken from it.
            public float windowAlong, windowSide;
            // The direction was set from a car that stood at the window.
            public bool measured;

            // The post's own place (BorderLogic's transform) in the frame, the search box's default centre.
            public float postAlong, postSide;
            // The post's name for the per-post boxes (Presets): its parent's name and the way.
            public string key;
            // Per-post boxes (Presets, or set in the debug console), edges from the gate in the
            // frame: [0] min along, [1] max along, [2] min side, [3] max side. Null: derived.
            public float[] zone, search;

            public float MinAlong { get { return Zone[0]; } }
            public float MaxAlong { get { return Zone[1]; } }
            public float MinSide { get { return Zone[2]; } }
            public float MaxSide { get { return Zone[3]; } }

            // Whether the derived zone box has the window's side as its edge (false: the window
            // stands on the gate's line and the box is centred on the gate).
            public bool WindowSideKnown { get { return Math.Abs(windowSide) >= HelperBorderTuning.ZoneWindowSideMin; } }

            // The zone box's middle line across the driving direction (the lane's middle).
            public float LaneMiddle { get { return (MinSide + MaxSide) / 2f; } }

            // The search box's edges, the same way.
            public float[] Search
            {
                get
                {
                    if (search != null) { return search; }
                    float half = HelperBorderTuning.GroundSearchHalf;
                    return new[] { postAlong - half, postAlong + half, postSide - half, postSide + half };
                }
            }

            // The zone box's edges as an array (the derived ones while none are set).
            public float[] Zone
            {
                get
                {
                    if (zone != null) { return zone; }
                    float minAlong, maxAlong, minSide, maxSide;
                    BigBorderZoneRules.ZoneBox(windowAlong, windowSide, HelperBorderTuning.ZoneBackBehindWindow, HelperBorderTuning.ZoneFarEdge,
                        HelperBorderTuning.ZoneLaneFromWindow, HelperBorderTuning.ZoneWindowSideMin, out minAlong, out maxAlong, out minSide, out maxSide);
                    return new[] { minAlong, maxAlong, minSide, maxSide };
                }
            }

            // The car stood at the window and clearly beyond the gate along the taken direction:
            // the approach lies on the other side, so the frame is turned round.
            internal void TurnIfBackwards(float carAlong)
            {
                measured = true;
                if (carAlong <= 5f) { return; }
                Turn();
            }

            // The frame turned round: the boxes stay where they are in the world.
            internal void Turn()
            {
                nx = -nx;
                nz = -nz;
                windowAlong = -windowAlong;
                windowSide = -windowSide;
                postAlong = -postAlong;
                postSide = -postSide;
                zone = Turned(zone);
                search = Turned(search);
            }

            static float[] Turned(float[] box)
            {
                return box == null ? null : new[] { -box[1], -box[0], -box[3], -box[2] };
            }
        }

        // Per-post boxes, in units from the gate: the post's key (Frame.key), the driving direction
        // they were set in (x, z), then the zone box's and the search box's edges (min along, max
        // along, min side, max side each). A frame that runs the other way takes them turned round.
        static readonly Dictionary<string, float[]> Presets = new Dictionary<string, float[]>();

        // The key of a post: its parent's name without "(Clone)", and "back" for a homebound post.
        public static string KeyOf(BorderLogic border)
        {
            Transform parent = border.transform.parent;
            string name = parent != null ? parent.name : border.name;
            if (name.EndsWith("(Clone)")) { name = name.Substring(0, name.Length - 7); }
            return name + (border.isReturnBorder ? " back" : "");
        }

        static void ApplyPreset(Frame frame)
        {
            float[] p;
            if (!Presets.TryGetValue(frame.key, out p) || p.Length != 10) { return; }
            frame.zone = new[] { p[2], p[3], p[4], p[5] };
            frame.search = new[] { p[6], p[7], p[8], p[9] };
            if (p[0] * frame.nx + p[1] * frame.nz < 0f)
            {
                // Set in a frame that ran the other way: the same boxes seen from this one.
                frame.zone = new[] { -p[3], -p[2], -p[5], -p[4] };
                frame.search = new[] { -p[7], -p[6], -p[9], -p[8] };
            }
        }

        // The posts' frames seen so far (the debug console's preset lines).
        public static IEnumerable<KeyValuePair<int, Frame>> All { get { return frames; } }

        // Per post (instance id); unique in a game session.
        static readonly Dictionary<int, Frame> frames = new Dictionary<int, Frame>();

        // The post's frame, taken at the first call; null while the post has no gate.
        public static Frame Of(BorderLogic border)
        {
            if ((object)border == null) { return null; }
            int id = border.GetInstanceID();
            Frame frame;
            if (frames.TryGetValue(id, out frame)) { return frame; }
            frame = Take(border);
            if (frame != null) { frames[id] = frame; }
            return frame;
        }

        static Frame Take(BorderLogic border)
        {
            if (border.gate == null) { return null; }
            Transform gate = border.gate.transform;
            Vector3 closed = gate.position;
            if (border.gatePos != null && border.gatePos.Length > 0 && border.gatePos[0] != Vector3.zero)
            {
                closed = gate.parent != null ? gate.parent.TransformPoint(border.gatePos[0]) : border.gatePos[0];
            }
            Vector3 from = border.collider != null ? border.collider.bounds.center : border.transform.position;
            float toX = closed.x - from.x, toZ = closed.z - from.z;
            var frame = new Frame { gx = closed.x, gy = closed.y, gz = closed.z };

            Vector3 axis, middle;
            float length;
            float nx, nz;
            if (Arm(gate, out axis, out middle, out length) && length >= HelperBorderTuning.ZoneArmMin && length <= HelperBorderTuning.ZoneArmMax
                && BigBorderZoneRules.DirectionFromArm(axis.x, axis.z, toX, toZ, out nx, out nz))
            {
                frame.fromArm = true;
                frame.nx = nx;
                frame.nz = nz;
            }
            else if (BigBorderCloseBehindRules.Direction(from.x, from.z, closed.x, closed.z, out nx, out nz))
            {
                frame.nx = nx;
                frame.nz = nz;
            }
            else { return null; }

            GameObject window = border.windowRelay != null ? border.windowRelay : border.window;
            Vector3 at = window != null ? window.transform.position : from;
            BigBorderZoneRules.Local(at.x, at.z, closed.x, closed.z, frame.nx, frame.nz, out frame.windowAlong, out frame.windowSide);
            Vector3 post = border.transform.position;
            BigBorderZoneRules.Local(post.x, post.z, closed.x, closed.z, frame.nx, frame.nz, out frame.postAlong, out frame.postSide);
            frame.key = KeyOf(border);
            ApplyPreset(frame);
            return frame;
        }

        // The barrier's arm: of the meshes under the gate the one with the longest horizontal
        // extent. axis is its world direction, middle its centre, length its horizontal length.
        static bool Arm(Transform gate, out Vector3 axis, out Vector3 middle, out float length)
        {
            axis = Vector3.zero;
            middle = Vector3.zero;
            length = 0f;
            foreach (Component c in gate.GetComponentsInChildren(typeof(MeshFilter)))
            {
                var filter = (MeshFilter)c;
                Mesh mesh = filter.sharedMesh;
                if (mesh == null) { continue; }
                Vector3 size = mesh.bounds.size;
                Vector3 scale = filter.transform.lossyScale;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 local = i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                    float extent = (i == 0 ? size.x * Mathf.Abs(scale.x) : i == 1 ? size.y * Mathf.Abs(scale.y) : size.z * Mathf.Abs(scale.z));
                    Vector3 world = filter.transform.TransformDirection(local);
                    var flat = new Vector3(world.x, 0f, world.z);
                    float horizontal = extent * flat.magnitude;
                    if (horizontal <= length) { continue; }
                    length = horizontal;
                    axis = flat;
                    middle = filter.transform.TransformPoint(mesh.bounds.center);
                }
            }
            return length > 0f;
        }
    }
}
