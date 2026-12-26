using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // radio: the car radio's AudioSource (clip, playing, time, volume, pitch, 2D/3D blend) and
    // whether the game's RadioFreqLogic still drives it.
    // radio load <file> [auto|mpeg|ogg|wav] [stream]: loads a file from disk the way a music mod
    // would (WWW with a file:// URI), reports what Unity made of it (error, length, samples,
    // channels, frequency, ready, the loudest sample of the first seconds) and plays it on the
    // radio's AudioSource with RadioFreqLogic disabled, so its Update does not skip to the next
    // game song. "radio time" a few seconds later shows whether the clip really plays (time moves).
    // radio next: the next track: with Radio plays your own music its next entry (or the jingle when one is
    // due), else the game's next song (RadioFreqLogic.NextSong).
    // radio game: gives the AudioSource back to the game (RadioFreqLogic on, next game song).
    static class DevRadio
    {
        static AudioClip loaded;

        internal static string Run(string[] a)
        {
            string act = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            RadioFreqLogic radio = (RadioFreqLogic)UnityEngine.Object.FindObjectOfType(typeof(RadioFreqLogic));
            if (radio == null) { return "no RadioFreqLogic in the scene"; }
            AudioSource source = radio.GetComponent<AudioSource>();
            if (source == null) { return "RadioFreqLogic has no AudioSource"; }
            switch (act)
            {
                case "":
                case "time": return State(radio, source);
                case "game":
                    radio.enabled = true;
                    source.Stop();
                    return "radio back to the game (RadioFreqLogic on, it starts its next song)";
                case "load": return Load(radio, source, a);
                case "next": return Next(radio, source);
                case "clips": return Clips(radio);
                default: return DevHelp.Usage("radio");
            }
        }

        // The radio's clip lists: the country jingles by route level, the songs, the intermissions.
        static string Clips(RadioFreqLogic radio)
        {
            var sb = new StringBuilder("radio clips:");
            List(sb, "countrySpecificIndents (by route level)", radio.countrySpecificIndents);
            List(sb, "songListings", radio.songListings);
            List(sb, "intermissionListings", radio.intermissionListings);
            return sb.ToString();
        }

        static void List(StringBuilder sb, string title, AudioClip[] clips)
        {
            sb.Append("\n  ").Append(title).Append(": ");
            if (clips == null) { sb.Append("null"); return; }
            sb.Append(clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                sb.Append("\n    ").Append(i).Append(": ").Append(clips[i] != null ? clips[i].name + " (" + Num(clips[i].length) + " s)" : "none");
            }
        }

        static string Next(RadioFreqLogic radio, AudioSource source)
        {
            var own = radio.GetComponent<SfxRadioMusic>();
            if (own != null && own.enabled) { return "radio next: " + own.Next(); }
            radio.NextSong();
            return "radio next: game song " + (source.clip != null ? source.clip.name : "none");
        }

        static string State(RadioFreqLogic radio, AudioSource source)
        {
            AudioClip clip = source.clip;
            CarLogic car = (CarLogic)UnityEngine.Object.FindObjectOfType(typeof(CarLogic));
            var sb = new StringBuilder("radio: ");
            sb.Append(clip != null ? clip.name : "no clip");
            if (clip != null) { sb.Append(" (").Append(Num(clip.length)).Append(" s, ").Append(clip.channels).Append(" ch, ").Append(clip.frequency).Append(" Hz)"); }
            sb.Append(", playing ").Append(source.isPlaying).Append(", time ").Append(Num(source.time))
              .Append(", volume ").Append(Num(source.volume)).Append(", pitch ").Append(Num(source.pitch))
              .Append(", panLevel ").Append(Num(source.panLevel)).Append(", RadioFreqLogic ").Append(radio.enabled ? "on" : "off")
              .Append(", radioOn ").Append(car != null && car.radioOn);
            var own = radio.GetComponent<SfxRadioMusic>();
            if (own != null) { sb.Append("\n  own music: ").Append(own.Describe()); }
            return sb.ToString();
        }

        static string Load(RadioFreqLogic radio, AudioSource source, string[] a)
        {
            if (a.Length < 3) { return DevHelp.Usage("radio"); }
            // The file name may contain spaces: the words after "load" up to an optional type and
            // "stream" at the end.
            int end = a.Length;
            bool stream = false;
            string type = "auto";
            if (a[end - 1].ToLowerInvariant() == "stream") { stream = true; end--; }
            string last = a[end - 1].ToLowerInvariant();
            if (end > 3 && (last == "auto" || last == "mpeg" || last == "ogg" || last == "wav")) { type = last; end--; }
            string path = string.Join(" ", a, 2, end - 2).Trim('"');
            if (!File.Exists(path)) { return "no file " + path; }
            if (DevConsole.Instance == null) { return "no console object"; }
            DevConsole.Instance.StartCoroutine(LoadClip(radio, source, path, type, stream));
            return "radio load: " + path + " as " + type + (stream ? ", streamed" : "");
        }

        static IEnumerator LoadClip(RadioFreqLogic radio, AudioSource source, string path, string type, bool stream)
        {
            float start = Time.realtimeSinceStartup;
            string url = new Uri(path).AbsoluteUri;
            var www = new WWW(url);
            yield return www;
            float read = Time.realtimeSinceStartup - start;
            if (!string.IsNullOrEmpty(www.error)) { DevConsole.Instance.Report("radio load: WWW error " + www.error + " (" + url + ")"); yield break; }
            AudioClip clip;
            try
            {
                clip = type == "auto" ? www.GetAudioClip(false, stream)
                     : www.GetAudioClip(false, stream, type == "mpeg" ? AudioType.MPEG : type == "ogg" ? AudioType.OGGVORBIS : AudioType.WAV);
            }
            catch (Exception e) { DevConsole.Instance.Report("radio load: GetAudioClip threw " + e.GetType().Name + ": " + e.Message); yield break; }
            if (clip == null) { DevConsole.Instance.Report("radio load: no clip (" + www.bytes.Length + " bytes read)"); yield break; }
            float wait = Time.realtimeSinceStartup;
            while (!clip.isReadyToPlay && Time.realtimeSinceStartup - wait < 20f) { yield return null; }
            var sb = new StringBuilder("radio load: ");
            sb.Append(www.bytes.Length).Append(" bytes read in ").Append(Num(read)).Append(" s; clip ready ").Append(clip.isReadyToPlay)
              .Append(" after ").Append(Num(Time.realtimeSinceStartup - wait)).Append(" s, length ").Append(Num(clip.length)).Append(" s, samples ")
              .Append(clip.samples).Append(", ").Append(clip.channels).Append(" ch, ").Append(clip.frequency).Append(" Hz");
            if (!stream && clip.isReadyToPlay && clip.samples > 0 && clip.channels > 0)
            {
                // The loudest sample of the first seconds: 0 means silence (a clip Unity made but could not decode).
                int count = Math.Min(clip.samples, clip.frequency * 5) * clip.channels;
                var data = new float[count];
                float peak = 0f;
                try
                {
                    clip.GetData(data, 0);
                    foreach (float f in data) { peak = Math.Max(peak, Math.Abs(f)); }
                    sb.Append(", peak of the first 5 s ").Append(Num(peak));
                }
                catch (Exception e) { sb.Append(", GetData threw ").Append(e.GetType().Name); }
            }
            if (clip.isReadyToPlay)
            {
                radio.enabled = false;
                if (loaded != null && loaded != clip) { source.Stop(); UnityEngine.Object.Destroy(loaded); }
                loaded = clip;
                clip.name = Path.GetFileNameWithoutExtension(path);
                source.clip = clip;
                source.Play();
                sb.Append("; playing on the radio (RadioFreqLogic off)");
            }
            DevConsole.Instance.Report(sb.ToString());
        }

        static string Num(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
