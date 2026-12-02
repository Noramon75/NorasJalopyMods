using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Roof rack baskets for the Bootlegger achievement (key BootleggerRoofFix). The achievement
    // ("smuggle 6 bottles of wine through a single checkpoint") is checked by
    // BorderLogic.WineAchievementCheck when the guard does not search and wine (trade good 0) is
    // banned: it counts the banned goods in the boot, the boot's baskets, the roof rack and the
    // roof's baskets, and at 6 or more tells the Steam object. Its roof basket loop has the same
    // slip as the border search (FixBorderRoofSearch): it reads the boot's large slots, so wine in
    // boot baskets counts twice and wine in roof baskets not at all (docs/game/border.md). With the
    // fix the loop reads the roof's slots.
    public static class FixBootleggerRoof
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BootleggerRoofFix);

        // At "ldloc bootInventory" in front of the roof loop's slot3x2x3 read.
        public static GameObject Inventory(GameObject boot, GameObject roof) => on.On && roof != null ? roof : boot;
    }
}
