using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Stuck in the fence at the ford (key FordFenceFix), docs/game/route.md. The fence along the
    // track to the ford on the road piece CSFR_1-1_02 has an invisible wall in its place whose mesh is
    // inside out: a mesh collider works from one side only, so the wall lets a body in from outside
    // and holds it from within. The mesh cannot be read at run time, so its collider is switched off
    // and boxes stand along the same line.
    public static class FixFordFence
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.FordFenceFix);

        // The wall reaches from below the ground to far above it, as the game's does.
        const float Height = 110f, Middle = 33f;

        // Prefix of SpawnContinue.Start.
        public static void Piece(SpawnContinue piece)
        {
            if (!on.On || piece == null || !piece.name.StartsWith(FixFordFenceRules.Piece, StringComparison.Ordinal)) { return; }
            try
            {
                Transform wall = piece.transform.Find(FixFordFenceRules.Wall);
                Collider mesh = wall == null ? null : wall.GetComponent<Collider>();
                if (mesh == null || !mesh.enabled) { Log(Level.Warn, "Fence at the ford: wall not found"); return; }
                for (int i = 0; i < FixFordFenceRules.Stretches; i++)
                {
                    float x, z, angle, length;
                    FixFordFenceRules.Stretch(i, out x, out z, out angle, out length);
                    var part = new GameObject("FordFence");
                    part.layer = wall.gameObject.layer;
                    part.transform.parent = piece.transform;
                    part.transform.localPosition = new Vector3(x, Middle, z);
                    part.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                    part.transform.localScale = Vector3.one;
                    BoxCollider box = part.AddComponent(typeof(BoxCollider)) as BoxCollider;
                    box.size = new Vector3(2f * FixFordFenceRules.Half, Height, length);
                }
                mesh.enabled = false;
                Log(Level.Debug, "Fence at the ford: " + FixFordFenceRules.Stretches + " boxes in place of the wall");
            }
            catch (Exception e) { Log(Level.Warn, "Fence at the ford: " + e.Message); }
        }
    }
}
