using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // The search guard of a post, for the border mods that send him back (Always searched at the
    // border, Border zone). The game sends him back to his place (Animator forceStandStill off,
    // AIFollow.target guardPostNode) only in the fine branches (BannedGoodsFound,
    // StolenGoodsFound, StolenAndBannedGoodsFound, DrivingFine). After a search without goods his
    // target stays at the car's boot (CarLogic.bootStandingLoc, set by GuardToBoot), so he stands
    // behind the car, where he blocks it reversing, and he notices arriving there only by walking
    // into the boot's trigger (BootNavRelay.OnTriggerEnter -> GuardArrivedAtBoot).
    internal static class HelperBorderGuard
    {
        // Whether the guard's target is the car's boot.
        internal static bool AtBoot(BorderLogic border)
        {
            AIFollow follow = Follow(border);
            CarLogic car = border == null || border.carLogic == null ? null : Scene.LogicOf(border.carLogic);
            return follow != null && car != null && car.bootStandingLoc != null && follow.target == car.bootStandingLoc;
        }

        // The guard back to his place, as the game's fine branches send him.
        internal static void ToPost(BorderLogic border, string mod)
        {
            AIFollow follow = Follow(border);
            if (follow == null || border.guardPostNode == null) { return; }
            Animator animator = border.searchGuard.GetComponent(typeof(Animator)) as Animator;
            if (animator != null) { animator.SetBool("forceStandStill", false); }
            follow.target = border.guardPostNode;
            Log(Level.Debug, mod + ": the guard of " + border.name + " walks back to his place");
        }

        static AIFollow Follow(BorderLogic border)
        {
            return border == null || border.searchGuard == null ? null : border.searchGuard.GetComponent(typeof(AIFollow)) as AIFollow;
        }
    }
}
