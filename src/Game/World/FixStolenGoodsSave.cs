using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Home storage after a theft (key StolenGoodsSaveFix). When the karma roll in
    // mainMenu.SavingStolenGoods hits, the game empties the boot and the roof rack in the scene,
    // puts junk there, and deletes the whole save file inventorySave.txt that SaveInventory wrote
    // just before: the home storage shelves, which the theft does not touch, are gone from the
    // save too, so the next load (a load without a save in between) finds them empty
    // (docs/game/world.md). With the fix the home storage is written to the new save file
    // right after the delete, with the same calls SaveInventory makes for it.
    public static class FixStolenGoodsSave
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.StolenGoodsSaveFix);

        // After "ES2.Delete("inventorySave.txt")" in mainMenu.SavingStolenGoods. The theft has
        // cleared the boot and roof lists and the item value lists (ClearBootInventory), so the
        // home storages fill the value lists alone, as the loader expects them after the empty
        // boot and roof.
        public static void KeepHome(mainMenu menu)
        {
            if (!on.On || menu == null || menu.storageInventory == null) { return; }
            var shelves = menu.storageInventory;
            if (shelves.Count < 5) { return; }
            if (shelves[0] != null && shelves[0].transform.childCount > 0) { menu.ClearHome1Inventory(); menu.SaveHome1Inventory(); }
            if (shelves[1] != null && shelves[1].transform.childCount > 0) { menu.ClearHome2Inventory(); menu.SaveHome2Inventory(); }
            if (shelves[2] != null && shelves[2].transform.childCount > 0) { menu.ClearHome3Inventory(); menu.SaveHome3Inventory(); }
            if (shelves[3] != null && shelves[3].transform.childCount > 0) { menu.ClearHome4Inventory(); menu.SaveHome4Inventory(); }
            if (shelves[4] != null && shelves[4].transform.childCount > 0) { menu.ClearHome5Inventory(); menu.SaveHome5Inventory(); }
        }
    }
}
