using System.Reflection;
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
            PauseBackdrop.Attach(menu);
            PauseNotepad.Attach(menu);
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

    // Puts the inspector notepad away while the pause menu is open. DragRigidbody.Update shows and hides
    // it (componentUI) by what the player aims at, and mainMenu.Pause disables that script, so an open
    // notepad would stay over the right side of the menu.
    public class PauseNotepad : MonoBehaviour
    {
        static readonly FieldInfo shownPart = typeof(DragRigidbody).GetField("hitEngineComponent", BindingFlags.NonPublic | BindingFlags.Instance);
        mainMenu menu;

        internal static void Attach(mainMenu menu)
        {
            if (menu.GetComponent(typeof(PauseNotepad)) != null) { return; }
            ((PauseNotepad)menu.gameObject.AddComponent(typeof(PauseNotepad))).menu = menu;
        }

        void Update()
        {
            // 0 running, 2 resuming (the script is on again and may show the notepad).
            if (menu.isPaused == 0 || menu.isPaused == 2) { return; }
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null || hands.enabled || hands.componentUI == null || !hands.componentUI.activeSelf) { return; }
            iTween.Stop(hands.componentUI);
            hands.ComponentUIOff();
            // The game opens the notepad of a car part only when the part aimed at changes; forgotten,
            // the same part opens it again when the game goes on.
            if (shownPart != null) { shownPart.SetValue(hands, null); }
            ModLog.Log(Level.Debug, "pause layout: notepad put away");
        }
    }

    // A light, half-transparent white field behind the pause menu, between the black bars, so its
    // grey text stays readable over a dark or busy scene. The bars are the eyelids (mainMenu.topEyeLid
    // and bottomEyeLid, flat meshes in front of the main camera that the pause menu squints to local
    // y +-0.65); the field is a copy of the top lid in the same place in front of the camera, between
    // the two squinted lids, with a transparent white texture. The menu's text is drawn by the UI
    // camera afterwards, so it lies on top. It fades in while the game is paused and out when it goes
    // on (mainMenu.isPaused: 0 running, 2 resuming); the real clock drives the fade (time scale 0).
    public class PauseBackdrop : MonoBehaviour
    {
        const float Alpha = 0.35f;
        const float FadeSeconds = 0.3f;
        // The lids' local y while the pause menu is open (mainMenu.Squint).
        const float SquintY = 0.65f;
        const string Name = "NJM_PauseBackdrop";
        const float BehindLids = 0.01f;

        mainMenu menu;
        Renderer field;
        Texture2D texture;
        float alpha = -1f;
        float last;

        internal static void Attach(mainMenu menu)
        {
            GameObject lid = menu.topEyeLid;
            if (lid == null || lid.transform.parent == null || lid.transform.parent.Find(Name) != null) { return; }
            MeshFilter mesh = lid.GetComponent(typeof(MeshFilter)) as MeshFilter;
            if (mesh == null || mesh.sharedMesh == null) { return; }
            Transform parent = lid.transform.parent;
            // The lid's extent along the parent's y, relative to its own position (scale and rotation included).
            Bounds b = mesh.sharedMesh.bounds;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                float y = parent.InverseTransformPoint(lid.transform.TransformPoint(corner)).y - lid.transform.localPosition.y;
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
            float gap = 2f * (SquintY + minY);
            if (gap <= 0f || maxY - minY <= 0f) { return; }
            var go = (GameObject)Object.Instantiate(lid);
            go.name = Name;
            go.transform.parent = parent;
            go.transform.localRotation = lid.transform.localRotation;
            Vector3 scale = lid.transform.localScale;
            go.transform.localScale = new Vector3(scale.x, scale.y * gap / (maxY - minY), scale.z);
            Vector3 p = lid.transform.localPosition;
            // A little behind the lids, so where they reach over it they cover it.
            go.transform.localPosition = new Vector3(p.x, 0f, p.z + BehindLids);
            foreach (Component c in go.GetComponents(typeof(Component)))
            {
                if (c is Transform || c is MeshFilter || c is MeshRenderer) { continue; }
                Object.Destroy(c);
            }
            var backdrop = go.AddComponent(typeof(PauseBackdrop)) as PauseBackdrop;
            backdrop.menu = menu;
            backdrop.field = go.GetComponent(typeof(MeshRenderer)) as Renderer;
            backdrop.texture = new Texture2D(1, 1);
            Shader shader = Shader.Find("Unlit/Transparent Colored");
            if (backdrop.field == null || shader == null) { Object.Destroy(go); return; }
            backdrop.field.sharedMaterial = new Material(shader) { mainTexture = backdrop.texture };
            backdrop.SetAlpha(0f);
            ModLog.Log(Level.Debug, "pause backdrop: lid extent " + minY.ToString("0.###") + " to " + maxY.ToString("0.###") + ", field height " + gap.ToString("0.###") + ", scale " + go.transform.localScale);
            backdrop.last = Time.realtimeSinceStartup;
        }

        void SetAlpha(float a)
        {
            alpha = a;
            texture.SetPixel(0, 0, new Color(1f, 1f, 1f, a));
            texture.Apply();
            field.enabled = a > 0f;
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            float step = (now - last) / FadeSeconds * Alpha;
            last = now;
            if (menu == null || field == null) { return; }
            float target = menu.isPaused != 0 && menu.isPaused != 2 ? Alpha : 0f;
            if (!Mathf.Approximately(alpha, target)) { SetAlpha(Mathf.MoveTowards(alpha, target, step)); }
        }
    }
}
