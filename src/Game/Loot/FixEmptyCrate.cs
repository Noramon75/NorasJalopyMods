using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Empty crate does not unfold when opened (key EmptyCrateFix). A crate unfolds (the
    // animator's "Die" state) only from BoxContents.RemoveContent, when the last item is taken out;
    // a crate that was spawned with no items never has one taken, so it stays standing after it is
    // opened (docs/game/loot.md). With the fix an empty crate unfolds once it is open and its
    // opening has played: the game's own "open" moment starts the wait, BoxLogic.Update setting
    // debugOpen (the mouse button held 0.7 s; letting go earlier stops the opening) for a free crate,
    // BoxContents.Open (after the crowbar broke the lock) for a locked one; EmptyCrateUnfolder then
    // sets "Die" when the animator's opening state has played to its end.
    public static class FixEmptyCrate
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.EmptyCrateFix);
        static bool wasOpen;

        // Prefix of BoxLogic.Update: whether the crate was open before this frame's update.
        public static void Before(BoxLogic box)
        {
            wasOpen = box != null && box.debugOpen;
        }

        // Postfix of BoxLogic.Update: the update that opened the crate (debugOpen turned true). The
        // opening (animator "Open") has played since BoxLogic.Trigger, while the button was held.
        public static void After(BoxLogic box)
        {
            if (!on.On || box == null || wasOpen || !box.debugOpen || box.transform.parent == null) { return; }
            Unfold(box.transform.parent.gameObject, true);
        }

        // Postfix of BoxContents.Open (the lock of a locked crate was broken): "Open" was set just now.
        public static void Opened(BoxContents contents)
        {
            if (!on.On || contents == null) { return; }
            Unfold(contents.gameObject, false);
        }

        static void Unfold(GameObject crate, bool opening)
        {
            BoxContents contents = crate.GetComponent(typeof(BoxContents)) as BoxContents;
            Animator animator = crate.GetComponent(typeof(Animator)) as Animator;
            if (contents == null || animator == null || !FixEmptyCrateRules.ShouldUnfold(contents.spawnedItems, animator.GetBool("Die"))) { return; }
            if (crate.GetComponent(typeof(EmptyCrateUnfolder)) != null) { return; }
            EmptyCrateUnfolder unfolder = crate.AddComponent(typeof(EmptyCrateUnfolder)) as EmptyCrateUnfolder;
            unfolder.Begin(animator, opening);
        }
    }

    // On an opened empty crate until it unfolds: sets "Die" once the animator's opening state has
    // played to its end (FixEmptyCrateRules.OpeningPlayed), at the latest after MaxWait seconds.
    public class EmptyCrateUnfolder : MonoBehaviour
    {
        // The opening clips last 2.46 s (free crate, from the click; the crate counts as open after
        // 0.7 s of it) and 0.96 s (locked crate, from the broken lock); the limit only keeps a crate
        // whose animator never reaches the end from staying standing.
        const float MaxWait = 4f;

        Animator animator;
        int startState;
        bool opening;
        float waited;

        // opening: the animator plays the opening already (free crate); otherwise it is still in
        // the closed state and enters the opening with the next transition (locked crate).
        public void Begin(Animator crateAnimator, bool openingNow)
        {
            animator = crateAnimator;
            opening = openingNow;
            startState = animator.GetCurrentAnimatorStateInfo(0).nameHash;
        }

        void Update()
        {
            if (animator == null || animator.GetBool("Die")) { Destroy(this); return; }
            waited += Time.deltaTime;
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            bool moving = animator.IsInTransition(0);
            if (!opening && (moving || state.nameHash != startState)) { opening = true; }
            bool played = FixEmptyCrateRules.OpeningPlayed(opening, moving, state.normalizedTime);
            if (!played && waited < MaxWait) { return; }
            animator.SetBool("Die", true);
            ModLog.Log(Level.Debug, "Empty crate: unfolds " + waited.ToString("0.00") + " s after opening" + (played ? "" : " (limit)"));
            Destroy(this);
        }
    }
}
