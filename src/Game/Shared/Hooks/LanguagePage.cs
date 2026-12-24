using System;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Prefix of TitleFadeIn.Start (the language page, the scene before the title screen): the start
    // point of what has to begin before the title screen (MenuStart), as there: each on its own.
    public static class LanguagePage
    {
        public static void Attach(TitleFadeIn page)
        {
            Start("running in the background", () => QolRunInBackground.Attach());
            Start("full screen window", () => QolNoMinimize.Attach());
            bool skipped = false;
#if DEV_CONSOLE
            // A test run's language wins over the mod's.
            Start("dev auto start", () => skipped = DevAutoStart.LanguagePage(page));
#endif
            if (!skipped) { Start("language selected automatically", () => QolAutoLanguage.Attach(page)); }
        }

        static void Start(string name, Action attach)
        {
            Log(Level.Trace, "language page start: " + name);
            try { attach(); }
            catch (Exception e) { Log(Level.Error, name + ": attach failed: " + e.Message); }
        }
    }
}
