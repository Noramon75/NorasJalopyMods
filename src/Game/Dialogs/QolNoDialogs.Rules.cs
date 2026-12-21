using System.Collections.Generic;
using System.Globalization;

namespace NorasJalopyMods
{
    // Pure rules of Dialogs hidden (docs/game/dialogs.md), engine-free so the app-side tests can check
    // them: the hint that stands in for the border guard's hidden fine lines.
    internal static class QolNoDialogsRules
    {
        // "Fine to pay: 60 (4 banned, 1 stolen)", or "Not enough money for the fine: ..." after a
        // payment the wallet could not cover. The reasons are counts only; offences are the driving
        // offences paid with this fine (0 when they come as a payment of their own). The amount as
        // the wallet note shows it: with Money with cents "60.00".
        public static string FineHint(int amount, bool cents, int banned, int stolen, int offences, bool shortOfMoney)
        {
            string money = cents ? EcoMoneyCentsRules.Text(amount, 0) : amount.ToString(CultureInfo.InvariantCulture);
            var reasons = new List<string>();
            if (banned > 0) { reasons.Add(banned.ToString(CultureInfo.InvariantCulture) + " banned"); }
            if (stolen > 0) { reasons.Add(stolen.ToString(CultureInfo.InvariantCulture) + " stolen"); }
            if (offences > 0)
            {
                reasons.Add(offences.ToString(CultureInfo.InvariantCulture) + (offences == 1 ? " driving offence" : " driving offences"));
            }
            string text = (shortOfMoney ? "Not enough money for the fine: " : "Fine to pay: ") + money;
            return reasons.Count == 0 ? text : text + " (" + string.Join(", ", reasons.ToArray()) + ")";
        }

        // Whether the goods fine and an owed driving fine are paid together (Dialogs hidden, guard
        // hidden): goods were found, a driving fine is owed, and the funds cover both.
        public static bool Together(int goodsFine, int penaltyFare, int funds)
        {
            return goodsFine > 0 && penaltyFare > 0 && (long)goodsFine + penaltyFare <= funds;
        }

        // The driving offences in a penalty fare: each adds the rate per offence (10, Hard mode's
        // rate in Hard mode); a remainder counts as one more.
        public static int Offences(int penaltyFare, int perOffence)
        {
            if (penaltyFare <= 0 || perOffence <= 0) { return 0; }
            return (penaltyFare + perOffence - 1) / perOffence;
        }
    }
}
