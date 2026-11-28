using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Diagnostics only (mod messages on): reports what the car hits, to find the invisible wall on the
    // way into Berlin (user report 2026-11-28; no static collider found in the scene data).
    public static class Diagnostics
    {
        // Start of CarCollisions.OnCollisionEnter(collision).
        public static void CarHit(CarCollisions car, Collision collision)
        {
            if (!Messages.Enabled || collision == null) { return; }
            Describe(collision);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Describe(Collision collision)
        {
            Collider c = collision.collider;
            if (c == null) { return; }
            string path = c.name;
            for (Transform t = c.transform.parent; t != null; t = t.parent) { path = t.name + "/" + path; }
            Renderer r = c.GetComponent(typeof(Renderer)) as Renderer;
            Vector3 p = collision.contacts.Length > 0 ? collision.contacts[0].point : c.transform.position;
            string text = "car hit " + path + " (" + c.GetType().Name + ", tag " + c.tag + ", layer " + c.gameObject.layer
                + (r == null || !r.enabled ? ", invisible" : "") + ") at " + p.x.ToString("0.0") + " " + p.y.ToString("0.0") + " " + p.z.ToString("0.0")
                + ", speed " + collision.relativeVelocity.magnitude.ToString("0.0");
            Messages.Show("Diagnostics.Hit." + path, text);
        }
    }
}
