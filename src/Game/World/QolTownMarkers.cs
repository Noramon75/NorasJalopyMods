using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Town markers (QoL > World), docs/game/world.md: a letter above the motel, the Laika dealer, and
    // the shop of the town the player is in, seen through the houses until the player is close. A town (Hub_CitySpawn) is
    // spawned far ahead with the leg and may be moved later, so each town carries its own component.
    public static class QolTownMarkers
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.TownMarkers);

        // Postfix of Hub_CitySpawn.Start, which has spawned the town's buildings.
        public static void Town(Hub_CitySpawn hub)
        {
            if (!on.On || hub == null || hub.GetComponent(typeof(TownMarkers)) != null) { return; }
            hub.gameObject.AddComponent(typeof(TownMarkers));
        }
    }

    public class TownMarkers : MonoBehaviour
    {
        const string MarkerName = "NorasJalopyModsTownMarker";
        const float CheckInterval = 0.5f;
        // Height of a letter as a share of its distance, and at least this many game units.
        const float ScreenShare = 0.05f;
        const float MinHeight = 2f;
        const float Gap = 2f;   // between the roof and the marker
        // How far from its middle a part of a building may lie; a building place is 60 units wide.
        const float Reach = 40f;
        static readonly Color MotelColor = new Color(0.35f, 0.75f, 1f);
        static readonly Color LaikaColor = new Color(1f, 0.45f, 0.35f);
        static readonly Color ShopColor = new Color(0.45f, 0.95f, 0.45f);

        sealed class Marker
        {
            public Transform Sign;
            // The middle of the building's roof in the building's own space, so it moves with the town.
            public Transform Building;
            public Vector3 Top;
            // The outline seen from above: its middle as an offset from the building (a town only
            // moves, it never turns) and its half size.
            public Vector3 Middle;
            public Vector3 Half;
        }

        List<Marker> markers;
        QolInfoTextRules.Area area;
        Vector3 measuredAt;
        RigidbodyController player;
        float nextCheck;
        bool inTown;

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + CheckInterval;
                bool was = inTown;
                inTown = PlayerInside();
                if (inTown && markers == null) { Build(); }
                if (was && !inTown) { Hide(); }
            }
            Camera cam = Camera.main;
            if (!inTown || cam == null || Player.Controller(ref player) == null) { return; }
            Vector3 at = player.transform.position;
            foreach (Marker m in markers)
            {
                if (m.Sign == null || m.Building == null) { continue; }
                Vector3 middle = m.Building.position + m.Middle;
                if (!QolTownMarkersRules.Shown(at.x, at.z, middle.x, middle.z, m.Half.x, m.Half.z))
                {
                    if (m.Sign.gameObject.activeSelf) { m.Sign.gameObject.SetActive(false); }
                    continue;
                }
                Vector3 top = m.Building.TransformPoint(m.Top) + Vector3.up * Gap;
                QolLootMarkers.Place(m.Sign, top, Mathf.Max(MinHeight, Vector3.Distance(cam.transform.position, top) * ScreenShare), cam);
            }
        }

        bool PlayerInside()
        {
            if (Player.Controller(ref player) == null) { return false; }
            Vector3 origin = transform.root.position;
            // A night in the motel moves the whole town (BedLogic).
            if (area == null || (origin - measuredAt).sqrMagnitude >= 1f)
            {
                int code;
                area = QolInfoText.TownArea(gameObject, out code);
                measuredAt = origin;
            }
            Vector3 at = player.transform.position;
            return area != null && area.Contains(at.x, at.z);
        }

        void Hide()
        {
            if (markers == null) { return; }
            foreach (Marker m in markers) { if (m.Sign != null) { m.Sign.gameObject.SetActive(false); } }
        }

        void Build()
        {
            markers = new List<Marker>();
            var marked = new List<Transform>();
            Add(marked, typeof(MotelLogic), "H", MotelColor);
            Add(marked, typeof(LaikaBuilding), "L", LaikaColor);
            Add(marked, typeof(Shop), "S", ShopColor);
            Log(Level.Debug, "town markers: " + markers.Count + " in " + name);
        }

        void Add(List<Transform> marked, Type type, string letter, Color color)
        {
            foreach (Component c in transform.root.GetComponentsInChildren(type))
            {
                Transform building = BuildingOf(c.transform);
                Bounds bounds;
                if (marked.Contains(building) || !Outline(building, out bounds)) { continue; }
                marked.Add(building);
                Transform sign = QolLootMarkers.Create(building, color, letter + "\n▼");
                if (sign == null) { continue; }
                sign.name = MarkerName;
                markers.Add(new Marker
                {
                    Sign = sign,
                    Building = building,
                    Top = building.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)),
                    Middle = bounds.center - building.position,
                    Half = bounds.extents,
                });
                Log(Level.Debug, "town markers: " + letter + " " + building.name + ", " + bounds.size.x.ToString("0") + " x " + bounds.size.z.ToString("0") + " units");
            }
        }

        // The box around the building's fixed parts. Particles without a picture yet lie at the world's
        // origin, and the shop's sale sign and its rope may swing far off; both would pull the box and
        // so the marker away from the building.
        static bool Outline(Transform building, out Bounds bounds)
        {
            bounds = default(Bounds);
            bool found = false;
            foreach (Component c in building.GetComponentsInChildren(typeof(MeshRenderer)))
            {
                Renderer r = (Renderer)c;
                Vector3 off = r.bounds.center - building.position;
                if (!r.enabled || Mathf.Abs(off.x) > Reach || Mathf.Abs(off.z) > Reach) { continue; }
                if (!found) { bounds = r.bounds; found = true; }
                else { bounds.Encapsulate(r.bounds); }
            }
            return found;
        }

        // The object spawned on one of the town's building places (Hub_BuildingSpawn).
        static Transform BuildingOf(Transform part)
        {
            Transform t = part;
            while (t.parent != null && t.parent.GetComponent(typeof(Hub_BuildingSpawn)) == null) { t = t.parent; }
            return t.parent == null ? part : t;
        }
    }
}
