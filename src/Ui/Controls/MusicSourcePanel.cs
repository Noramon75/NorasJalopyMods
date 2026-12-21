using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace NorasJalopyMods.App
{
    // The music source of Radio plays your own music below its switch: the chosen playlist file or folder, the
    // icon buttons to choose one (playlist, folder) or to read it again (search), and a status line
    // (tracks found, left out). The window reads the source and writes the track list
    // (RadioMusic.Read); this panel only shows and asks.
    internal sealed class MusicSourcePanel : StackPanel
    {
                readonly TextBlock path = new TextBlock { Width = 420, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, };
        // Icon buttons like those of the tab Game; the tooltips name the actions.
        readonly Button playlist = Visuals.IconButton(Visuals.GlyphPlaylist, "Choose a playlist");
        readonly Button folder = Visuals.IconButton(Visuals.GlyphFolder, "Choose a folder");
        readonly Button reread = Visuals.IconButton(Visuals.GlyphSearch, "Read the source again");
        readonly TextBlock status = Visuals.Text("", Visuals.DescriptionFontSize, brush: Visuals.GrayText, margin: new Thickness(0, 2, 3, 0));
        string source;

        // A source was chosen (a playlist file or a folder) or is to be read again.
        internal event EventHandler<string> Read;

        internal MusicSourcePanel(double indent)
        {
                        Margin = new Thickness(3 + indent, 0, 3, 6);
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new TextBlock { Text = "Source:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            row.Children.Add(path);
            row.Children.Add(playlist);
            row.Children.Add(folder);
            row.Children.Add(reread);
            Children.Add(row);
            Children.Add(status);
            Visuals.Tip(playlist, "Choose a playlist file: M3U, M3U8, PLS, XSPF, WPL, ZPL, or ASX.");
            Visuals.Tip(folder, "Choose a folder: its MP3, WAV, and OGG files and those of its subfolders.");
            Visuals.Tip(reread, "Reads the source again, for example after adding music.");
            playlist.Click += (s, e) => ChoosePlaylist();
            folder.Click += (s, e) => ChooseFolder();
            reread.Click += (s, e) => { if (source != null) { Read?.Invoke(this, source); } };
            Show(null, "No source chosen yet.", false);
        }

        internal string Source => source;

        // Shows a source and a status line; error shows it in red.
        internal void Show(string chosen, string text, bool error)
        {
            source = chosen;
            path.Text = chosen ?? "none";
            status.Text = text;
            status.Foreground = error ? Visuals.Red : Visuals.GrayText;
            reread.IsEnabled = chosen != null;
        }

        // While the window reads the source (it can take a while on a network drive).
        internal void Busy(bool busy)
        {
            playlist.IsEnabled = folder.IsEnabled = !busy;
            reread.IsEnabled = !busy && source != null;
            if (busy) { status.Text = "Reading..."; status.Foreground = Visuals.GrayText; }
        }

        void ChoosePlaylist()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Playlist for Radio plays your own music",
                Filter = "Playlists (*.m3u;*.m3u8;*.pls;*.xspf;*.wpl;*.zpl;*.asx)|*.m3u;*.m3u8;*.pls;*.xspf;*.wpl;*.zpl;*.asx|All files (*.*)|*.*",
            };
            if (source != null && File.Exists(source)) { dialog.InitialDirectory = Path.GetDirectoryName(source); }
            if (dialog.ShowDialog(Window.GetWindow(this)) == true) { Read?.Invoke(this, dialog.FileName); }
        }

        void ChooseFolder()
        {
            var dialog = new OpenFolderDialog { Title = "Folder with music for Radio plays your own music (subfolders included)" };
            if (source != null && Directory.Exists(source)) { dialog.InitialDirectory = source; }
            if (dialog.ShowDialog(Window.GetWindow(this)) == true) { Read?.Invoke(this, dialog.FolderName); }
        }
    }
}
