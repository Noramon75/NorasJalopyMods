using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NorasJalopyMods.App
{
    // Asks for the Jalopy folder; Jalopy installations found in the Steam libraries are offered.
    internal sealed class GamePathForm : Form
    {
        readonly ComboBox path;

        public GamePathForm(IList<string> steamInstalls, string suggestion)
        {
            Text = Program.Title + " - Game folder";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            Font = SystemFonts.MessageBoxFont;
            Icon = Program.AppIcon;
            ClientSize = new Size(560, 150);

            var info = new Label
            {
                Text = steamInstalls.Count > 0
                    ? "Choose the folder of Jalopy (game version 1.0). Found in your Steam libraries:"
                    : "Choose the folder of Jalopy (game version 1.0), the folder that contains Jalopy.exe:",
                Location = new Point(12, 12), Size = new Size(536, 36),
            };
            path = new ComboBox { Location = new Point(12, 52), Size = new Size(440, 24), DropDownStyle = ComboBoxStyle.DropDown };
            path.Items.AddRange(steamInstalls.Cast<object>().ToArray());
            path.Text = !string.IsNullOrEmpty(suggestion) ? suggestion : steamInstalls.FirstOrDefault() ?? "";
            var browse = new Button { Text = "Browse...", Location = new Point(460, 51), Size = new Size(88, 26) };
            browse.Click += (s, e) => Browse();
            var ok = new Button { Text = "OK", Location = new Point(368, 108), Size = new Size(88, 28), DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Cancel", Location = new Point(460, 108), Size = new Size(88, 28), DialogResult = DialogResult.Cancel };
            Controls.AddRange(new Control[] { info, path, browse, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
        }

        public string SelectedPath => path.Text.Trim().Trim('"');

        void Browse()
        {
            using (var dialog = new FolderBrowserDialog { Description = "Folder of Jalopy (contains Jalopy.exe)", ShowNewFolderButton = false })
            {
                if (System.IO.Directory.Exists(SelectedPath)) { dialog.SelectedPath = SelectedPath; }
                if (dialog.ShowDialog(this) == DialogResult.OK) { path.Text = dialog.SelectedPath; }
            }
        }
    }
}
