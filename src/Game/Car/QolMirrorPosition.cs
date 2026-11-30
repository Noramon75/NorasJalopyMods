using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Wing mirror position: the wing mirror starts in its second position.
    public static class QolMirrorPosition
    {
        static bool? mirror;
        const string WingMirror = "WingMirror";

        // Start of MirrorLogic.Start. MirrorLogic moves every clickable flap of the car: the wing
        // mirror ("WingMirror"), the rear-view mirror, and both sun visors ("Mirror L/R Sunguard",
        // names from the game log). A click toggles between two positions (currentPos 0 and 1,
        // rotations positionRotation[0] and [1]); after loading each is in position 0. With the
        // mod only the wing mirror starts in position 1.
        public static void Mirror(MirrorLogic m)
        {
            if (mirror == null) { mirror = Settings.On(ModKeys.MirrorPosition); }
            if (!mirror.Value || m.currentPos != 0 || m.positionRotation == null || m.positionRotation.Length < 2) { return; }
            Transform t = m.transform.parent;
            if (t == null || t.name.IndexOf(WingMirror, System.StringComparison.Ordinal) < 0) { return; }
            t.localRotation = Quaternion.Euler(m.positionRotation[1]);
            m.currentPos = 1;
            Log(Level.Info, "Mirror " + t.name + " set to its second position");
        }
    }
}
