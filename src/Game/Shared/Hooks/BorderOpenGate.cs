using System;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Prefix of BorderLogic.OpenGate: Always searched at the border, Automatic route selection, and World info.
    public static class BorderOpenGate
    {
        // Start of BorderLogic.OpenGate: without a selected route the first one on the map is chosen,
        // then the original runs and opens the gate at once.
        public static void EnsureRoute(BorderLogic border)
        {
            try { BigBorderAlwaysSearch.GateOpening(border); }
            catch (Exception e) { Log(Level.Error, "Always searched at the border: " + e.Message); }
            if (!QolAutoRoute.Route && !QolInfoText.Enabled) { return; }
            try
            {
                var generator = border.director == null ? null : border.director.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
                if (QolAutoRoute.RouteFor(generator)) { QolAutoRoute.ChooseRoute(generator, "Border"); }
                // The gate opens only with a route chosen (OpenGate asks for one otherwise): the
                // player crosses this border now (World info's Region).
                if (QolInfoText.Enabled) { QolInfoText.Crossed(generator); }
            }
            catch (Exception e) { Log(Level.Error, "Border route: " + e.Message); }
        }
    }
}
