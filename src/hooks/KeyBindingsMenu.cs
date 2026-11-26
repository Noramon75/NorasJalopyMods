using System.Collections.Generic;
using UnityEngine;

namespace JalopyMod
{
    // A second page on the game's key binding page (title menu MainMenuBook and pause menu
    // mainMenu) for the Extra buttons keys. A "MORE KEYS" button next to "Reset to default"
    // switches between the game's rows and the mod's rows. The mod's rows are clones of the
    // game's rows, placed at the positions of the game's rows in the same columns:
    // On Foot: Run; Driving: Handbrake, Hazard lights, Horn, Ignition; Interactions: Wipers,
    // Lights, Radio. Clicking a key field waits for a key (Escape or a click cancels, Backspace
    // clears the second key). Called from the start of the menus' Update().
    public static class KeyBindingsMenu
    {
        const string PageName = "JalopyModKeys";
        const string ToggleName = "JalopyModKeysToggle";
        const string RowPrefix = "JalopyModKey_";
        const string ToggleMore = "MORE KEYS";
        const string ToggleBack = "GAME KEYS";

        // Column (0 On Foot, 1 Driving, 2 Interactions) and row in that column for each action
        // in KeyBindings.Actions order.
        // As text, see KeyNames.SpriteList.
        const string Columns = "11112220";
        const string Rows = "01230120";
        static int Column(int action) { return Columns[action] - '0'; }
        static int Row(int action) { return Rows[action] - '0'; }

        static GameObject capturing;
        static int captureAction;
        static int captureSlot;
        static float captureStart;
        static Sprite[] captureSprites;
        static Color captureColor;
        static readonly List<GameObject> hiddenRows = new List<GameObject>();

        public static void TickPause(mainMenu menu) { Tick(menu.keyboardInputTarget, menu.keyboardInputUI); }
        public static void TickTitle(MainMenuBook menu) { Tick(menu.keyboardInputTarget, menu.keyboardInputUI); }

        static void Tick(GameObject[] targets, Sprite[] sprites)
        {
            if (targets == null || targets.Length == 0 || targets[0] == null || sprites == null) { return; }
            Transform firstRow = targets[0].transform.parent;
            if (firstRow == null || firstRow.parent == null) { return; }
            Transform options = firstRow.parent;
            Transform page = options.Find(PageName);
            if (!options.gameObject.activeInHierarchy)
            {
                // Page closed: back to the game's rows for the next visit.
                if (page != null && page.gameObject.activeSelf) { ShowPage(options, page, false); }
                if (capturing != null && capturing.transform.IsChildOf(options)) { StopCapture(); }
                return;
            }
            if (page == null)
            {
                page = Build(options, targets, sprites);
                if (page == null) { return; }
            }
            if (capturing != null) { Capture(); return; }
            if (!Input.GetMouseButtonDown(0)) { return; }
            GameObject hit = UICamera.hoveredObject;
            if (hit == null) { return; }
            Transform toggle = options.Find(ToggleName);
            if (toggle != null && hit == toggle.gameObject)
            {
                ShowPage(options, page, !page.gameObject.activeSelf);
                return;
            }
            if (page.gameObject.activeSelf && hit.name == "Default" && hit.transform.parent == options)
            {
                // "Reset to default" on the mod's page also resets the mod's keys.
                KeyBindings.ResetAll();
                Refresh(page, sprites);
                return;
            }
            if (hit.transform.parent != null && hit.transform.parent.parent == page)
            {
                int action = KeyBindings.IndexOf(hit.transform.parent.name.Substring(RowPrefix.Length));
                int slot = hit.name == "Key1" ? 1 : 0;
                if (action >= 0) { StartCapture(hit, action, slot, sprites); }
            }
        }

        // Rows of the game: children of the options object with key fields below them.
        static List<Transform> GameRows(Transform options)
        {
            List<Transform> rows = new List<Transform>();
            for (int i = 0; i < options.childCount; i++)
            {
                Transform c = options.GetChild(i);
                if (c.name == PageName || c.name == ToggleName || c.childCount < 2) { continue; }
                if (c.GetChild(0).GetComponent(typeof(UI2DSprite)) == null) { continue; }
                rows.Add(c);
            }
            return rows;
        }

