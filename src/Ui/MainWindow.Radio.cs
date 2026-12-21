using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // The music source of Radio plays your own music.
    internal sealed partial class MainWindow
    {
        // Radio plays your own music (ModInfo.MusicSource): null when Windows can decode MP3, else why the mod
        // cannot be switched on. Asked once at the start.
        readonly string decoderMissing = RadioMusic.DecoderMissing();
        bool readingSource;

        // The music source below Radio plays your own music: the saved source and the tracks of the list written
        // for the game.
        void SetUpMusicSource()
        {
            var panel = modTabs.MusicSource;
            if (panel == null) { return; }
            string source = RadioMusic.LoadSource(paths);
            int tracks = RadioMusic.ListedTracks(paths);
            if (decoderMissing != null) { panel.Show(source, decoderMissing, true); }
            else if (source == null) { panel.Show(null, "No source chosen yet.", false); }
            else { panel.Show(source, tracks == 1 ? "1 track in the list." : tracks + " tracks in the list.", tracks == 0); }
            panel.Read += async (s, chosen) => await ReadMusicSource(chosen);
        }

        // Reads a playlist or folder in the background (a network drive can take a while), then
        // writes the track list for the game and saves the source in app.ini.
        async Task ReadMusicSource(string source)
        {
            var panel = modTabs.MusicSource;
            readingSource = true;
            panel.Busy(true);
            UpdateControls();
            AppLog.Log(Level.Info, "radio source: reading " + source);
            RadioSource.Result result = null;
            Exception failure = null;
            try { result = await Task.Run(() => RadioMusic.Read(paths, source)); }
            catch (Exception e) when (!(e is OutOfMemoryException)) { failure = e; }
            readingSource = false;
            panel.Busy(false);
            if (failure != null)
            {
                AppLog.Log(Level.Warn, "radio source could not be read: " + failure.Message);
                panel.Show(panel.Source, "Could not be read: " + failure.Message, true);
            }
            else
            {
                try { RadioMusic.SaveSource(paths, source); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { AppLog.Log(Level.Warn, "app.ini could not be written: " + e.Message); }
                string summary = RadioMusic.Summary(result);
                string formats = RadioMusic.FormatsLeftOut(result);
                AppLog.Log(Level.Info, "radio source: " + summary + (formats.Length > 0 ? " Formats left out: " + formats : ""));
                panel.Show(source, summary, result.Tracks.Count == 0);
            }
            UpdateControls();
        }

        // Why Apply cannot install the selection because of Radio plays your own music, or null.
        string RadioProblem(ModSettings current)
        {
            var mod = Catalog.Mods.FirstOrDefault(m => m.MusicSource);
            if (mod == null || !current.IsActive(mod)) { return null; }
            if (decoderMissing != null) { return mod.Name + ": " + decoderMissing; }
            if (readingSource) { return mod.Name + ": the source is still being read."; }
            if (RadioMusic.ListedTracks(paths) == 0) { return mod.Name + " has no tracks: choose a playlist or a folder with MP3, WAV, or OGG files."; }
            return null;
        }
    }
}
