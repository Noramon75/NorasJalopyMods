using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Pause menu layout (docs/game/menu.md#pause-menu-layout): more room on the pause menu's pages,
    // active whenever the mod assembly runs, with no switch and no mods.ini key (so it counts for
    // neither AnyModActive nor CheatsActive). The title moves up and the buttons at the bottom of
    // the option page and the key binding page move down, both still inside the black bars of the
    // pause screen (the eyelids, at about +-289 UI units while paused, at 16:9).
    //
    // The pause menu's widgets have fixed positions in the scene: no anchor, and no game code sets
    // a position, so a move here stays. The targets are absolute, so a second call changes nothing.
    public static class AutoPauseLayout
    {
        // The title's centre (22 units high; the game has 260).
        public const float TitleY = 270f;
        // The centre of Akzeptieren and Zurück (22 units high; the game has -200).
        public const float ButtonsY = -275f;
        // The key binding page's "reset to default" stays 30 units above its Accept and Back.
        const float DefaultAboveButtons = 30f;

        // From SceneStart.Attach (start of RouteGenerator.Start, the game scene).
        public static void Attach()
        {
            mainMenu menu = Object.FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (menu == null || menu.pauseUI == null || menu.pauseUI.Length < 10) { return; }
            SetY(menu.pauseUI[0], TitleY);
            // Akzeptieren and Zurück of the option page.
            SetY(menu.pauseUI[7], ButtonsY);
            SetY(menu.pauseUI[9], ButtonsY);
            if (menu.controllerOptions != null)
            {
                Transform keys = menu.controllerOptions.transform;
                SetY(MenuKit.Child(keys, "Accept"), ButtonsY);
                SetY(MenuKit.Child(keys, "Back"), ButtonsY);
                SetY(MenuKit.Child(keys, "Default"), ButtonsY + DefaultAboveButtons);
            }
            Log(Level.Debug, "pause layout: title at " + TitleY + ", buttons at " + ButtonsY);
        }

        static void SetY(GameObject go, float y)
        {
            if (go != null) { SetY(go.transform, y); }
        }

        static void SetY(Transform t, float y)
        {
            if (t == null) { return; }
            Vector3 p = t.localPosition;
            t.localPosition = new Vector3(p.x, y, p.z);
        }
    }
}
