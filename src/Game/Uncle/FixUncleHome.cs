using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Uncle back at home after the story (key UncleHomeFix). After a load with the story over
    // (UncleLogic.uncleGoneForever) the game parks the uncle far below the map
    // (UncleGoneForeverLogic), but his flag uncleAtHome stays set. SpawnContinue, when the player
    // drives home, moves the uncle to the new home's HomeLogic.uncleStartLoc whenever that flag is
    // set, and HomeLogic.GateClose, at a sleep at home, does so without asking; both put him back in
    // front of the garage, where nothing of his story runs any more (docs/game/uncle.md).
    // The fix parks him again at the game's own place. It acts only at route level 0 or 1, where a
    // home exists; the story's end in Turkey is far from that. The flags stay as they are: with
    // uncleAtHome cleared the morning code would run UncleGoneForeverLogic again, which destroys
    // two children of the passport each time.
    public static class FixUncleHome
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UncleHomeFix);

        // Called from SceneStart.Attach (start of RouteGenerator.Start), so no patch site of its own.
        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.gameObject.GetComponent(typeof(UncleHomeWatcher)) != null) { return; }
            UncleHomeWatcher watcher = rg.gameObject.AddComponent(typeof(UncleHomeWatcher)) as UncleHomeWatcher;
            watcher.Generator = rg;
        }

        internal static bool On { get { return on.On; } }
    }

    public class UncleHomeWatcher : MonoBehaviour
    {
        // UncleLogic.UncleGoneForeverLogic's place; everything above ParkedAbove counts as placed.
        static readonly Vector3 Parked = new Vector3(-1000f, -1000f, 0f);
        const float ParkedAbove = -500f;

        public RouteGenerator Generator;
        float next;

        void Update()
        {
            if (Time.time < next) { return; }
            next = Time.time + 0.5f;
            if (!FixUncleHome.On || Generator == null || Generator.routeLevel > 1) { return; }
            UncleLogic uncle = Scene.Uncle();
            if (uncle == null || !uncle.uncleGoneForever || uncle.transform.position.y < ParkedAbove) { return; }
            Vector3 was = uncle.transform.position;
            uncle.transform.position = Parked;
            Log(Level.Info, "Uncle back at home: the uncle stood at " + was.ToString("F1") + " after the story; parked below the map again");
        }
    }
}
