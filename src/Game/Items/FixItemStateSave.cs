namespace NorasJalopyMods
{
    // Fix: Item states in the save (key ItemStateSaveFix). mainMenu.SaveInventory writes the boot,
    // the roof rack, and the home storage, and for every item adds its values (condition, water,
    // fuel and mix, charge, bottle and can levels) to nine lists of mainMenu (componentConditions,
    // componentWaters, …), saved after each item. The game clears these lists only after a load
    // (ClearInventoryLoadDetails), never before a save, so the second save of a session writes the
    // old entries followed by the new ones; loading takes them from the front, so the items get the
    // values of the session's first save (docs/game/items.md). With the fix the lists are cleared
    // before each inventory save, so a save holds one entry per item.
    public static class FixItemStateSave
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.ItemStateSaveFix);

        // Prefix of mainMenu.SaveInventory.
        public static void BeforeSave(mainMenu menu)
        {
            if (on.On && menu != null) { menu.ClearInventoryLoadDetails(); }
        }
    }
}
