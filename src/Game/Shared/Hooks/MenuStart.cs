using System;

namespace NorasJalopyMods
{
    // Prefix of MainMenuBook.Start (the title screen): the start point of the mods that begin with
    // the main menu. They start in a fixed order, each on its own, so an exception in one is logged
    // and neither stops the others nor reaches the game's own MainMenuBook.Start. A new mod of this
    // kind is added here.
    public static class MenuStart
    {
        public static void Attach(MainMenuBook menu)
        {
            Start("pre-compile", () => FixPreCompile.Menu(menu));
            Start("menu revving", () => GfxMenuRevving.Attach(menu));
        }

        static void Start(string name, Action attach)
        {
            try { attach(); }
            catch (Exception e) { Settings.Log(name + ": attach failed: " + e.Message); }
        }
    }
}
