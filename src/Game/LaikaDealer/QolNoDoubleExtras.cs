using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Extras cannot be bought twice (HelperLaikaCatalogue, hook CataloguePage). docs/game/laika-dealer.md.
    public static class QolNoDoubleExtras
    {
        static readonly ModSwitch noTwice = new ModSwitch(ModKeys.NoDoubleExtras);

        internal static bool NoTwice
        {
            get
            {
                return noTwice.On;
            }
        }

        // Bought but not on the car yet: the same extra exists in the scene, on the pallet in front of
        // the shop, in a hand, or in an inventory. Fitting it destroys the item, and Owned tells it
        // from then on; sold, it can be bought again. ExtraComponent.componentID tells the extras
        // apart (0 to 4 as in Owned, 5 to 7 the tool rack's levels, 8 the door); objectID does not,
        // since the bull bar and the door share one. Decals count their IDs on their own.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool Waiting(GameObject prefab)
        {
            ExtraComponent offered = prefab == null ? null : prefab.GetComponent(typeof(ExtraComponent)) as ExtraComponent;
            if (offered == null || offered.isCustomDecal) { return false; }
            foreach (Object o in Object.FindObjectsOfType(typeof(ExtraComponent)))
            {
                var item = (ExtraComponent)o;
                if (!item.isCustomDecal && item.componentID == offered.componentID) { return true; }
            }
            return false;
        }

        // An order with an extra on it, not only parts, paints, and decals.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool HasExtra(List<GameObject> order)
        {
            if (order == null) { return false; }
            foreach (GameObject item in order)
            {
                ExtraComponent extra = item == null ? null : item.GetComponent(typeof(ExtraComponent)) as ExtraComponent;
                if (extra != null && !extra.isCustomDecal) { return true; }
            }
            return false;
        }

        // Prefix of EngineComponentsCataloguePage.AddToShoppingListExtras (a click on an extra): true
        // refuses, with the shop's error sound, an extra that is on the order already.
        public static bool Ordered(EngineComponentsCataloguePage page, int selected)
        {
            if (!NoTwice || page == null || page.shoppingList == null || page.prefabExtrasSelected == null) { return false; }
            if (selected < 0 || selected >= page.prefabExtrasSelected.Count || !page.shoppingList.Contains(page.prefabExtrasSelected[selected])) { return false; }
            page.Error();
            return true;
        }

        // Is this catalogue extra already on the car? ExtraComponent.componentID 0..4 are roof rack,
        // bull bar, mud guards, digital dash and light rack (ExtraComponent.ActionPart2 calls the
        // matching Fitted method, which sets <name>Installed); the tool rack is owned at its top
        // level 3 (below that the game offers the next level); the replacement door is a
        // FixDoorScript prefab whose delivery sets CarPerformance.carDoorRepaired.
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool Owned(GameObject prefab, ExtraUpgrades upgrades, CarPerformance performance)
        {
            if (prefab == null) { return false; }
            FixDoorScript door = prefab.GetComponent(typeof(FixDoorScript)) as FixDoorScript;
            if (door != null && door.isReplacementDoor) { return performance != null && performance.carDoorRepaired; }
            if (upgrades == null) { return false; }
            if (prefab.transform.name == HelperLaikaCatalogue.ToolRack) { return upgrades.toolRackInstalled && upgrades.toolRackLevel >= 3; }
            ExtraComponent extra = prefab.GetComponent(typeof(ExtraComponent)) as ExtraComponent;
            if (extra == null) { return false; }
            switch (extra.componentID)
            {
                case 0: return upgrades.roofRackInstalled;
                case 1: return upgrades.bullBarInstalled;
                case 2: return upgrades.mudGuardsInstalled;
                case 3: return upgrades.dashUIInstalled;
                case 4: return upgrades.lightRackInstalled;
                default: return false;
            }
        }
    }
}
