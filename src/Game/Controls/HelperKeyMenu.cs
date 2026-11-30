using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // The Extra key bindings pages on the game's key binding page, in the title menu (MainMenuBook)
    // and the pause menu (mainMenu) (the game's own page has no room for the
    // mod's actions). A "KEYS n/3" button, a clone of Accept, cycles the game's page (1), page 2 and
    // page 3 (KeyBindingsFormat.PageColumns). The rows are clones of the game's first row of each
    // column, so fonts, positions, and key pictures match; while page 2 or 3 shows, the game's rows
    // and headers are hidden and come back on page 1.
    //
    // Hooks: OpenedTitle/OpenedPause (postfix of the open methods) build the page once and start a
    // working copy of the keys; SaveTitle/SavePause (prefix of SaveKeyBindings, called by Accept)
    // write keys.ini; DiscardTitle/DiscardPause (prefix of ResetKeyBindingsToPrevSetting, called by
    // Back and Escape) drop the working copy; ResetTitle/ResetPause (skip-prefix of
    // ResetKeyInputToDefault) reset only the mod's keys while page 2 or 3 shows. With Extra key
    // bindings off every hook returns at once and the game's page stays as it is.
    public static class HelperKeyMenu
    {
        internal const string RootName = "NJM_KeyPages";

        static bool? on;
        static Dictionary<string, string[]> work;
        static MainMenuBook openTitle;
        static mainMenu openPause;
        static List<string> captureKeys;

        static bool On
        {
            get
            {
                if (on == null) { on = Settings.On(ModKeys.ExtraButtons); }
                return on.Value;
            }
        }

        public static void OpenedTitle(MainMenuBook menu)
        {
            if (!On || menu == null) { return; }
            Guard("open (title)", () => Opened(menu.optionsKeyInputs, menu.keyboardInputUI, menu.inputStringLibrary, menu, null));
        }

        public static void OpenedPause(mainMenu menu)
        {
            if (!On || menu == null) { return; }
            Guard("open (pause)", () => Opened(menu.controllerOptions, menu.keyboardInputUI, menu.inputStringLibrary, null, menu));
        }

        public static void SaveTitle(MainMenuBook menu)
        {
            if (!On || menu == null) { return; }
            Guard("save (title)", () => Close(menu.optionsKeyInputs, true));
        }

        public static void SavePause(mainMenu menu)
        {
            if (!On || menu == null) { return; }
            Guard("save (pause)", () => Close(menu.controllerOptions, true));
        }

        public static void DiscardTitle(MainMenuBook menu)
        {
            if (!On || menu == null) { return; }
            Guard("discard (title)", () => Close(menu.optionsKeyInputs, false));
        }

        public static void DiscardPause(mainMenu menu)
        {
            if (!On || menu == null) { return; }
            Guard("discard (pause)", () => Close(menu.controllerOptions, false));
        }

        // True skips the game's ResetKeyInputToDefault: on page 2 or 3 "Reset to default" resets the
        // mod's keys only; on the game's page the game resets its own keys as before.
        public static bool ResetTitle(MainMenuBook menu)
        {
            if (!On || menu == null) { return false; }
            bool skip = false;
            Guard("reset (title)", () => skip = Reset(menu.optionsKeyInputs));
            return skip;
        }

        public static bool ResetPause(mainMenu menu)
        {
            if (!On || menu == null) { return false; }
            bool skip = false;
            Guard("reset (pause)", () => skip = Reset(menu.controllerOptions));
            return skip;
        }

        // A hook must never break the game's menu.
        static void Guard(string what, Action action)
        {
            try { action(); }
            catch (Exception e) { Log(Level.Error, "key page " + what + " failed: " + e); }
        }

        internal static void Debug(string message)
        {
            Log(Level.Debug, message);
        }

        static void Opened(GameObject options, Sprite[] sprites, string[] library, MainMenuBook title, mainMenu pause)
        {
            if (options == null || sprites == null || library == null) { return; }
            KeyPage page = Find(options) ?? KeyPage.Build(options, sprites, library, title, pause);
            if (page == null) { return; }
            work = HelperKeyBindings.Current();
            openTitle = title;
            openPause = pause;
            page.Show(0);
            Debug("key page opened (" + (title != null ? "title" : "pause") + ")");
        }

        // Accept and Back close the game's page first, then call SaveKeyBindings or
        // ResetKeyBindingsToPrevSetting; the page is inactive here, so the game's rows can be
        // shown again safely.
        static void Close(GameObject options, bool save)
        {
            KeyPage page = Find(options);
            if (page != null) { page.Show(0); }
            if (work == null) { return; }
            Dictionary<string, string[]> next = work;
            work = null;
            if (!save) { Debug("key page: changes discarded"); return; }
            Dictionary<string, string[]> current = HelperKeyBindings.Current();
            List<string> changed = KeyBindingsFormat.Changed(current, next);
            if (changed.Count == 0) { Debug("key page: accepted without changes"); return; }
            HelperKeyBindings.Save(next);
            var parts = new List<string>();
            foreach (string id in changed) { parts.Add(id + "=" + next[id][0] + "," + next[id][1]); }
            Log(Level.Info, "keys saved to " + HelperKeyBindings.FilePath + ": " + string.Join("; ", parts.ToArray()));
        }

        static bool Reset(GameObject options)
        {
            KeyPage page = Find(options);
            if (page == null || page.Shown == 0 || work == null) { return false; }
            work = KeyBindingsFormat.Defaults();
            page.StopCapture();
            page.Refresh();
            Debug("key page: mod keys reset to the defaults");
            return true;
        }

        static KeyPage Find(GameObject options)
        {
            if (options == null) { return null; }
            Transform root = KeyPage.Child(options.transform, RootName);
            return root == null ? null : root.GetComponent(typeof(KeyPage)) as KeyPage;
        }

        internal static string Key(string id, int slot)
        {
            string[] slots;
            if (work == null || !work.TryGetValue(id, out slots) || slot >= slots.Length) { return ""; }
            return slots[slot] ?? "";
        }

        internal static void Set(string id, int slot, string key)
        {
            string[] slots;
            if (work == null || !work.TryGetValue(id, out slots) || slot >= slots.Length) { return; }
            slots[slot] = key;
            Debug("key page: " + id + " slot " + (slot + 1) + " = '" + key + "'");
        }

        internal static List<KeyConflict> Conflicts()
        {
            if (work == null) { return new List<KeyConflict>(); }
            // The game's current bindings, edits on its own page included.
            string[] assigned = openTitle != null ? openTitle.assignedInputStrings : openPause != null ? openPause.assignedInputStrings : null;
            return KeyBindingsFormat.Conflicts(work, assigned);
        }

        // Key names the capture listens for: the menu's inputStringLibrary (each name once), without
        // mouse buttons (mouse 0 is the click, mouse 1 closes the title book) and without names
        // Unity rejects. The scene holds the quote and backslash keys typed escaped ("\"", "\\"),
        // which make Input.GetKey throw; in 1.2.1 that broke every letter press.
        internal static List<string> CaptureKeys(string[] library)
        {
            if (captureKeys != null) { return captureKeys; }
            var list = new List<string>();
            foreach (string name in library)
            {
                if (string.IsNullOrEmpty(name) || list.Contains(name) || name.StartsWith("mouse", StringComparison.Ordinal)) { continue; }
                if (!KeyBindingsFormat.IsValidKeyName(name)) { continue; }
                try { Input.GetKey(name); list.Add(name); }
                catch (Exception) { }
            }
            captureKeys = list;
            Debug("key page: " + list.Count + " key names");
            return list;
        }
    }

    // The page controller on NJM_KeyPages, a child of the game's InputOptions object; it holds the
    // pages, the toggle, and the key capture. Its Update runs while the game's page is open (also
    // while the game is paused: times use Time.realtimeSinceStartup).
    public class KeyPage : MonoBehaviour
    {
        const float CaptureGuard = 0.15f;
        static readonly Color Capturing = new Color(1f, 0.85f, 0.3f, 1f);
        static readonly Color Conflict = new Color(1f, 0.3f, 0.3f, 1f);
        static readonly string[] Kept = { "Default", "Accept", "Back" };
        static readonly FieldInfo BookClosed = typeof(MainMenuBook).GetField("bookClosed", BindingFlags.NonPublic | BindingFlags.Instance);

        GameObject options;
        Sprite[] sprites;
        string[] library;
        MainMenuBook title;
        mainMenu pause;
        readonly GameObject[] pages = new GameObject[2];
        UILabel toggleLabel;
        readonly List<KeyBox> boxes = new List<KeyBox>();
        readonly List<UILabel> hints = new List<UILabel>();
        Color hintColor = Color.white;
        readonly List<GameObject> hidden = new List<GameObject>();

        KeyBox capturing;
        float captureStart;
        KeyBox cancelled;
        float cancelledAt;
        // Menu input blocked during a capture, restored a frame after it ends.
        Behaviour escChecker;
        bool blockedEsc;
        bool blockedBook;
        bool blockedPause;
        int restoreFrame = -1;

        public int Shown { get; private set; }

        internal static KeyPage Build(GameObject options, Sprite[] sprites, string[] library, MainMenuBook title, mainMenu pause)
        {
            Transform t = options.transform;
            Transform[] rowTemplates = { Child(t, "Forward"), Child(t, "Accelerate"), Child(t, "Pickup / Interact") };
            Transform[] headerTemplates = { Child(t, "On Foot"), Child(t, "Driving"), Child(t, "Interactions") };
            Transform accept = Child(t, "Accept");
            Transform reset = Child(t, "Default");
            foreach (Transform x in new[] { rowTemplates[0], rowTemplates[1], rowTemplates[2], headerTemplates[0], headerTemplates[1], headerTemplates[2], accept, reset })
            {
                if (x == null) { Log(Level.Warn, "key page: a template of the game's key page is missing; no extra pages"); return null; }
            }

            var rootGo = new GameObject(HelperKeyMenu.RootName);
            rootGo.layer = options.layer;
            Transform root = rootGo.transform;
            root.parent = t;
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one;
            KeyPage page = rootGo.AddComponent(typeof(KeyPage)) as KeyPage;
            if ((object)page == null) { Object.Destroy(rootGo); Log(Level.Warn, "key page: component could not be added"); return null; }
            page.options = options;
            page.sprites = sprites;
            page.library = library;
            page.title = title;
            page.pause = pause;
            page.escChecker = options.GetComponent(typeof(EscChecker)) as Behaviour;
            HelperKeyMenu.CaptureKeys(library);

            for (int p = 0; p < page.pages.Length; p++)
            {
                var pageGo = new GameObject("NJM_KeyPage" + (p + 2));
                pageGo.layer = options.layer;
                pageGo.transform.parent = root;
                pageGo.transform.localPosition = Vector3.zero;
                pageGo.transform.localRotation = Quaternion.identity;
                pageGo.transform.localScale = Vector3.one;
                page.pages[p] = pageGo;
                for (int c = 0; c < 3; c++)
                {
                    List<float> ys = RowYs(t, rowTemplates[c]);
                    string header = KeyBindingsFormat.PageHeaders[p][c];
                    if (header.Length > 0)
                    {
                        UILabel h = Clone(headerTemplates[c], pageGo.transform).GetComponent(typeof(UILabel)) as UILabel;
                        if (h != null) { h.overflowMethod = UILabel.Overflow.ResizeFreely; h.text = header; }
                    }
                    string[] ids = KeyBindingsFormat.PageColumns[p][c];
                    if (ids.Length == 0)
                    {
                        // The conflict list: label-only clones of the column's row.
                        for (int k = 0; k < KeyBindingsFormat.MaxRows; k++) { page.hints.Add(HintLine(rowTemplates[c], pageGo.transform, Y(ys, k))); }
                        if (page.hints.Count > 0 && page.hints[0] != null) { page.hintColor = page.hints[0].color; }
                    }
                    for (int k = 0; k < ids.Length; k++) { page.AddRow(rowTemplates[c], pageGo.transform, Y(ys, k), ids[k]); }
                }
                pageGo.SetActive(false);
            }

            // The toggle, a clone of Accept so its text has the size of ACCEPT and BACK (1.2.1 cloned
            // Default, whose label shrinks to fit 220 units). Title: left of Reset to default in the
            // bottom bar; pause: left of it, below the first column.
            GameObject toggle = Clone(accept, root);
            Strip(toggle);
            toggle.transform.localPosition = title != null
                ? new Vector3(-150f, reset.localPosition.y, accept.localPosition.z)
                : new Vector3(reset.localPosition.x - 300f, reset.localPosition.y, accept.localPosition.z);
            page.toggleLabel = toggle.GetComponent(typeof(UILabel)) as UILabel;
            if (page.toggleLabel != null && page.toggleLabel.overflowMethod == UILabel.Overflow.ShrinkContent)
            {
                page.toggleLabel.width = Math.Max(page.toggleLabel.width, 170);
            }
            KeyBox toggleBox = toggle.AddComponent(typeof(KeyBox)) as KeyBox;
            if (toggleBox != null) { toggleBox.Init(page, null, -1); }
            Log(Level.Info, "key page built (" + (title != null ? "title" : "pause") + "): " + page.boxes.Count + " key boxes");
            return page;
        }

        // Children of InputOptions in the template's column (same x) that are rows (they have key
        // boxes), top down, also the ones the game keeps hidden (Item 3), so the mod's rows sit
        // exactly on the game's rows.
        static List<float> RowYs(Transform options, Transform template)
        {
            var ys = new List<float>();
            for (int i = 0; i < options.childCount; i++)
            {
                Transform c = options.GetChild(i);
                if (Mathf.Abs(c.localPosition.x - template.localPosition.x) > 5f || c.childCount < 2) { continue; }
                if (c.GetChild(0).GetComponent(typeof(UI2DSprite)) == null) { continue; }
                ys.Add(c.localPosition.y);
            }
            ys.Sort();
            ys.Reverse();
            if (ys.Count == 0) { ys.Add(template.localPosition.y); }
            return ys;
        }

        // Row k of a column: the game's row position where there is one, below it the game's mean step.
        static float Y(List<float> ys, int k)
        {
            if (k < ys.Count) { return ys[k]; }
            float step = ys.Count > 1 ? (ys[ys.Count - 1] - ys[0]) / (ys.Count - 1) : -61f;
            return ys[ys.Count - 1] + step * (k - ys.Count + 1);
        }

        void AddRow(Transform template, Transform parent, float y, string id)
        {
            KeyAction action = KeyBindingsFormat.Find(id);
            if (action == null) { return; }
            GameObject row = Clone(template, parent);
            row.transform.localPosition = new Vector3(template.localPosition.x, y, template.localPosition.z);
            row.name = "NJM_" + id;
            // The pause copy's row labels Backward, Left Strafe, Right Strafe, and Crouch carry a stray
            // InvertMouse button (game bug); the template is Forward, but strip the row anyway.
            StripRow(row);
            var keys = new List<Transform>();
            for (int i = 0; i < row.transform.childCount; i++)
            {
                Transform c = row.transform.GetChild(i);
                if (c.GetComponent(typeof(UI2DSprite)) != null) { keys.Add(c); }
            }
            keys.Sort((a, b) => a.localPosition.x.CompareTo(b.localPosition.x));
            UILabel label = row.GetComponent(typeof(UILabel)) as UILabel;
            if (label != null)
            {
                label.text = action.Name;
                // Shrink only text that would run into the first key box (40 units wide, centred).
                if (keys.Count > 0)
                {
                    label.overflowMethod = UILabel.Overflow.ShrinkContent;
                    label.width = Math.Max(60, Mathf.RoundToInt(keys[0].localPosition.x) - 32);
                }
            }
            for (int s = 0; s < keys.Count && s < KeyBindingsFormat.Slots; s++)
            {
                GameObject field = keys[s].gameObject;
                field.name = "NJM_Key" + (s + 1);
                Strip(field);
                KeyBox box = field.AddComponent(typeof(KeyBox)) as KeyBox;
                if (box == null) { continue; }
                box.Init(this, id, s);
                boxes.Add(box);
            }
        }

        static UILabel HintLine(Transform template, Transform parent, float y)
        {
            GameObject line = Clone(template, parent);
            line.name = "NJM_Hint";
            line.transform.localPosition = new Vector3(template.localPosition.x, y, template.localPosition.z);
            StripRow(line);
            float right = 0f;
            while (line.transform.childCount > 0)
            {
                Transform c = line.transform.GetChild(0);
                right = Mathf.Max(right, c.localPosition.x + 20f);
                Object.DestroyImmediate(c.gameObject);
            }
            UILabel label = line.GetComponent(typeof(UILabel)) as UILabel;
            if (label != null)
            {
                label.overflowMethod = UILabel.Overflow.ShrinkContent;
                label.width = Math.Max(120, Mathf.RoundToInt(right));
                label.text = "";
            }
            return label;
        }

        internal static Transform Child(Transform parent, string name)
        {
            // Transform.Find treats '/' as a path separator ("Pickup / Interact").
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).name == name) { return parent.GetChild(i); }
            }
            return null;
        }

        // Instantiates a widget and parents it at once: NGUI looks for the widget's panel in Start,
        // so the clone joins the page's panel instead of creating one of its own.
        static GameObject Clone(Transform template, Transform parent)
        {
            GameObject go = (GameObject)Object.Instantiate(template.gameObject);
            go.name = "NJM_" + template.name;
            Transform tr = go.transform;
            tr.parent = parent;
            tr.localPosition = template.localPosition;
            tr.localRotation = template.localRotation;
            tr.localScale = template.localScale;
            go.SetActive(true);
            NGUITools.MarkParentAsChanged(go);
            return go;
        }

        // Removes the game's click and key handlers from a cloned button or key box; the UIButton
        // stays for the hover colour, with an empty onClick.
        static void Strip(GameObject go)
        {
            UIButton button = go.GetComponent(typeof(UIButton)) as UIButton;
            if (button != null) { button.onClick.Clear(); }
            foreach (string type in new[] { "UIKeyBinding", "MainMenuClickers", "UIButtonMessage" })
            {
                Component c = go.GetComponent(type);
                if (c != null) { Object.DestroyImmediate(c); }
            }
        }

        // A row label: no button, collider, or key binding of its own.
        static void StripRow(GameObject row)
        {
            Strip(row);
            Component button = row.GetComponent(typeof(UIButton));
            if (button != null) { Object.DestroyImmediate(button); }
            Component collider = row.GetComponent(typeof(Collider));
            if (collider != null) { Object.DestroyImmediate(collider); }
        }

        // 0 = the game's page, 1 and 2 = the mod's pages 2 and 3. The game's rows and headers that
        // are active when the mod's page opens are hidden and exactly those come back on page 1.
        internal void Show(int n)
        {
            StopCapture();
            RestoreMenuInput();
            if (n == 0)
            {
                foreach (GameObject go in hidden) { if (go != null) { go.SetActive(true); } }
                hidden.Clear();
            }
            else if (Shown == 0)
            {
                // A click on one of the game's boxes leaves the game waiting for a key (changeInputID);
                // that key must not land in the game's slot while the mod's page shows.
                if (title != null) { title.changeInputID = 0; }
                if (pause != null) { pause.changeInputID = 0; }
                Transform t = options.transform;
                for (int i = 0; i < t.childCount; i++)
                {
                    GameObject go = t.GetChild(i).gameObject;
                    if (go == gameObject || Array.IndexOf(Kept, go.name) >= 0 || !go.activeSelf) { continue; }
                    hidden.Add(go);
                    go.SetActive(false);
                }
            }
            for (int p = 0; p < pages.Length; p++) { pages[p].SetActive(p == n - 1); }
            Shown = n;
            if (toggleLabel != null) { toggleLabel.text = "KEYS " + (n + 1) + "/3"; }
            Refresh();
        }

        // Pictures and tints of all boxes from the working copy, and the conflict list.
        internal void Refresh()
        {
            List<KeyConflict> conflicts = HelperKeyMenu.Conflicts();
            foreach (KeyBox box in boxes)
            {
                string key = HelperKeyMenu.Key(box.Id, box.Slot);
                // An empty second key shows a faint copy of the first key's picture, so the box can
                // still be found and clicked.
                string shown = key.Length > 0 ? key : HelperKeyMenu.Key(box.Id, 0);
                box.SetPicture(Sprite(shown));
                if (box == capturing) { box.Tint(Capturing, true); }
                else if (key.Length > 0 && InConflict(conflicts, box.Id, key)) { box.Tint(Conflict, false); }
                else if (key.Length == 0) { box.Tint(box.Normal * new Color(1f, 1f, 1f, 0.2f), false); }
                else { box.Tint(box.Normal, false); }
            }
            for (int i = 0; i < hints.Count; i++)
            {
                if (hints[i] == null) { continue; }
                string text = "";
                if (conflicts.Count == 0) { text = i == 0 ? "None" : ""; }
                else if (i < hints.Count - 1 || conflicts.Count == hints.Count) { text = i < conflicts.Count ? Describe(conflicts[i]) : ""; }
                else { text = "and " + (conflicts.Count - i) + " more"; }
                hints[i].text = text;
                hints[i].color = conflicts.Count > 0 ? Conflict : hintColor;
            }
        }

        static bool InConflict(List<KeyConflict> conflicts, string id, string key)
        {
            KeyAction a = KeyBindingsFormat.Find(id);
            if (a == null) { return false; }
            foreach (KeyConflict c in conflicts)
            {
                if (c.Key == key && (c.First == a.Name || c.Second == a.Name)) { return true; }
            }
            return false;
        }

        static string Describe(KeyConflict c)
        {
            string key = c.Key.Length == 1 ? c.Key.ToUpperInvariant() : c.Key;
            return key + ": " + c.First + " / " + c.Second;
        }

        // The game's picture of a key: keyboardInputUI at the first index of the name in
        // inputStringLibrary (the library holds each name twice, normal and highlighted).
        Sprite Sprite(string key)
        {
            if (key.Length == 0) { return null; }
            int i = Array.IndexOf(library, key);
            return i >= 0 && i < sprites.Length ? sprites[i] : null;
        }

        internal void Clicked(KeyBox box)
        {
            // Left mouse button only: NGUI also sends OnClick for the other buttons and for the
            // keyboard's submit key (Return) on the selected object, which would restart a capture.
            if (UICamera.currentTouchID != -1) { return; }
            if (box.Id == null) { Show((Shown + 1) % 3); return; }
            if (box == cancelled && Time.realtimeSinceStartup - cancelledAt < 1f)
            {
                // The release of the click whose press cancelled this box's capture.
                cancelled = null;
                return;
            }
            StopCapture();
            capturing = box;
            captureStart = Time.realtimeSinceStartup;
            BlockMenuInput();
            Refresh();
        }

        internal void StopCapture()
        {
            if (capturing == null) { return; }
            capturing = null;
            restoreFrame = Time.frameCount;
            Refresh();
        }

        void Update()
        {
            if (restoreFrame >= 0 && Time.frameCount > restoreFrame) { RestoreMenuInput(); }
            if (capturing == null || Time.realtimeSinceStartup - captureStart < CaptureGuard) { return; }
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                cancelled = capturing;
                cancelledAt = Time.realtimeSinceStartup;
                StopCapture();
                return;
            }
            foreach (string key in HelperKeyMenu.CaptureKeys(library))
            {
                // Escape is not bound: the game uses it to leave the page.
                if (key == "escape" || !Input.GetKeyDown(key)) { continue; }
                KeyBox box = capturing;
                // Backspace clears the second key (like 1.2.1); on the first key it is a key.
                HelperKeyMenu.Set(box.Id, box.Slot, key == "backspace" && box.Slot == 1 ? "" : key);
                StopCapture();
                return;
            }
        }

        // Escape (and the title's right click) must not leave the page while a key is awaited: the
        // title's EscChecker is switched off and MainMenuBook.Update's close checks see the book
        // closed; the pause menu's Update closes the page only at isPaused 4.
        void BlockMenuInput()
        {
            restoreFrame = -1;
            if (escChecker != null && escChecker.enabled) { escChecker.enabled = false; blockedEsc = true; }
            if (title != null && BookClosed != null && !(bool)BookClosed.GetValue(title)) { BookClosed.SetValue(title, true); blockedBook = true; }
            if (pause != null && pause.isPaused == 4) { pause.isPaused = 40; blockedPause = true; }
        }

        // A frame after the capture ended, so the click or key that ended it does not reach the
        // menu's own checks.
        void RestoreMenuInput()
        {
            restoreFrame = -1;
            if (blockedEsc && escChecker != null) { escChecker.enabled = true; }
            blockedEsc = false;
            if (blockedBook && title != null && BookClosed != null) { BookClosed.SetValue(title, false); }
            if (blockedPause && pause != null && pause.isPaused == 40) { pause.isPaused = 4; }
            blockedBook = false;
            blockedPause = false;
        }

        // The game's page closed (Accept, Back, Escape, or the book closing): end a capture; the
        // game's rows come back in the Save/Discard hooks or at the next open, not here (no
        // activation changes during a deactivation).
        void OnDisable()
        {
            capturing = null;
            RestoreMenuInput();
        }
    }

    // A key box of the mod's pages, or the KEYS toggle (Id null). NGUI's UICamera sends OnClick to
    // the box's GameObject by SendMessage, so every component on it receives it.
    public class KeyBox : MonoBehaviour
    {
        KeyPage page;
        UIButton button;
        UI2DSprite picture;
        Color hover;

        public string Id { get; private set; }
        public int Slot { get; private set; }
        public Color Normal { get; private set; }

        internal void Init(KeyPage owner, string id, int slot)
        {
            page = owner;
            Id = id;
            Slot = slot;
            button = GetComponent(typeof(UIButton)) as UIButton;
            picture = GetComponent(typeof(UI2DSprite)) as UI2DSprite;
            Normal = button != null ? button.defaultColor : picture != null ? picture.color : Color.white;
            hover = button != null ? button.hover : Normal;
        }

        void OnClick()
        {
            if (page != null) { page.Clicked(this); }
        }

        // Like mainMenu.UpdateKeyboardInputChange: the picture and the button's normal and hover sprites.
        internal void SetPicture(Sprite sprite)
        {
            if (picture != null) { picture.sprite2D = sprite; }
            if (button != null) { button.normalSprite2D = sprite; button.hoverSprite2D = sprite; }
        }

        // The UIButton tweens the widget to its default or hover colour, so the tint goes there; while
        // a key is awaited the hover colour is the tint too, as the mouse is still on the box.
        internal void Tint(Color color, bool alsoHover)
        {
            if (button != null)
            {
                button.hover = alsoHover ? color : hover;
                button.defaultColor = color;
            }
            else if (picture != null) { picture.color = color; }
        }
    }
}
