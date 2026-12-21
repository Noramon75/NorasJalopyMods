using UnityEngine;

namespace NorasJalopyMods
{
    // The travel book's red circle (the chosen route) and red cross (a route not chosen),
    // MapRelay.redCirc and redCross, children of each route text. In the game they sit left of and
    // below the route title (the circle at x 48.7, y -10.8, the cross at x 65.6, y -28 to -39, in the
    // route text's units, different per route) and the game never moves them. Placed on the title
    // they stand at its rendered centre plus an offset per marker and route, towards the "e" and
    // "c" of the German "Strecke" (the markers' meshes are not centred on their pivots and differ
    // per route). Used by Route marks on the titles (GfxCentredRouteMarks) and by Time trial's
    // record lines (BigTimeTrial), both through the time trial's travel book component, which
    // places the markers every frame.
    internal static class HelperRouteMarks
    {
        // Offsets from the title's centre (x right, y up), one per route; the debug console's
        // "route trial book <r> circle|cross" changes them live.
        internal static readonly float[] CircleX = { 10f, 8f, 7f }, CircleY = { -7f, -3f, 1f };
        internal static readonly float[] CrossX = { 0f, -5f, -5f }, CrossY = { -2f, -4f, 2f };

        // The marker on its parent's rendered text (the route title; a TextMesh has no MeshFilter,
        // so its renderer's bounds), its depth the scene's; back at the scene position (home) when
        // not centred or the title is not rendered.
        internal static void Place(Transform marker, Vector3 home, bool centre, float dx, float dy)
        {
            if (marker == null) { return; }
            Vector3 at = home;
            Transform title = marker.parent;
            Renderer r = centre && title != null ? title.renderer : null;
            if (r != null && r.enabled)
            {
                Vector3 c = title.InverseTransformPoint(r.bounds.center);
                at = new Vector3(c.x + dx, c.y + dy, home.z);
            }
            if (marker.localPosition != at) { marker.localPosition = at; }
        }
    }
}
