using System.Collections.Generic;

namespace NorasJalopyMods
{
    // Automatic passport handover (HelperBorderWindow, hook BorderUpdate): the passport is handed
    // over the way the player does it. docs/border-and-money.md.
    public static class QolAutoPassport
    {
        static bool? passport;
        internal static readonly Dictionary<int, bool> handed = new Dictionary<int, bool>();

        internal static bool Passport
        {
            get
            {
                if (passport == null) { passport = Settings.On(ModKeys.AutoPassport); }
                return passport.Value;
            }
        }
    }
}
