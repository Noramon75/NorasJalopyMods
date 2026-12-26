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
            Start("world info", () => QolInfoText.Attach());
            Start("weekdays", () => QolWeekdays.Attach(rg));
            Start("fixed time", () => GfxFixedTime.Attach(rg));
            Start("laika berlin", () => CheatLaikaBerlin.Attach(rg));
            Start("laika fan", () => EcoLaikaFan.Attach(rg));
            Start("fuel price boards", () => EcoFuelPrice.Attach(rg));
            Start("monday economy log", () => EcoMondayEconomy.Attach(rg));
            Start("hard mode", () => BigHardMode.Attach(rg));
            // Before the Mini Laika, which copies the car's lenses as they are then.
            Start("repaired headlights", () => QolHeadlightRepair.Attach());
            Start("mini laika", () => AutoMiniLaika.Attach(rg));
            Start("boot sticker", () => AutoBootSticker.Attach(rg));
            Start("story vignettes", () => AutoStoryVignettes.Attach(rg));
            // After the vignettes, which read whether the story is finished.
            Start("story restart", () => AutoStoryRestart.Attach(rg));
            Start("close map", () => QolCloseMapAfterRoute.Attach(rg));
            Start("reroll routes", () => QolRerollRoutes.Attach(rg));
            Start("stuck traffic", () => QolStuckTraffic.Attach(rg));
            Start("time trial", () => BigTimeTrial.Attach(rg));
            Start("no tilt in mid-air", () => CheatNoAirTilt.Attach());
            Start("less tipping", () => QolLessTipping.Attach());
            Start("no handbrake stoppie", () => QolNoHandbrakeStoppie.Attach());
            Start("laika driver", () => QolLaikaDriver.Attach());
            Start("uncle rides along", () => QolUncleRidesAlong.Attach());
            Start("uncle home fix", () => FixUncleHome.Attach(rg));
            Start("uncle head fix", () => FixUncleHead.Attach(rg));
            Start("uncle crash fix", () => FixUncleCrash.Attach(rg));
            Start("uncle shop stop fix", () => FixUncleShopStop.Attach(rg));
            Start("berlin wall fix", () => FixBerlinWall.Attach(rg));
            Start("no particles from the car", () => GfxNoCarParticles.Attach());
            Start("view distance", () => GfxViewDistance.Attach());
            Start("menu click areas", () => FixMenuClicks.Attach());
            Start("torch", () => QolTorch.Attach(rg));
            Start("free mouse fix", () => FixFreeMouse.Attach(rg));
            Start("pause layout", () => AutoPauseLayout.Attach());
            Start("mod menu", () => AutoPauseModMenu.Attach());
            // After the mod menu, whose entry this one goes below.
            Start("story restart menu", () => AutoStoryRestartMenu.Attach());
            Start("performance display", () => AutoStats.Attach());
            Start("own radio music", () => SfxRadioMusic.Attach());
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
