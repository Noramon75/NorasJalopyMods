using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Debug console, only in local test builds (-p:DevConsole=true; release packages never contain
    // it). Commands (DevCommands) come from two places:
    // - the console: ^ (KeyCode.BackQuote on a German keyboard) opens a line at the bottom of the
    //   screen; while it is open the game is paused (Time.timeScale 0) and mouse look and the
    //   player's clicks (MouseLook, DragRigidbody) are off, so typing does not act in the game;
    // - the file %APPDATA%\NorasJalopyMods\commands.txt: lines appended to it while the game runs
    //   are run in order (read four times a second; what the file held at the start is skipped).
    //   This lets a test drive the game from outside without taking over mouse and keyboard.
    // Every command and its result go to the log (Info, "dev: ") and to dev-output.txt next to it.
    // Started from SceneStart and MenuStart; one object for the whole game session.
    public class DevConsole : MonoBehaviour
    {
        const float PollInterval = 0.25f;
        const int MaxLines = 14;
        static DevConsole instance;

        string inbox;
        string outbox;
        long read;
        float nextPoll;
        bool open;
        bool focus;
        string input = "";
        float savedTimeScale = 1f;
        readonly List<string> lines = new List<string>();
        readonly List<Behaviour> frozen = new List<Behaviour>();

        internal static void Attach()
        {
            if (instance != null) { return; }
            GameObject go = new GameObject("NorasJalopyMods.DevConsole");
            DontDestroyOnLoad(go);
            instance = go.AddComponent(typeof(DevConsole)) as DevConsole;
        }

        void Awake()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName);
            Directory.CreateDirectory(folder);
            inbox = Path.Combine(folder, "commands.txt");
            outbox = Path.Combine(folder, "dev-output.txt");
            read = File.Exists(inbox) ? new FileInfo(inbox).Length : 0;
            Output("console ready (^ opens it; commands.txt is read), scene " + Application.loadedLevelName + "; type help");
        }

        void Update()
        {
            if (!open && Input.GetKeyDown(KeyCode.BackQuote)) { SetOpen(true); }
            if (Time.realtimeSinceStartup >= nextPoll)
            {
                nextPoll = Time.realtimeSinceStartup + PollInterval;
                try { PollInbox(); }
                catch (Exception e) { Output("commands.txt: " + e.Message); }
            }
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

        void Run(string line)
        {
            string result;
            try { result = DevCommands.Run(line); }
            catch (Exception e) { result = "failed: " + e.Message; }
            Output("> " + line + "\n" + result);
        }

        void Output(string text)
        {
            foreach (string l in text.Split('\n')) { lines.Add(l); }
            while (lines.Count > MaxLines) { lines.RemoveAt(0); }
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
                input = "";
                focus = true;
            }
            else
            {
                Time.timeScale = savedTimeScale;
                foreach (Behaviour b in frozen) { if (b != null) { b.enabled = true; } }
                frozen.Clear();
            }
        }

        void OnGUI()
        {
            if (!open) { return; }
            Event e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    string line = input.Trim();
                    input = "";
                    if (line.Length > 0) { Run(line); }
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.BackQuote)
                {
                    e.Use();
                    SetOpen(false);
                    return;
                }
            }
            float height = (MaxLines + 2) * 18f;
            GUI.Box(new Rect(0, Screen.height - height, Screen.width, height), "");
            GUI.Label(new Rect(8, Screen.height - height + 4, Screen.width - 16, height - 30), string.Join("\n", lines.ToArray()));
            GUI.SetNextControlName("devInput");
            input = GUI.TextField(new Rect(8, Screen.height - 26, Screen.width - 16, 22), input.Replace("^", "").Replace("`", ""));
            if (focus) { GUI.FocusControl("devInput"); focus = false; }
        }
    }
}
