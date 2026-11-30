using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Can't buy extras twice (HelperLaikaCatalogue, hook CataloguePage). docs/game/laika-dealer.md.
    public static class QolNoDoubleExtras
    {
        static bool? noTwice;

        internal static bool NoTwice
        {
            get
            {
                if (noTwice == null) { noTwice = Settings.On(ModKeys.NoDoubleExtras); }
                return noTwice.Value;
            }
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
