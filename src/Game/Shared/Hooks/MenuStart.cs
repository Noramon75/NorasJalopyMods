using System;
using static NorasJalopyMods.ModLog;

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
            // Before the reset, which deletes the finished story.
            Start("story vignettes", () => AutoStoryVignettes.KeepFinished());
            // Then the reset, so that every other title-screen mod and the book itself read the reset save.
            Start("hard mode reset", () => BigHardMode.Reset());
            Start("hard mode traffic", () => BigHardMode.LockTraffic(menu));
            Start("pre-compile", () => FixPreCompile.Menu(menu));
            Start("running in the background", () => QolRunInBackground.Attach());
            Start("full screen window", () => QolNoMinimize.Attach());
            Start("menu revving", () => SfxMenuRevving.Attach(menu));
            Start("own radio music", () => SfxRadioMusic.Attach());
            Start("mod menu", () => AutoTitleModMenu.Attach(menu));
            Start("performance display", () => AutoStats.Attach());
#if DEV_CONSOLE
            Start("dev console", () => DevConsole.Attach());
            Start("dev auto start", () => DevAutoStart.Menu(menu));
#endif
        }

        static void Start(string name, Action attach)
        {
            Log(Level.Trace, "title screen start: " + name);
            try { attach(); }
            catch (Exception e) { Log(Level.Error, name + ": attach failed: " + e.Message); }
        }
    }
}