        static Transform Build(Transform options, GameObject[] targets, Sprite[] sprites)
        {
            Transform template = targets[0].transform.parent;
            List<Transform> rows = GameRows(options);
            if (rows.Count == 0) { return null; }
            // Distinct column positions (x), left to right, and the rows' y positions top down.
            List<float> xs = new List<float>();
            foreach (Transform r in rows) { if (IndexOfClose(xs, r.localPosition.x) < 0) { xs.Add(r.localPosition.x); } }
            xs.Sort();
            List<List<float>> ys = new List<List<float>>();
            for (int c = 0; c < xs.Count; c++) { ys.Add(new List<float>()); }
            foreach (Transform r in rows)
            {
                if (!r.gameObject.activeSelf) { continue; }
                ys[IndexOfClose(xs, r.localPosition.x)].Add(r.localPosition.y);
            }
            foreach (List<float> col in ys) { col.Sort(); col.Reverse(); }
            if (xs.Count < 3) { return null; }

            GameObject pageObject = new GameObject(PageName);
            pageObject.layer = options.gameObject.layer;
            Transform page = pageObject.transform;
            page.parent = options;
            page.localPosition = Vector3.zero;
            page.localRotation = Quaternion.identity;
            page.localScale = Vector3.one;

            for (int a = 0; a < KeyBindings.Actions.Length; a++)
            {
                List<float> col = ys[Column(a)];
                if (Row(a) >= col.Count) { continue; }
                GameObject row = (GameObject)Object.Instantiate(template.gameObject);
                row.name = RowPrefix + KeyBindings.Actions[a];
                row.transform.parent = page;
                row.transform.localPosition = new Vector3(xs[Column(a)], col[Row(a)], template.localPosition.z);
                row.transform.localRotation = template.localRotation;
                row.transform.localScale = template.localScale;
                Strip(row);
                UILabel label = row.GetComponent(typeof(UILabel)) as UILabel;
                if (label != null) { label.text = KeyBindings.Labels[a]; }
                for (int k = 0; k < row.transform.childCount && k < 2; k++)
                {
                    GameObject field = row.transform.GetChild(k).gameObject;
                    field.name = "Key" + k;
                    Strip(field);
                }
            }
            Refresh(page, sprites);
            pageObject.SetActive(false);

            Transform reset = options.Find("Default");
            if (reset != null)
            {
                GameObject toggle = (GameObject)Object.Instantiate(reset.gameObject);
                toggle.name = ToggleName;
                toggle.transform.parent = options;
                toggle.transform.localRotation = reset.localRotation;
                toggle.transform.localScale = reset.localScale;
                // Title menu: the button row is wide, place it left of "Reset to default";
                // pause menu: the buttons are centered, place it above.
                Vector3 p = reset.localPosition;
                toggle.transform.localPosition = p.x > 100f ? new Vector3(p.x - 380f, p.y, p.z) : new Vector3(p.x, p.y + 30f, p.z);
                Strip(toggle);
                UILabel label = toggle.GetComponent(typeof(UILabel)) as UILabel;
                if (label != null) { label.text = ToggleMore; }
            }
            return page;
        }

        static int IndexOfClose(List<float> values, float v)
        {
            for (int i = 0; i < values.Count; i++) { if (Mathf.Abs(values[i] - v) < 20f) { return i; } }
            return -1;
        }

        // Removes the game's click and key handlers from a cloned object.
        static void Strip(GameObject go)
        {
            UIButton button = go.GetComponent(typeof(UIButton)) as UIButton;
            if (button != null) { button.onClick.Clear(); }
            Component c = go.GetComponent(typeof(UIKeyBinding));
            if (c != null) { Object.Destroy(c); }
            c = go.GetComponent("MainMenuClickers");
            if (c != null) { Object.Destroy(c); }
            c = go.GetComponent("UIButtonMessage");
            if (c != null) { Object.Destroy(c); }
        }

        // Hides the game's visible rows while the mod's page is shown and brings back exactly
        // those rows afterwards (rows the game keeps hidden stay hidden).
        static void ShowPage(Transform options, Transform page, bool show)
        {
            if (show)
            {
                hiddenRows.Clear();
                foreach (Transform r in GameRows(options))
                {
                    if (r.gameObject.activeSelf) { hiddenRows.Add(r.gameObject); r.gameObject.SetActive(false); }
                }
            }
            else
            {
                foreach (GameObject r in hiddenRows) { if (r != null) { r.SetActive(true); } }
                hiddenRows.Clear();
            }
            page.gameObject.SetActive(show);
            Transform toggle = options.Find(ToggleName);
            if (toggle != null)
            {
                UILabel label = toggle.GetComponent(typeof(UILabel)) as UILabel;
                if (label != null) { label.text = show ? ToggleBack : ToggleMore; }
            }
        }

        static void Refresh(Transform page, Sprite[] sprites)
        {
            for (int i = 0; i < page.childCount; i++)
            {
                Transform row = page.GetChild(i);
                int action = KeyBindings.IndexOf(row.name.Substring(RowPrefix.Length));
                if (action < 0) { continue; }
                for (int k = 0; k < row.childCount && k < 2; k++) { SetKey(row.GetChild(k).gameObject, KeyBindings.Get(action, k), sprites); }
            }
        }

        // Shows a key's picture on a key field, like mainMenu.UpdateKeyboardInputChange does.
        static void SetKey(GameObject field, string key, Sprite[] sprites)
        {
            int index = KeyNames.SpriteIndex(key);
            Sprite sprite = index > 0 && index - 1 < sprites.Length ? sprites[index - 1] : null;
            UI2DSprite picture = field.GetComponent(typeof(UI2DSprite)) as UI2DSprite;
            if (picture != null) { picture.sprite2D = sprite; }
            UIButton button = field.GetComponent(typeof(UIButton)) as UIButton;
            if (button != null) { button.normalSprite2D = sprite; button.hoverSprite2D = sprite; }
        }

        static void StartCapture(GameObject field, int action, int slot, Sprite[] sprites)
        {
            capturing = field;
            captureAction = action;
            captureSlot = slot;
            captureSprites = sprites;
            captureStart = Time.realtimeSinceStartup;
            UIWidget w = field.GetComponent(typeof(UIWidget)) as UIWidget;
            if (w != null) { captureColor = w.color; w.color = new Color(1f, 0.85f, 0.3f, w.color.a); }
        }

        static void Capture()
        {
            if (Time.realtimeSinceStartup - captureStart < 0.15f) { return; }   // the click that started it
            for (int i = 0; i < KeyNames.Names.Length; i++)
            {
                string key = KeyNames.Names[i];
                if (!Input.GetKeyDown(key)) { continue; }
                if (key == "escape" || key == "mouse 0") { StopCapture(); return; }
                if (key == "backspace" && captureSlot == 1) { key = ""; }
                KeyBindings.Set(captureAction, captureSlot, key);
                SetKey(capturing, key, captureSprites);
                StopCapture();
                return;
            }
        }

        static void StopCapture()
        {
            if (capturing != null)
            {
                UIWidget w = capturing.GetComponent(typeof(UIWidget)) as UIWidget;
                if (w != null) { w.color = captureColor; }
            }
            capturing = null;
            captureSprites = null;
        }
    }
}
