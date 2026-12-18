using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolNewspaperLanguages: patch sites (game side: Motel/QolNewspaperLanguages.cs).
    internal static class QolNewspaperLanguagesPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NewspaperKeep"] = 1,
            ["NewspaperHeadline"] = 180,
            ["NewspaperFit"] = 12,
        };

        // The parameterless methods of Newspaper that set a headline: one per economy state, and
        // its variant for a morning at the motel.
        internal static readonly string[] HeadlineMethods =
        {
            "EconomyState1", "EconomyState2", "EconomyState3", "EconomyState4", "EconomyState5", "EconomyState6",
            "EconomyState1_FromStart", "EconomyState2_FromStart", "EconomyState3_FromStart", "EconomyState4_FromStart", "EconomyState5_FromStart", "EconomyState6_FromStart",
        };

        // - Newspaper.Start (coroutine): the "Object.Destroy(gameObject)" of the language check
        //   goes through QolNewspaperLanguages.Keep, which skips it.
        // - The headline methods: every "Language.Get(key, sheet)" goes through
        //   QolNewspaperLanguages.Headline (same stack, remembers the key), and a postfix passes
        //   the newspaper to QolNewspaperLanguages.Fit.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["NewspaperKeep"] = Swap(CoroutineMoveNext(module, "Newspaper", "Start"),
                "System.Void UnityEngine.Object::Destroy(UnityEngine.Object)", refs.Get("QolNewspaperLanguages", "Keep"));
            var headline = refs.Get("QolNewspaperLanguages", "Headline");
            var fit = refs.Get("QolNewspaperLanguages", "Fit");
            int swapped = 0;
            int fitted = 0;
            foreach (string name in HeadlineMethods)
            {
                var method = FindMethod(module, "Newspaper", name);
                swapped += Swap(method, "System.String Language::Get(System.String,System.String)", headline);
                fitted += Postfix(method, fit);
            }
            counts["NewspaperHeadline"] = swapped;
            counts["NewspaperFit"] = fitted;
        }
    }
}
