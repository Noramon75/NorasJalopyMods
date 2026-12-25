using System.Reflection;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Uncle gets out at the shop (key UncleShopStopFix), docs/game/uncle.md. When the car stops,
    // UncleLogic.HandBrakeCarStopped lets him get out for the motel anywhere within
    // motelDistanceCheck (80 units) of it, which in most towns covers a shop's yard. The first stop
    // outside the parking trigger only makes him ask for the motel (NotParkedAtMotel); that is
    // remembered until the game is restarted, so from then on every such stop counts. His path knows
    // nodes at the motel only: from a shop he walks straight into its gate or fence and never gives
    // up, and misses the motel (in Istanbul the end of the story). With the fix he gets out only on
    // the motel's plot or the street in front of it, asks once per town, and is put on the next node
    // of his path when he hangs.
    public static class FixUncleShopStop
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UncleShopStopFix);
        static readonly FieldInfo asked = typeof(UncleLogic).GetField("hasToldPlayerToParkAtMotel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        static GameObject askedAt;

        internal static bool On { get { return on.On; } }

        internal static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.GetComponent(typeof(UncleWalkWatch)) != null) { return; }
            rg.gameObject.AddComponent(typeof(UncleWalkWatch));
        }

        // Replaces the read of UncleLogic.withinRangeOfMotel in HandBrakeCarStopped.
        public static bool AtMotel(UncleLogic uncle)
        {
            if (!on.On || !uncle.withinRangeOfMotel || uncle.motel == null) { return uncle.withinRangeOfMotel; }
            MotelLogic motel = uncle.motel.GetComponent(typeof(MotelLogic)) as MotelLogic;
            if (motel == null || motel.parkingTrigger == null) { return true; }
            Vector3 at = motel.parkingTrigger.transform.InverseTransformPoint(uncle.transform.position);
            if (!FixUncleShopStopRules.AtMotel(at.x, at.y))
            {
                Log(Level.Debug, "uncle: the car stopped near the motel, not at it (" + at.x.ToString("0") + ", " + at.y.ToString("0") + ")");
                return false;
            }
            if (askedAt != uncle.motel)
            {
                askedAt = uncle.motel;
                if (asked != null) { asked.SetValue(uncle, false); }
            }
            return true;
        }
    }

    // Puts the uncle on the next node of his path when he hangs on something.
    public class UncleWalkWatch : MonoBehaviour
    {
        static readonly FieldInfo pathField = typeof(AIFollow).GetField("path", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        static readonly FieldInfo indexField = typeof(AIFollow).GetField("pathIndex", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        Vector3 from;
        float seconds;

        void Update()
        {
            UncleLogic uncle = FixUncleShopStop.On ? Scene.Uncle() : null;
            AIFollow walk = uncle == null || uncle.isSat ? null : uncle.GetComponent(typeof(AIFollow)) as AIFollow;
            if (walk == null || !walk.canMove || walk.target == null) { seconds = 0f; return; }
            Vector3 at = uncle.transform.position;
            if ((at - from).sqrMagnitude > 1f) { from = at; seconds = 0f; return; }
            seconds += Time.deltaTime;
            Vector3 way = walk.target.position - at;
            way.y = 0f;
            if (!FixUncleShopStopRules.Hangs(seconds, way.magnitude)) { return; }
            seconds = 0f;
            Vector3[] path = pathField == null ? null : pathField.GetValue(walk) as Vector3[];
            int next = indexField == null ? -1 : (int)indexField.GetValue(walk);
            // The path starts at his feet: the first point that is a step away.
            while (path != null && next >= 0 && next < path.Length && (path[next] - at).sqrMagnitude < 4f) { next++; }
            if (path == null || next < 0 || next >= path.Length) { return; }
            // Above the node: his CharacterController settles on the ground.
            uncle.transform.position = path[next] + Vector3.up;
            Log(Level.Info, "uncle: hung on his way, put on the next point of it");
        }
    }
}
