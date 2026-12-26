using System.Collections.Generic;

namespace NorasJalopyMods
{
    // Passport handed over automatically (HelperBorderWindow, hook BorderUpdate): the passport is handed
    // over the way the player does it. docs/game/border.md.
    public static class QolAutoPassport
    {
        static readonly ModSwitch passport = new ModSwitch(ModKeys.AutoPassport);
        internal static readonly Dictionary<int, bool> handed = new Dictionary<int, bool>();

        internal static bool Passport
        {
            get
            {
                return passport.On;
            }
        }
    }
}
