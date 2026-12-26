using UnityEngine;

namespace NorasJalopyMods
{
    // Game keeps running in the background (QoL > Game, key RunInBackground), docs/game/game.md. The
    // engine stops its loop while the game's window is not in front, unless
    // Application.runInBackground is set. An object that outlives the scenes keeps that setting
    // like the switch, from the language page on, the first scene with mod code.
    public static class QolRunInBackground
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.RunInBackground);
        static GameObject keeper;

        internal static bool On { get { return on.On; } }

        // From LanguagePage and, when the game skips that page, MenuStart.
        internal static void Attach()
        {
            if (keeper != null) { return; }
            keeper = new GameObject("NJM_RunInBackground");
            Object.DontDestroyOnLoad(keeper);
            keeper.AddComponent(typeof(RunInBackgroundKeeper));
        }
    }

    public class RunInBackgroundKeeper : MonoBehaviour
    {
        bool game;

        void Awake()
        {
            game = Application.runInBackground;
            Keep();
        }

        void Update() { Keep(); }

        void Keep()
        {
            bool wanted = QolRunInBackground.On || game;
            if (Application.runInBackground != wanted) { Application.runInBackground = wanted; }
        }
    }
}
