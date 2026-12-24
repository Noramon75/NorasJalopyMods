using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Debug console, only in local test builds (-p:DevConsole=true; release packages never contain
    // it). Commands (DevCommands) come from two places:
    // - the console: ^ (or F8, see TogglePressed) opens a line at the bottom of the screen; while
    //   it is open the game is paused (Time.timeScale 0) and mouse look and the player's clicks
    //   (MouseLook, DragRigidbody) are off, so typing does not act in the game; a right click pastes the clipboard into the line;
    // - the file commands.txt in the debug folder (%APPDATA%\NorasJalopyMods\debug): lines appended to it while the game runs
    //   are run in order (read four times a second; what the file held at the start is skipped);
    // - F7 (console closed): the lines of shortcut.txt next to it, in order (DevShortcutRules).
    // Every command and its result go to the log (Info, "dev: ") and to dev-output.txt next to it.
    // Start without animations: after a load (and after a town change, DevCommands) the player
    // lies asleep in bed (mainMenu.isAsleep), the eyelids (mainMenu.topEyeLid and bottomEyeLid, the
    // black bars at the top and bottom) open slowly and blink, and the camera is moved along a path
    // before the player gets up after about 10 seconds; in a town's motel a coroutine then walks
    // him out of the bed (see FinishMotelWake). For WakeWindow seconds the console keeps the
    // eyelids open (their tweens stopped, at the open position of mainMenu.BlinkOpen), runs the
    // game's own getting up (mainMenu.EnabledLookAndWalk) while the player is still asleep, stops
    // the camera's tweens while the player does not sit (sitting down tweens camera and player),
    // and finishes the motel's wake-up at once (after a town change at the motel's entrance). Later
    // sleeping in a bed is left alone.
    // Started from SceneStart and MenuStart; one object for the whole game session.
    public class DevConsole : MonoBehaviour
    {
        // Real time (Time.realtimeSinceStartup) of the dev wake-up after a load, or -1; time session.
        internal static float WokeAt = -1f;

        const float PollInterval = 0.25f;
        const string GameScene = "Scn2_CheckpointBravo";
        const float WakeWindow = 12f;
        const float LidOpen = 0.75f;
        // The console's share of the screen's height, the input line under the log, the
        // scroll bar's width, and the part of the log's view that a page key scrolls.
        const float ScreenShare = 0.66f;
        const float InputHeight = 30f;
        const float BarWidth = 16f;
        const float PageShare = 0.9f;
        static DevConsole instance;

        // For commands that need frames to pass (DevCommands).
        internal static DevConsole Instance { get { return instance; } }
        internal bool IsOpen { get { return open; } }

        string inbox;
        string outbox;
        string shortcut;
        const float ShortcutNoteSeconds = 5f;
        long read;
        float nextPoll;
        bool open;
        bool focus;
        string input = "";
        // Typed command lines, oldest first, for the up and down keys; historyAt is the entry
        // shown, history.Count for the new line.
        const int MaxHistory = 50;
        readonly List<string> history = new List<string>();
        int historyAt;
        bool cursorToEnd;
        // Where the cursor goes at the next repaint after a paste; -1: nowhere.
        int cursorAt = -1;
        // Repaints left that give the line the keyboard focus again after a right click.
        int refocus;
        float savedTimeScale = 1f;
        float wakeUntil = -1f;
        bool gotUp;
        bool motelDone;
        // Set by a town change (DevCommands.Town): the motel's wake-up ends at its entrance door.
        internal bool OutsideAfterWake;
        float toggledAt = -1f;
        readonly DevLogRules log = new DevLogRules();
        // One line of the log, without the label's padding; made in OnGUI, where the skin is known.
        GUIStyle lineStyle;
        // The mouse while the console is open (its scroll bar): free, the game's state put back.
        bool mouseLocked;
        mainMenu mouseMenu;
        bool menuLocks;
        readonly List<Behaviour> frozen = new List<Behaviour>();

        internal static void Attach()
        {
            if (instance != null) { return; }
            GameObject go = new GameObject("NorasJalopyMods.DevConsole");
            DontDestroyOnLoad(go);
            instance = go.AddComponent(typeof(DevConsole)) as DevConsole;
            go.AddComponent(typeof(DevStats));
            go.AddComponent(typeof(DevTestStatus));
        }

        void Awake()
        {
            string folder = SettingsFolder.Path;
            Directory.CreateDirectory(folder);
            inbox = Path.Combine(folder, "commands.txt");
            outbox = Path.Combine(folder, "dev-output.txt");
            shortcut = Path.Combine(folder, DevShortcutRules.FileName);
            read = File.Exists(inbox) ? new FileInfo(inbox).Length : 0;
            Output("console ready (^ or F8 opens it; commands.txt is read; F7 runs shortcut.txt), scene " + Application.loadedLevelName + "; type help");
        }

        void OnLevelWasLoaded(int level)
        {
            RestartWake();
        }

        // Set by the autostart word "gamewake": this game session keeps the game's own wake-up.
        internal static bool KeepGameWake;

        // Also after a town change.
        internal void RestartWake()
        {
            if (KeepGameWake) { wakeUntil = -1f; Output("game's own wake-up (dev wake off)"); return; }
            wakeUntil = Time.realtimeSinceStartup + WakeWindow;
            gotUp = false;
            motelDone = false;
            OutsideAfterWake = false;
        }

        void Update()
        {
            DevJit.Drain();
            if (!open && Settled())
            {
                KeyCode key = TogglePressed();
                if (key != KeyCode.None) { SetOpen(true); toggledAt = Time.realtimeSinceStartup; Output("console opened (" + key + ")"); }
            }
            if (!open && Input.GetKeyDown(KeyCode.F7))
            {
                try { RunShortcut(); }
                catch (Exception e) { Output(DevShortcutRules.FileName + ": " + e.Message); }
            }
            WatchPause();
            if (Time.realtimeSinceStartup >= nextPoll)
            {
                nextPoll = Time.realtimeSinceStartup + PollInterval;
                try { PollInbox(); }
                catch (Exception e) { Output("commands.txt: " + e.Message); }
            }
        }

        // A game paused by itself (Time.timeScale 0 while the console is closed) for PauseReportSeconds:
        // one output line, which the test driver takes as a failed step. The uncle's question
        // ("Onkel mitnehmen?", mainMenu.pauseUI[15], shown when the player comes within 5 m of an uncle
        // who has not joined yet) and the pause menu stop physics and the guard while console
        // commands still run.
        const float PauseReportSeconds = 3f;
        float pausedSince = -1f;
        bool pauseReported;

        void WatchPause()
        {
            if (open || Time.timeScale > 0f || Application.loadedLevelName != GameScene)
            {
                pausedSince = -1f;
                pauseReported = false;
                return;
            }
            if (pausedSince < 0f) { pausedSince = Time.realtimeSinceStartup; return; }
            if (pauseReported || Time.realtimeSinceStartup - pausedSince < PauseReportSeconds) { return; }
            pauseReported = true;
            string what = "a question or menu of the game";
            mainMenu menu = Camera.main != null ? Camera.main.GetComponent(typeof(mainMenu)) as mainMenu : null;
            if (menu != null && menu.pauseUI != null && menu.pauseUI.Length > 15 && menu.pauseUI[15] != null && menu.pauseUI[15].activeSelf) { what = "the uncle's question (Onkel mitnehmen?)"; }
            Output("game paused: time scale 0 for " + (int)PauseReportSeconds + " s by " + what);
        }

        // After the game's own scripts, so that their tweens of this frame are overruled.
        void LateUpdate()
        {
            if (Time.realtimeSinceStartup > wakeUntil || Application.loadedLevelName != GameScene) { return; }
            mainMenu menu = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)) as mainMenu;
            if (menu == null) { return; }
            // The pause menu squints the eyelids (mainMenu.Pause); they are the bars at the top and
            // bottom of the paused screen, so they are left to the game while it is paused.
            if (menu.isPaused == 0)
            {
                Open(menu.topEyeLid, LidOpen);
                Open(menu.bottomEyeLid, -LidOpen);
            }
            if (menu.isAsleep && !gotUp)
            {
                gotUp = true;
                iTween.Stop(menu.gameObject);
                // The town's start (RouteGenerator.DresdenStart and the others) started this; 3 s
                // after the load it turns the player to the wake-up heading wherever he is by then.
                menu.StopCoroutine("DelayedEnabledLookAndWalk");
                menu.StartCoroutine("EnabledLookAndWalk");
                WokeAt = Time.realtimeSinceStartup;
                Output("woke the player up without the start animations (dev)");
            }
            // After a town change the player may be awake already; the tweens below still follow.
            if (menu.isAsleep) { return; }
            // The camera's way out of the bed at home (mainMenu.GetUpOutOfBerlinBed) may start later.
            // Not while the player sits: sitting down tweens camera and player too.
            if (menu.player != null && Seated(menu.player)) { return; }
            if (HasTween(menu.gameObject) && menu.player != null && menu.transform.parent == menu.player.transform)
            {
                iTween.Stop(menu.gameObject);
                menu.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                menu.transform.localEulerAngles = Vector3.zero;
            }
            if (!motelDone && menu.player != null) { motelDone = FinishMotelWake(menu); }
        }

        // The wake-up in a town's motel is a coroutine of MotelLogic (BedLogic.WakeUpFromLoad): at the
        // load it puts the player at the bed (path[1]) and sets up the town (map, border, the room as
        // starting environment); 3 s later it fades the day display, then the eyelids, and about 5 s
        // after the load it tweens the player out of the bed beside it (path[2], turning him to
        // path[2]'s heading) and enables look and walk, closes the motel gate, and allows pausing.
        // Left running, it pulled the player back to the bed wherever he was by then. Once the town
        // is set up (the room is the starting environment), the coroutine is stopped and its last
        // steps are done at once; the player stands beside the bed facing the room's door (the
        // wake-up heading mainMenu.pathRot[0], which DelayedEnabledLookAndWalk gives him 3 s after
        // the load; the coroutine's own end, path[2]'s heading, faces the other bed).
        bool FinishMotelWake(mainMenu menu)
        {
            RouteGenerator g = Scene.Route();
            foreach (MotelLogic motel in FindObjectsOfType(typeof(MotelLogic)))
            {
                if (!motel.hasSlept || motel.roomBeds == null || motel.roomNumber < 0 || motel.roomNumber >= motel.roomBeds.Length || motel.roomBeds[motel.roomNumber] == null) { continue; }
                BedLogic bed = motel.roomBeds[motel.roomNumber].GetComponent(typeof(BedLogic)) as BedLogic;
                if (bed == null || bed.path == null || bed.path.Length < 3 || bed.path[1] == null || bed.path[2] == null) { continue; }
                if (g == null || g.startingEnvironment != bed.transform.root.gameObject) { return false; }
                motel.StopAllCoroutines();
                iTween.Stop(menu.player);
                Director director = g.GetComponent(typeof(Director)) as Director;
                if (director != null)
                {
                    if (director.dayUI1 != null) { NGUITools.SetActive(director.dayUI1, false); }
                    if (director.dayUI2 != null) { NGUITools.SetActive(director.dayUI2, false); }
                }
                menu.StopCoroutine("DelayedEnabledLookAndWalk");
                float heading = menu.pathRot != null && menu.pathRot.Length > 0 ? menu.pathRot[0].y : bed.path[2].eulerAngles.y;
                PutPlayer(menu.player, bed.path[2].position, heading);
                DropToFloor(menu.player);
                menu.EnableLookAndWalk();
                motel.hasSlept = true;
                motel.GateClose();
                menu.restrictPause = false;
                Output("motel wake-up finished at once (dev): beside the bed, facing the door");
                if (OutsideAfterWake) { OutsideAfterWake = false; Output(DevCommands.PlayerOutside(motel, bed.transform.position)); }
                return true;
            }
            return false;
        }

        static bool Seated(GameObject player)
        {
            RigidbodyController c = player.GetComponent(typeof(RigidbodyController)) as RigidbodyController;
            return c != null && (c.driving || Player.IsSat(c.seatObj));
        }

        static bool HasTween(GameObject go)
        {
            return go != null && go.GetComponent(typeof(iTween)) != null;
        }

        static void PutPlayer(GameObject player, Vector3 position, float heading)
        {
            Rigidbody body = player.rigidbody;
            if (body != null) { body.velocity = Vector3.zero; body.angularVelocity = Vector3.zero; body.position = position; }
            player.transform.position = position;
            player.transform.eulerAngles = new Vector3(0f, heading, 0f);
        }

        // The bed's path[2] lies about 2 units above the floor; the game's tween ends there and the
        // player then falls. Moved down by the sweep of his own colliders, he stands at once.
        static void DropToFloor(GameObject player)
        {
            Rigidbody body = player.rigidbody;
            RaycastHit hit;
            if (body == null || !body.SweepTest(Vector3.down, out hit, 4f)) { return; }
            Vector3 p = player.transform.position + Vector3.down * hit.distance;
            body.position = p;
            player.transform.position = p;
        }

        // The key left of 1: on a US keyboard ` (KeyCode.BackQuote); on a German one ^, a dead key
        // that Unity reports by its key code like the US \ key (KeyCode.Backslash). F8 works on every
        // layout. The game binds none of them by default. Only key codes count, never the typed ^:
        // the dead key puts its ^ in front of the next typed character (^ then h gives "^h"), which
        // closed the console while typing and would reopen it while walking.
        static readonly KeyCode[] ToggleKeys = { KeyCode.BackQuote, KeyCode.Backslash, KeyCode.Caret, KeyCode.F8 };

        static KeyCode TogglePressed()
        {
            foreach (KeyCode key in ToggleKeys) { if (Input.GetKeyDown(key)) { return key; } }
            return KeyCode.None;
        }

        static bool IsToggleKey(KeyCode key)
        {
            return key != KeyCode.None && Array.IndexOf(ToggleKeys, key) >= 0;
        }

        // The press that opens the console reaches OnGUI too: after opening or closing, the toggle
        // keys are ignored for a moment (real time; the game is paused).
        const float ToggleQuiet = 0.4f;

        bool Settled()
        {
            return Time.realtimeSinceStartup - toggledAt > ToggleQuiet;
        }

        static void Open(GameObject lid, float y)
        {
            if (lid == null) { return; }
            iTween.Stop(lid);
            Vector3 p = lid.transform.localPosition;
            p.y = y;
            lid.transform.localPosition = p;
        }

        void PollInbox()
        {
            if (!File.Exists(inbox)) { read = 0; return; }
            long length = new FileInfo(inbox).Length;
            if (length < read) { read = 0; }
            if (length == read) { return; }
            string text;
            using (var stream = new FileStream(inbox, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                stream.Seek(read, SeekOrigin.Begin);
                var bytes = new byte[length - read];
                int n = stream.Read(bytes, 0, bytes.Length);
                text = Encoding.UTF8.GetString(bytes, 0, n);
                // Only complete lines; a line still being written is read next time.
                int end = text.LastIndexOf('\n');
                if (end < 0) { return; }
                text = text.Substring(0, end + 1);
                read += Encoding.UTF8.GetByteCount(text);
            }
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 0) { Run(line); }
            }
        }

        // F7: the commands of shortcut.txt (DevShortcutRules), in order, as the inbox runs its lines.
        void RunShortcut()
        {
            string text = File.Exists(shortcut) ? File.ReadAllText(shortcut, Encoding.UTF8) : null;
            List<string> commands = DevShortcutRules.Commands(text);
            if (commands.Count == 0)
            {
                Output(DevShortcutRules.Undefined);
                MessageOverlay.AddNote(DevShortcutRules.Undefined, Time.realtimeSinceStartup, ShortcutNoteSeconds);
                return;
            }
            string started = "shortcut (F7): " + commands.Count + (commands.Count == 1 ? " command" : " commands");
            Output(started);
            MessageOverlay.AddNote(started, Time.realtimeSinceStartup, ShortcutNoteSeconds);
            foreach (string line in commands) { Run(line); }
        }

        void Run(string line)
        {
            string result;
            try { result = DevCommands.Run(line); }
            catch (Exception e) { result = "failed: " + e.Message; }
            Output(string.IsNullOrEmpty(result) ? "> " + line : "> " + line + "\n" + result);
        }

        // For commands that report later (coroutines).
        internal void Report(string text)
        {
            Output(text);
        }

        // For code that runs before or beside the console's own commands.
        internal static void Say(string text)
        {
            if (instance != null) { instance.Output(text); }
            else { Log(Level.Info, "dev: " + text); }
        }

        void Output(string text)
        {
            log.Add(text);
            Log(Level.Info, "dev: " + text.Replace("\n", " | "));
            try { File.AppendAllText(outbox, DateTime.Now.ToString("HH:mm:ss.fff") + " " + text + Environment.NewLine); }
            catch (Exception) { }
        }

        void SetOpen(bool value)
        {
            if (open == value) { return; }
            open = value;
            if (open)
            {
                savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                frozen.Clear();
                foreach (Behaviour b in FindObjectsOfType(typeof(Behaviour)))
                {
                    string name = b.GetType().Name;
                    if (b.enabled && (name == "MouseLook" || name == "DragRigidbody")) { b.enabled = false; frozen.Add(b); }
                }
                FreeMouse();
                log.Follow();
                input = "";
                historyAt = history.Count;
                focus = true;
            }
            else
            {
                Time.timeScale = savedTimeScale;
                foreach (Behaviour b in frozen) { if (b != null) { b.enabled = true; } }
                frozen.Clear();
                if (mouseMenu != null) { mouseMenu.lockCursor = menuLocks; }
                mouseMenu = null;
                Screen.lockCursor = mouseLocked;
            }
        }

        // The game locks the mouse to the middle of the screen, again at every key and click while
        // mainMenu.lockCursor is set.
        void FreeMouse()
        {
            mouseLocked = Screen.lockCursor;
            mouseMenu = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)) as mainMenu;
            if (mouseMenu != null) { menuLocks = mouseMenu.lockCursor; mouseMenu.lockCursor = false; }
            Screen.lockCursor = false;
        }

        // The log in its area, from the first line that shows to the last, with the scroll bar.
        void DrawLog(Rect area)
        {
            if (lineStyle == null)
            {
                lineStyle = new GUIStyle(GUI.skin.label) { padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), wordWrap = true };
            }
            float width = area.width - BarWidth - 4f;
            log.Measure(width, l => lineStyle.CalcHeight(new GUIContent(l.Length == 0 ? " " : l), width));
            if (log.Height > area.height)
            {
                float offset = log.Offset(area.height);
                float moved = GUI.VerticalScrollbar(new Rect(area.xMax - BarWidth, area.y, BarWidth, area.height), offset, area.height, 0f, log.Height);
                if (moved != offset) { log.ScrollTo(moved, area.height); }
            }
            float top = log.Offset(area.height);
            GUI.BeginGroup(new Rect(area.x, area.y, width, area.height));
            for (int i = log.LineAt(top); i < log.Lines && log.Top(i) < top + area.height; i++)
            {
                GUI.Label(new Rect(0f, log.Top(i) - top, width, log.Top(i + 1) - log.Top(i)), log[i], lineStyle);
            }
            GUI.EndGroup();
        }

        void OnGUI()
        {
            if (!open) { return; }
            Event e = Event.current;
            float height = Screen.height * ScreenShare;
            var area = new Rect(8, Screen.height - height + 4, Screen.width - 16, height - InputHeight - 4);
            if (e.type == EventType.ScrollWheel)
            {
                log.ScrollBy(e.delta.y * LineHeight(), area.height);
                e.Use();
            }
            // A click into the log or on its scroll bar takes the keyboard from the line.
            if (e.type == EventType.MouseUp && e.button == 0) { refocus = 3; cursorAt = input.Length; }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseUp) && e.button == 1)
            {
                // A right click pastes the clipboard, as in a Linux terminal. Its release is used
                // up as well, and the line takes the keyboard back over the next repaints: a click
                // that no control takes leaves the line without the keyboard focus.
                if (e.type == EventType.MouseDown) { PasteClipboard(); }
                refocus = 3;
                e.Use();
            }
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    string line = input.Trim();
                    input = "";
                    if (line.Length > 0) { log.Follow(); Remember(line); Run(line); }
                    e.Use();
                }
                else if (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow)
                {
                    Browse(e.keyCode == KeyCode.UpArrow ? -1 : 1);
                    e.Use();
                }
                else if (e.keyCode == KeyCode.PageUp || e.keyCode == KeyCode.PageDown)
                {
                    log.ScrollBy((e.keyCode == KeyCode.PageUp ? -PageShare : PageShare) * area.height, area.height);
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Escape || IsToggleKey(e.keyCode))
                {
                    e.Use();
                    if (!Settled()) { return; }
                    toggledAt = Time.realtimeSinceStartup;
                    SetOpen(false);
                    Output("console closed (" + e.keyCode + ")");
                    return;
                }
            }
            GUI.Box(new Rect(0, Screen.height - height, Screen.width, height), "");
            DrawLog(area);
            GUI.SetNextControlName("devInput");
            input = GUI.TextField(new Rect(8, Screen.height - 26, Screen.width - 16, 22), input.Replace("^", "").Replace("`", "").Replace("\\", ""));
            if (focus) { GUI.FocusControl("devInput"); focus = false; }
            if (refocus > 0 && e.type == EventType.Repaint)
            {
                GUI.FocusControl("devInput");
                refocus--;
            }
            if (cursorAt >= 0 && refocus == 0 && e.type == EventType.Repaint)
            {
                TextEditor editor = GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
                if (editor != null) { editor.pos = editor.selectPos = Mathf.Min(cursorAt, input.Length); }
                cursorAt = -1;
            }
            if (cursorToEnd && e.type == EventType.Repaint)
            {
                // A line from the history keeps the cursor where it was; put it after the text.
                TextEditor editor = GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
                if (editor != null) { editor.MoveTextEnd(); }
                cursorToEnd = false;
            }
        }

        float LineHeight()
        {
            return lineStyle != null ? lineStyle.lineHeight : 15f;
        }

        // Puts the clipboard's text into the line at the cursor, in place of a selection; line breaks
        // and tabs become spaces, since the line is a single one. Nothing happens for an empty clipboard.
        void PasteClipboard()
        {
            string text = ClipboardText();
            if (string.IsNullOrEmpty(text)) { return; }
            text = text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            if (text.Length > MaxPaste) { text = text.Substring(0, MaxPaste); }
            int from = input.Length, to = input.Length;
            TextEditor editor = GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
            if (editor != null && editor.pos <= input.Length && editor.selectPos <= input.Length)
            {
                from = Mathf.Min(editor.pos, editor.selectPos);
                to = Mathf.Max(editor.pos, editor.selectPos);
            }
            input = input.Substring(0, from) + text + input.Substring(to);
            cursorAt = from + text.Length;
            focus = true;
        }

        const int MaxPaste = 2000;

        // The system clipboard's text. GUIUtility.systemCopyBuffer is internal in the game's Unity 4;
        // where it is not found, a TextEditor's Paste reads the same buffer.
        static string ClipboardText()
        {
            try
            {
                PropertyInfo buffer = typeof(GUIUtility).GetProperty("systemCopyBuffer", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (buffer != null) { return buffer.GetValue(null, null) as string; }
                var editor = new TextEditor();
                editor.Paste();
                return editor.content.text;
            }
            catch (Exception) { return null; }
        }

        // Every line run is a new entry, a line taken from the history too; the oldest drop out.
        void Remember(string line)
        {
            history.Add(line);
            while (history.Count > MaxHistory) { history.RemoveAt(0); }
            historyAt = history.Count;
        }

        // Up (-1) to older lines, down (1) to newer ones and past the newest to an empty line.
        void Browse(int step)
        {
            if (history.Count == 0) { return; }
            historyAt = Mathf.Clamp(historyAt + step, 0, history.Count);
            input = historyAt < history.Count ? history[historyAt] : "";
            cursorToEnd = true;
        }
    }
}
