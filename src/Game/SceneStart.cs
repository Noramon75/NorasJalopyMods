using System;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Prefix of RouteGenerator.Start (the game scene): the start point of the mods that begin with
    // the scene and need no patch site of their own. They start in a fixed order, each on its own,
    // so an exception in one is logged and neither stops the others nor reaches the game's own
    // RouteGenerator.Start (which builds the world). A new mod of this kind is added here.
    public static class SceneStart
    {
        public static void Attach(RouteGenerator rg)
        {
            Start("world info", () => InfoText.Attach());
            Start("fixed time", () => TimeOfDay.Attach(rg));
            Start("laika berlin", () => LaikaBerlin.Attach(rg));
            Start("mini laika", () => MiniLaika.Attach(rg));
            Start("close map", () => MapAutoClose.Attach(rg));
            Start("no tilt in mid-air", () => NoAirTilt.Attach());
            Start("laika driver", () => LaikaDriver.Attach());
            Start("uncle rides along", () => UncleRidesAlong.Attach());
            Start("no particles from the car", () => Dust.Attach());
            Start("view distance", () => ViewDistance.Attach());
#if DEV_CONSOLE
            Start("dev console", () => DevConsole.Attach());
#endif
        }

        static void Start(string name, Action attach)
        {
            Log(Level.Trace, "scene start: " + name);
            try { attach(); }
            catch (Exception e) { Log(Level.Error, name + ": attach failed: " + e.Message); }
        }
    }
}
