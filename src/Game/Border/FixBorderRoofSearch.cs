using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Roof rack baskets in the border search (key BorderRoofSearchFix). With a roof rack,
    // BorderLogic.PerformBootSearch runs its basket loop a second time for the roof, but that loop
    // reads the boot's large slots (bootInventory.slot3x2x3[m]) instead of the roof's: baskets in the
    // boot are searched twice, each banned good in them counted twice (twice the fine), and baskets
    // on the roof rack never (docs/game/border.md). Boot and roof have four such slots each, so the
    // wrong index never runs out of range. With the fix the second loop reads the roof's slots.
    // The same slip in WineAchievementCheck (the Bootlegger achievement's count) is fixed by its own
    // mod, FixBootleggerRoof, since achievement logic changes only in a mod made for it.
    public static class FixBorderRoofSearch
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderRoofSearchFix);

        // At "ldloc bootInventory" in front of the roof loop's slot3x2x3 read.
        public static GameObject Inventory(GameObject boot, GameObject roof) => on.On && roof != null ? roof : boot;
    }
}
