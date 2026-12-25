using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Radio plays your own music: the car radio plays the files of radio.m3u8, which the app writes when
    // the source is chosen (RadioList). Started from SceneStart only: the radio of the Laika on the title
    // screen keeps the game's music.
    //
    // The radio is one AudioSource on the RadioFreqLogic object (docs/game/radio.md). The mod puts its
    // clips on that same source, so the knobs (RadioVolLogic fades its volume), the battery, and the
    // time speed-up (mainMenu sets its pitch) work unchanged. RadioFreqLogic is disabled once the
    // first own clip is ready, as its Update would otherwise start the next game song whenever the
    // source is not playing; until then, and when no file can be read at all, the game's music plays.
    // Clicks and the knob tweens still reach the disabled component through SendMessage; the knob's
    // glow pulse and the Extra buttons key, which its Update handles, are handled here.
    //
    // MP3 is decoded on a worker thread by Windows' codec (Mp3Decoder), as Unity 4.5 cannot load MP3;
    // WAV and OGG are loaded through WWW. The next track is prepared while one plays; a finished own
    // clip is destroyed.
    internal sealed class SfxRadioMusic : MonoBehaviour
    {
        static readonly ModSwitch mode = new ModSwitch(ModKeys.RadioMusic);
        // A whole order lasts the game session, so a new scene goes on with it.
        static List<string> order;
        static int next;
        static string orderMode;
        static string lastPath;   // the own file started last
        static readonly System.Random random = new System.Random();
        const int MaxFailuresInARow = 20;
        // Uncle knows it all names the track this far into it.
        const float AnnounceAt = 5f;

        RadioFreqLogic radio;
        AudioSource source;
        bool tookOver;
        bool glowing;
        AudioClip playing;        // own clip on the source (destroyed when replaced)
        string playingLine;       // its artist and title (TrackTags), null once announced
        SfxRadioUncle uncle;
        Prepared ready;           // the next item, ready to play
        Loader loading;
        int failures;
        int pendingIndex = -1;    // order index of the item loading or ready, not yet played
        static bool quitting;     // the game closes: its audio stops, which is no end of a track

        static string Folder => SettingsFolder.Path;

        internal static void Attach()
        {
            string m = mode.Value;
            if (m != "shuffle" && m != "list") { return; }
            var radio = (RadioFreqLogic)UnityEngine.Object.FindObjectOfType(typeof(RadioFreqLogic));
            if (radio == null) { Log(Level.Debug, "Radio plays your own music: no radio in this scene"); return; }
            if (!BuildOrder(m)) { return; }
            if (radio.GetComponent<SfxRadioMusic>() == null) { radio.gameObject.AddComponent<SfxRadioMusic>(); }
            if (radio.GetComponent<SfxRadioUncle>() == null) { radio.gameObject.AddComponent<SfxRadioUncle>(); }
        }

        // The play order, built once per game session (or when the mode changed): the files of
        // radio.m3u8, shuffled or in the list's order.
        static bool BuildOrder(string m)
        {
            if (order != null && orderMode == m) { return order.Count > 0; }
            string file = Path.Combine(Folder, RadioList.FileName);
            List<string> files;
            try { files = File.Exists(file) ? RadioList.Parse(File.ReadAllLines(file)) : new List<string>(); }
            catch (Exception e) { Log(Level.Warn, "Radio plays your own music: " + file + " could not be read: " + e.Message); files = new List<string>(); }
            files.RemoveAll(f => !RadioList.Playable(f));
            if (files.Count == 0) { Log(Level.Warn, "Radio plays your own music: no tracks in " + file + "; the radio plays the game's music"); order = new List<string>(); orderMode = m; return false; }
            order = SfxRadioMusicRules.Order(files, m == "shuffle", random);
            orderMode = m;
            next = m == "list" ? SfxRadioMusicRules.Resume(order, ReadPosition()) : 0;
            Log(Level.Info, "Radio plays your own music: " + files.Count + " tracks" + (m == "shuffle" ? ", shuffled" : ", in order from track " + (next + 1)));
            return true;
        }

        void Start()
        {
            radio = GetComponent<RadioFreqLogic>();
            source = GetComponent<AudioSource>();
            uncle = GetComponent<SfxRadioUncle>();
            PrepareNext();
        }

        void Update()
        {
            if (radio == null || source == null || quitting) { return; }
            if (loading != null && loading.Step())
            {
                Prepared p = loading.Result;
                loading = null;
                if (p == null) { Failed(); } else { ready = p; failures = 0; }
            }
            if (!tookOver)
            {
                if (ready == null) { return; }
                tookOver = true;
                radio.enabled = false;
                source.Stop();
            }
            if (glowing && radio.handle != null) { radio.handle.GetComponent<Renderer>().material.SetFloat("_RimPower", Mathf.PingPong(Time.time, 0.75f) + 1.25f); }
            // The Extra buttons prefix in RadioFreqLogic.Update does not run while it is disabled.
            if (QolExtraButtons.Down("Radio")) { gameObject.SendMessage("Trigger"); }
            if (playingLine != null && source.isPlaying && source.time >= AnnounceAt)
            {
                string line = playingLine;
                playingLine = null;
                if (uncle != null) { uncle.Say(line); }
            }
            if (Finished())
            {
                if (ready != null) { Play(ready); ready = null; pendingIndex = -1; PrepareNext(); }
            }
        }

        // The source stopped at the end of its clip (not paused: a paused source keeps its time).
        bool Finished()
        {
            if (source.isPlaying) { return false; }
            return source.clip == null || source.time <= 0f || source.time >= source.clip.length - 0.05f;
        }

        void Play(Prepared p)
        {
            SetClip(p.Clip);
            playingLine = p.Line;
            lastPath = p.Path;
            if (orderMode == "list") { WritePosition(p.Path); }
            Log(Level.Debug, "Radio plays your own music: playing " + p.Clip.name + " (" + p.Clip.length.ToString("0") + " s)");
        }

        void SetClip(AudioClip clip)
        {
            source.Stop();
            source.clip = clip;
            source.Play();
            if (playing != null && playing != clip) { Destroy(playing); }
            playing = clip;
        }

        void PrepareNext()
        {
            if (order == null || order.Count == 0) { return; }
            if (next >= order.Count)
            {
                next = 0;
                // A new random order for the next round, as the game reshuffles its songs.
                if (orderMode == "shuffle") { order = SfxRadioMusicRules.Order(order, true, random, lastPath); }
            }
            pendingIndex = next;
            loading = new Loader(order[next++]);
        }

        void Failed()
        {
            failures++;
            if (failures >= Math.Min(MaxFailuresInARow, order.Count))
            {
                Log(Level.Warn, "Radio plays your own music: " + failures + " files in a row could not be played; the radio plays the game's music");
                GiveBack();
                return;
            }
            PrepareNext();
        }

        void GiveBack()
        {
            if (tookOver) { source.Stop(); radio.enabled = true; }
            enabled = false;
        }

        void OnDestroy()
        {
            // The scene ends (a new town, back to the title screen): the next scene's radio starts with
            // the item this one had prepared but not played.
            if (pendingIndex >= 0 && order != null && pendingIndex < order.Count) { next = pendingIndex; }
            if (playing != null) { Destroy(playing); }
            if (ready != null) { Destroy(ready.Clip); }
            if (loading != null) { loading.Abandon(); }
        }

        void OnApplicationQuit() { quitting = true; }

        // Skips to the next entry (debug console: radio next): stops the source, so the next Update
        // starts the next entry as at the end of a track. Returns what comes.
        internal string Next()
        {
            if (!tookOver) { return "own music not playing yet (first file loading)"; }
            source.Stop();
            return ready != null ? "next " + ready.Clip.name : loading != null ? "next file still loading" : "nothing prepared";
        }

        // For the debug console: mode, position in the order, and what comes next.
        internal string Describe()
        {
            var sb = new System.Text.StringBuilder(orderMode ?? "?");
            sb.Append(", entry ").Append(pendingIndex >= 0 ? pendingIndex + 1 : next + 1).Append(" of ").Append(order != null ? order.Count : 0).Append(" next");
            sb.Append(ready != null ? " (ready: " + ready.Clip.name + ")" : loading != null ? " (loading)" : "");
            sb.Append(tookOver ? ", playing" : ", waiting for the first file");
            if (order != null)
            {
                // The whole order while it is short, else the next ten entries.
                int from = order.Count <= 30 ? 0 : Math.Max(0, pendingIndex >= 0 ? pendingIndex : next);
                int to = order.Count <= 30 ? order.Count : Math.Min(order.Count, from + 10);
                sb.Append(order.Count <= 30 ? ", order:" : ", next entries:");
                for (int i = from; i < to; i++) { sb.Append(' ').Append(System.IO.Path.GetFileNameWithoutExtension(order[i])).Append(';'); }
            }
            return sb.ToString();
        }

        // The game's raycast sends these to every component of the knob's object (RadioFreqLogic
        // swaps the material itself, also while disabled).
        void RaycastEnter() { glowing = true; }
        void RaycastExit() { glowing = false; }

        // In list order the radio goes on where it stopped, also after a new game start.
        static string PositionFile => Path.Combine(Folder, "radio-position.txt");

        static string ReadPosition()
        {
            try { return File.Exists(PositionFile) ? File.ReadAllText(PositionFile).Trim() : null; }
            catch (Exception) { return null; }
        }

        static void WritePosition(string path)
        {
            try { File.WriteAllText(PositionFile, path); }
            catch (Exception e) { Log(Level.Debug, "Radio plays your own music: position not saved: " + e.Message); }
        }

        sealed class Prepared
        {
            public AudioClip Clip;
            public string Path;
            public string Line;   // "<artist> - <title>" (TrackTags)
        }

        // Loads one file into a clip over several frames: MP3 decoded on a worker thread, then copied
        // into the clip a few seconds per frame (one large SetData would stall a frame); WAV and OGG
        // through WWW. Step returns true when done; Result is null when the file failed (logged).
        sealed class Loader
        {
            const int SecondsPerFrame = 5;
            readonly string path;
            WWW www;
            Thread thread;
            volatile bool decoded;
            volatile bool abandoned;
            short[] pcm;
            int channels, rate, written;
            string error;
            string line;
            AudioClip clip;
            float[] buffer;

            public Prepared Result;

            public Loader(string path)
            {
                this.path = path;
                if (string.Equals(System.IO.Path.GetExtension(path), ".mp3", StringComparison.OrdinalIgnoreCase))
                {
                    thread = new Thread(Decode) { IsBackground = true, Name = "Radio plays your own music" };
                    thread.Start();
                }
                else
                {
                    try { www = new WWW(new Uri(path).AbsoluteUri); }
                    catch (Exception e) { error = e.Message; decoded = true; }
                }
            }

            void Decode()
            {
                try
                {
                    if (!File.Exists(path)) { error = "file not found"; return; }
                    byte[] data = File.ReadAllBytes(path);
                    if (abandoned) { return; }
                    line = TrackTags.Line(data, path);
                    pcm = Mp3Decoder.Decode(data, out channels, out rate, out error);
                }
                catch (Exception e) { error = e.Message; }
                finally { decoded = true; }
            }

            public bool Step()
            {
                if (www != null) { return StepWww(); }
                if (!decoded) { return false; }
                if (pcm == null) { return Fail(error); }
                if (clip == null)
                {
                    clip = AudioClip.Create(System.IO.Path.GetFileNameWithoutExtension(path), pcm.Length / channels, channels, rate, true, false);
                    buffer = new float[Math.Min(pcm.Length, rate * channels * SecondsPerFrame)];
                }
                int count = Math.Min(buffer.Length, pcm.Length - written);
                if (count < buffer.Length) { buffer = new float[count]; }
                for (int i = 0; i < count; i++) { buffer[i] = pcm[written + i] / 32768f; }
                clip.SetData(buffer, written / channels);
                written += count;
                if (written < pcm.Length) { return false; }
                pcm = null; buffer = null;
                Result = new Prepared { Clip = clip, Path = path, Line = line };
                return true;
            }

            bool StepWww()
            {
                if (error != null) { return Fail(error); }
                if (!www.isDone) { return false; }
                if (!string.IsNullOrEmpty(www.error)) { string e = www.error; www.Dispose(); return Fail(e); }
                if (clip == null)
                {
                    clip = www.GetAudioClip(true, false);
                    if (clip == null) { www.Dispose(); return Fail("Unity cannot play this file"); }
                }
                if (!clip.isReadyToPlay) { return false; }
                clip.name = System.IO.Path.GetFileNameWithoutExtension(path);
                line = TrackTags.Line(www.bytes, path);
                www.Dispose();
                Result = new Prepared { Clip = clip, Path = path, Line = line };
                return true;
            }

            bool Fail(string reason)
            {
                Log(Level.Warn, "Radio plays your own music: skipped " + path + ": " + reason);
                if (clip != null) { UnityEngine.Object.Destroy(clip); clip = null; }
                Result = null;
                return true;
            }

            public void Abandon()
            {
                abandoned = true;
                if (clip != null) { UnityEngine.Object.Destroy(clip); }
                if (www != null) { www.Dispose(); }
            }
        }
    }
}
