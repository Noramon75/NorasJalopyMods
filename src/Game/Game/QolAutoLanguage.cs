using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Language selected automatically (QoL > Game, key AutoLanguage), docs/game/game.md. The language page
    // (TitleFadeIn) fades in the developer's logo and then the flags at every start; a flag switches
    // the language and loads the title screen (TitleFadeIn.StartGame). The mod does that as soon as the
    // logo is there in full: the engine shows the last picture of a scene until the next one is
    // loaded, so the logo stays on the screen meanwhile. The game keeps the last language in the
    // player preference M2H_lastLanguage, from which the class Language starts.
    public static class QolAutoLanguage
    {
        const string LastLanguage = "M2H_lastLanguage";
        static readonly ModSwitch language = new ModSwitch(ModKeys.AutoLanguage);

        // From LanguagePage.Attach. Read before Language is used, which sets the preference itself.
        internal static void Attach(TitleFadeIn page)
        {
            string code = QolAutoLanguageRules.Code(language.Value, PlayerPrefs.GetString(LastLanguage, string.Empty));
            if (page == null || code == null) { return; }
            if (!Language.SwitchLanguage(code)) { Log(Level.Warn, "Language: " + code + " not available, the game asks"); return; }
            Log(Level.Info, "Language: " + code + " (" + language.Value + ")");
            ((LogoWait)page.gameObject.AddComponent(typeof(LogoWait))).page = page;
        }
    }

    // Goes on to the title screen when the logo's text, its last part (TitleFadeIn.FireText), has
    // faded in, or at a click or key.
    public class LogoWait : MonoBehaviour
    {
        // How long the full logo is seen at least, and the latest moment to go on, well before the
        // page itself fades the logo out again (3 s after its text began).
        const float Shown = 0.5f, Latest = 3.5f;

        internal TitleFadeIn page;
        float began, full = -1f;

        void Start() { began = Time.realtimeSinceStartup; }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (full < 0f && Faded()) { full = now; }
            if (!Input.anyKeyDown && !(full >= 0f && now - full >= Shown) && now - began < Latest) { return; }
            enabled = false;
            page.StartGame();
        }

        // The page starts the text's fade itself; the tween switches itself off at its end.
        bool Faded()
        {
            if (page.textObject1 == null) { return false; }
            TweenAlpha fade = page.textObject1.GetComponent(typeof(TweenAlpha)) as TweenAlpha;
            return fade != null && !fade.enabled;
        }
    }
}
