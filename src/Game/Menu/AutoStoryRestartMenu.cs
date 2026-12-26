using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // "Restart story" in the pause menu (docs/game/menu.md#restart-story): an entry below "Nora's
    // Mods" while the save holds the finished story. It opens one page with what a restart does and
    // what the points buy; "Restart" at the bottom does it (AutoStoryRestart.Execute). Built like the
    // mod menu (AutoPauseModMenu): no patch site, the entry mirrors the "Optionen" entry, and the page
    // is made of clones of the game's own option widgets.
    public static class AutoStoryRestartMenu
    {
        // From SceneStart.Attach, after the mod menu.
        public static void Attach()
        {
            mainMenu menu = UnityEngine.Object.FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (menu == null || menu.pauseUI == null || menu.pauseUI.Length < 15 || menu.pauseUI[1] == null) { return; }
            if (menu.GetComponent(typeof(StoryRestartPage)) != null) { return; }
            var page = menu.gameObject.AddComponent(typeof(StoryRestartPage)) as StoryRestartPage;
            if (page != null) { page.Init(menu); }
        }
    }

    public class StoryRestartPage : MonoBehaviour
    {
        // mainMenu.isPaused while the page shows (the game uses 0 to 7, the mod menu 8).
        const int PausedHere = 9;
        const string EntryText = "Restart story";
        const float RowStep = 25f;
        const float TopRow = 235f;
        const float StatusY = -245f;
        const float ColumnGap = 80f;
        const float Margin = 60f;
        const int MaxColumnWidth = 620;
        // The headers of the parts and the extras, in rows from the top; the text is above them.
        const float ListRow = 4f;
        // From the last row of a block to the header or line below it.
        const float Gap = 1.5f;

        mainMenu menu;
        MenuRow entry;
        UIWidget template;
        Collider templateCollider;
        bool moved;
        bool open;
        bool backRequested;
        // The question about the points left is open: the next click on Restart is the yes.
        bool confirming;

        GameObject root;
        MenuRow points;
        // The intro's first line, which names the start money.
        MenuRow first;
        MenuRow status;
        readonly MenuRow[] rows = new MenuRow[AutoStoryRestartRules.Count];
        readonly HiddenObjects hidden = new HiddenObjects();
        AutoStoryRestartRules.State state;
        readonly string[] names = new string[AutoStoryRestartRules.Parts];
        bool[] picked = new bool[AutoStoryRestartRules.Count];
        string message = "";

        internal void Init(mainMenu owner)
        {
            menu = owner;
            GameObject options = menu.pauseUI[1];
            template = options.GetComponent(typeof(UIWidget)) as UIWidget;
            templateCollider = options.GetComponent(typeof(Collider)) as Collider;
            entry = MenuRow.Button(options.transform, options.transform.parent, "NJM_StoryRestartEntry");
            entry.SetText(EntryText);
            // Two rows below Optionen: the mod menu's entry lies between them.
            entry.Place(options.transform.localPosition.x, options.transform.localPosition.y - 2f * RowStep);
            entry.Click.Clicked = Open;
            Mirror();
        }

        void Mirror()
        {
            if (entry == null || template == null) { return; }
            bool available = AutoStoryRestart.Available;
            entry.Show(available && template.gameObject.activeSelf);
            if (!available) { return; }
            if (!moved)
            {
                // The entries below move down another row. A story once finished stays so until the
                // scene loads again.
                moved = true;
                foreach (int i in new[] { 2, 3, 8, 10 })
                {
                    if (menu.pauseUI[i] == null) { continue; }
                    Vector3 p = menu.pauseUI[i].transform.localPosition;
                    menu.pauseUI[i].transform.localPosition = new Vector3(p.x, p.y - RowStep, p.z);
                }
            }
            if (entry.Label != null) { entry.Label.alpha = template.alpha; }
            entry.Clickable(templateCollider != null && templateCollider.enabled);
        }

        void LateUpdate()
        {
            try
            {
                if (!open) { Mirror(); return; }
                // After mainMenu.Update, which ignores this isPaused value (as in PauseModMenu).
                if (Input.GetButtonDown("Pause")) { backRequested = true; }
                if (!backRequested) { return; }
                backRequested = false;
                Close();
            }
            catch (Exception e) { Log(Level.Error, "story restart menu failed: " + e); }
        }

        void Open()
        {
            if (open || menu.isPaused != 1 || template == null || template.alpha < 0.95f || !AutoStoryRestart.Available) { return; }
            try
            {
                Array.Clear(names, 0, names.Length);
                state = AutoStoryRestart.Read(names);
                picked = new bool[AutoStoryRestartRules.Count];
                Build();
            }
            catch (Exception e)
            {
                Log(Level.Error, "story restart menu: build failed: " + e);
                if (root != null) { Destroy(root); root = null; }
                return;
            }
            if (root == null) { return; }
            menu.isPaused = PausedHere;
            foreach (int i in new[] { 0, 1, 2, 3, 8, 10 }) { hidden.Hide(menu.pauseUI[i]); }
            entry.Show(false);
            // The message that led here would lie over the page's text.
            MessageOverlay.RemoveNote(AutoStoryRestartRules.Hint);
            open = true;
            confirming = false;
            SetStatus(message = "");
            Refresh();
            Log(Level.Debug, "story restart menu opened: restart " + state.Finished + ", " + state.Points + " points, level " + state.Level);
        }

        void Close()
        {
            Destroy(root);
            root = null;
            hidden.Restore();
            open = false;
            if (menu.isPaused == PausedHere) { menu.isPaused = 1; }
            Mirror();
        }

        // Built afresh at every opening: what is for sale depends on the car and the difficulty.
        void Build()
        {
            GameObject[] ui = menu.pauseUI;
            foreach (int i in new[] { 0, 4, 5, 7, 9 })
            {
                if (ui[i] == null) { Log(Level.Warn, "story restart menu: a widget of the pause menu is missing"); return; }
            }
            Transform button = ui[4].transform, text = ui[5].transform;
            Array.Clear(rows, 0, rows.Length);
            points = first = null;
            root = MenuKit.Group("NJM_StoryRestart", button.parent);
            Transform r = root.transform;
            float width = MenuKit.ScreenWidth(root);
            int full = Mathf.RoundToInt(width - 2 * Margin);

            MenuRow title = MenuRow.Text(ui[0].transform, r, "NJM_StoryRestartTitle");
            title.Place(0f, ui[0].transform.localPosition.y);
            title.SetText(EntryText);
            string[] intro = AutoStoryRestartRules.Intro(state, picked);
            for (int i = 0; i < intro.Length; i++)
            {
                MenuRow line = Line(text, r, i, full);
                line.SetText(intro[i]);
                if (i == 0) { first = line; }
            }
            if (state.Level > 0) { Shop(button, text, r, width, full); }

            status = MenuRow.Text(text, r, "NJM_StoryRestartStatus");
            status.Centred(StatusY, full);
            MenuRow back = MenuRow.Button(ui[9].transform, r, "NJM_StoryRestartBack");
            back.Place(ui[9].transform.localPosition.x, AutoPauseLayout.ButtonsY);
            back.Click.Clicked = () => backRequested = true;
            MenuRow restart = MenuRow.Button(ui[7].transform, r, "NJM_StoryRestartGo");
            restart.Place(ui[7].transform.localPosition.x, AutoPauseLayout.ButtonsY);
            restart.SetText("Restart");
            restart.Click.Clicked = Restart;
        }

        // What the points buy, on Hard and Hard+.
        void Shop(Transform button, Transform text, Transform r, float width, int full)
        {
            int columnWidth = Math.Min(MaxColumnWidth, Mathf.RoundToInt((width - 2 * Margin - ColumnGap) / 2f));
            float left = -ColumnGap / 2f - columnWidth, right = ColumnGap / 2f;
            Header(text, r, "ENGINE PARTS", left, ListRow, columnWidth);
            Header(text, r, "EXTRAS", right, ListRow, columnWidth);
            int parts = Rows(button, r, 0, AutoStoryRestartRules.Parts - 1, left, ListRow, columnWidth);
            int extras = Rows(button, r, AutoStoryRestartRules.FirstExtra, AutoStoryRestartRules.FirstUpgrade - 1, right, ListRow, columnWidth);
            if (parts == 0) { Header(text, r, AutoStoryRestartRules.NoItems, left, ListRow + 1, columnWidth); }
            if (extras == 0) { Header(text, r, AutoStoryRestartRules.NoItems, right, ListRow + 1, columnWidth); }

            // Tyres and start money on the left, dash, roof rack, and tool rack on the right.
            float top = ListRow + Math.Max(1, Math.Max(parts, extras)) + Gap;
            Header(text, r, "PERMANENT", left, top, columnWidth);
            int home = Rows(button, r, AutoStoryRestartRules.MediumTyres, AutoStoryRestartRules.Money5, left, top, columnWidth);
            int car = Rows(button, r, AutoStoryRestartRules.Dash, AutoStoryRestartRules.Count - 1, right, top, columnWidth);
            float below = top + Math.Max(home, car) + Gap;
            points = Line(text, r, below, full);
            Line(text, r, below + 1, full).SetText(AutoStoryRestartRules.NextPointsText(state));
        }

        static float Y(float row) { return TopRow - row * RowStep; }

        static MenuRow Line(Transform template, Transform parent, float row, int width)
        {
            MenuRow line = MenuRow.Text(template, parent, "NJM_StoryRestartText");
            line.Centred(Y(row), width);
            return line;
        }

        static void Header(Transform template, Transform parent, string text, float x, float row, int width)
        {
            MenuRow header = MenuRow.Text(template, parent, "NJM_Header");
            header.Column(x, Y(row), width);
            header.SetText(text);
        }

        void Row(Transform template, Transform parent, int item, float x, float row, int width)
        {
            MenuRow r = rows[item] = MenuRow.Button(template, parent, "NJM_Pick" + item);
            r.Column(x, Y(row), width);
            r.Click.Clicked = () => Clicked(item);
            r.Click.Hovered = over => SetStatus(over ? AutoStoryRestartRules.Blocked(state, picked, item) ?? AutoStoryRestartRules.Describe(state, item) : message);
        }

        // The listed items first..last below the header's row; returns how many.
        int Rows(Transform template, Transform parent, int first, int last, float x, float header, int width)
        {
            int count = 0;
            for (int i = first; i <= last; i++)
            {
                if (AutoStoryRestartRules.Listed(state, i)) { Row(template, parent, i, x, header + ++count, width); }
            }
            return count;
        }

        void Clicked(int item)
        {
            confirming = false;
            SetStatus(message = AutoStoryRestartRules.Toggle(state, picked, item) ?? "");
            Refresh();
        }

        void Restart()
        {
            if (!open) { return; }
            if (!confirming && AutoStoryRestartRules.AsksForLeft(state, picked))
            {
                confirming = true;
                SetStatus(message = AutoStoryRestartRules.LeftQuestion);
                return;
            }
            confirming = false;
            string error = AutoStoryRestart.Execute(menu, picked);
            if (error != null) { SetStatus(message = error); }
        }

        void SetStatus(string text) { if (status != null) { status.SetText(text ?? ""); } }

        void Refresh()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) { continue; }
                rows[i].SetText(AutoStoryRestartRules.RowText(state, picked, i, i < names.Length ? names[i] : null));
                bool dear = !picked[i] && AutoStoryRestartRules.Price(i) > AutoStoryRestartRules.Left(state, picked);
                rows[i].Blocked(!picked[i] && (dear || AutoStoryRestartRules.Blocked(state, picked, i) != null));
            }
            if (first != null) { first.SetText(AutoStoryRestartRules.Intro(state, picked)[0]); }
            if (points != null) { points.SetText(AutoStoryRestartRules.PointsText(state, picked)); }
        }
    }
}
