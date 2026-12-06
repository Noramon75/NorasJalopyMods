using System;
using System.Drawing;
using System.Windows.Forms;

namespace NorasJalopyMods.App
{
    // The music source of Own radio music below its switch: the chosen playlist file or folder, the
    // icon buttons to choose one (playlist, folder) or to read it again (search), and a status line (tracks found, left out). The form
    // reads the source and writes the track list (RadioMusic.Read); this panel only shows and asks.
    internal sealed class MusicSourcePanel : FlowLayoutPanel
    {
        internal const string PlaylistFilter = "Playlists (*.m3u;*.m3u8;*.pls;*.xspf;*.wpl;*.zpl;*.asx)|*.m3u;*.m3u8;*.pls;*.xspf;*.wpl;*.zpl;*.asx|All files (*.*)|*.*";

        readonly Label path = new Label { AutoSize = false, AutoEllipsis = true, Width = 420, Margin = new Padding(0, 6, 0, 0) };
        // Icon buttons like those of the tab Game; the tooltips name the actions.
        readonly Button playlist = MainForm.IconButton(MainForm.GlyphPlaylist, "Choose a playlist");
        readonly Button folder = MainForm.IconButton(MainForm.GlyphFolder, "Choose a folder");
        readonly Button reread = MainForm.IconButton(MainForm.GlyphSearch, "Read the source again");
        readonly Label status = new Label { AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(0, 2, 3, 0) };
        string source;

        // A source was chosen (a playlist file or a folder) or is to be read again.
        internal event EventHandler<string> Read;

        internal MusicSourcePanel(ToolTip tips, int indent)
        {
            FlowDirection = FlowDirection.TopDown;
            WrapContents = false;
            AutoSize = true;
            Margin = new Padding(3 + indent, 0, 3, 6);
            var row = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, Margin = Padding.Empty };
            row.Controls.Add(new Label { Text = "Source:", AutoSize = true, Margin = new Padding(0, 6, 3, 0) });
            row.Controls.Add(path);
            row.Controls.Add(playlist);
            row.Controls.Add(folder);
            row.Controls.Add(reread);
            Controls.Add(row);
            Controls.Add(status);
            tips.SetToolTip(playlist, "Choose a playlist file: M3U, M3U8, PLS, XSPF, WPL, ZPL, or ASX.");
            tips.SetToolTip(folder, "Choose a folder: its MP3, WAV, and OGG files and those of its subfolders.");
            tips.SetToolTip(reread, "Reads the source again, for example after adding music.");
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
            status.ForeColor = error ? Color.Firebrick : SystemColors.GrayText;
            reread.Enabled = chosen != null;
        }

        // While the form reads the source (it can take a while on a network drive).
        internal void Busy(bool busy)
        {
            playlist.Enabled = folder.Enabled = !busy;
            reread.Enabled = !busy && source != null;
            if (busy) { status.Text = "Reading..."; status.ForeColor = SystemColors.GrayText; }
        }

        void ChoosePlaylist()
        {
            using (var dialog = new OpenFileDialog { Filter = PlaylistFilter, Title = "Playlist for Own radio music" })
            {
                if (source != null && System.IO.File.Exists(source)) { dialog.InitialDirectory = System.IO.Path.GetDirectoryName(source); }
                if (dialog.ShowDialog(FindForm()) == DialogResult.OK) { Read?.Invoke(this, dialog.FileName); }
            }
        }

        void ChooseFolder()
        {
            using (var dialog = new FolderBrowserDialog { Description = "Folder with music for Own radio music (subfolders included)", ShowNewFolderButton = false })
            {
                if (source != null && System.IO.Directory.Exists(source)) { dialog.SelectedPath = source; }
                if (dialog.ShowDialog(FindForm()) == DialogResult.OK) { Read?.Invoke(this, dialog.SelectedPath); }
            }
        }
    }
}
