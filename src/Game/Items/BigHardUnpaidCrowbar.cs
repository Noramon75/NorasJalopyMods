using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Unpaid crowbar unusable (key HardUnpaidCrowbar), a part of Hard+ (docs/game/items.md). The
    // game lets a crowbar from a shop's shelf or basket open a padlock before it is paid for;
    // CrowbarLogic.Action never looks at ObjectPickup.isPurchased. The prefix returns an empty
    // coroutine for an unpaid crowbar, so the crowbar stays in the hand and the lock stays shut.
    public static class BigHardUnpaidCrowbar
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.HardUnpaidCrowbar);

        // Prefix of CrowbarLogic.Action (a coroutine starter): null runs the original, an empty
        // enumerator refuses.
        public static System.Collections.IEnumerator Refuse(UnityEngine.MonoBehaviour crowbar)
        {
            var refused = HelperUnpaidTool.Refuse(on.On, crowbar);
            if (refused != null) { Log(Level.Debug, "Unpaid crowbar unusable: " + crowbar.name + " is not paid for"); }
            return refused;
        }
    }
}
