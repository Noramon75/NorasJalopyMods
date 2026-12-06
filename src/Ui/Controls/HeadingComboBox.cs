using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NorasJalopyMods.App
{
    // A drop-down list with headings that group the entries after them (the tiers of a part list):
    // a heading is drawn grey and bold, the entries under it indented, and it cannot be chosen.
    // The arrow keys and the mouse wheel step over a heading in their direction; a click on one
    // keeps the entry chosen before. SelectedIndexChanged fires only for a new entry, never for a
    // heading or for the way back to the entry that was chosen.
    internal sealed class HeadingComboBox : ComboBox
    {
        const int Indent = 12;
        readonly HashSet<int> headings = new HashSet<int>();
        int last = -1;
        int step;          // +1 or -1 while a key or the wheel moves the selection
        bool reverting;

        public HeadingComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
        }

        public void AddHeading(string text) => headings.Add(Items.Add(text));

        public void AddEntry(string text) => Items.Add(text);

        public bool IsHeading(int index) => headings.Contains(index);

        // The width the open list needs for its longest line.
        public int ListWidth()
        {
            int width = 0;
            using (var bold = new Font(Font, FontStyle.Bold))
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    bool heading = headings.Contains(i);
                    width = Math.Max(width, TextRenderer.MeasureText(Items[i].ToString(), heading ? bold : Font).Width + (heading ? 0 : Indent));
                }
            }
            return width + SystemInformation.VerticalScrollBarWidth + 10;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) { e.DrawBackground(); return; }
            bool heading = headings.Contains(e.Index);
            bool edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool selected = !heading && (e.State & DrawItemState.Selected) != 0;
            using (var back = new SolidBrush(selected ? SystemColors.Highlight : BackColor)) { e.Graphics.FillRectangle(back, e.Bounds); }
            Color color = heading ? SystemColors.GrayText : selected ? SystemColors.HighlightText : ForeColor;
            // The closed field shows the entry without its indent.
            int x = heading || edit || headings.Count == 0 ? 2 : 2 + Indent;
            var bounds = new Rectangle(e.Bounds.X + x, e.Bounds.Y, e.Bounds.Width - x, e.Bounds.Height);
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (heading)
            {
                using (var bold = new Font(Font, FontStyle.Bold)) { TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), bold, bounds, color, flags); }
            }
            else
            {
                TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font, bounds, color, flags);
                if ((e.State & DrawItemState.Focus) != 0 && !edit) { e.DrawFocusRectangle(); }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Down: case Keys.Right: case Keys.PageDown: case Keys.End: step = 1; break;
                case Keys.Up: case Keys.Left: case Keys.PageUp: case Keys.Home: step = -1; break;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            step = e.Delta < 0 ? 1 : -1;
            base.OnMouseWheel(e);
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            if (reverting) { return; }
            int index = SelectedIndex;
            int direction = step;
            step = 0;
            if (index >= 0 && headings.Contains(index))
            {
                int target = last;
                if (direction != 0)
                {
                    int i = index;
                    while (i >= 0 && i < Items.Count && headings.Contains(i)) { i += direction; }
                    if (i >= 0 && i < Items.Count) { target = i; }
                }
                if (target == last)
                {
                    reverting = true;
                    SelectedIndex = last;
                    reverting = false;
                    return;
                }
                SelectedIndex = target;
                return;
            }
            if (index == last) { return; }
            last = index;
            base.OnSelectedIndexChanged(e);
        }
    }
}
