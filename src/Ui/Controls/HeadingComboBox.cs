using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace NorasJalopyMods.App
{
    // A drop-down list with headings that group the entries after them (the tiers of a part list):
    // a heading is grey and bold and cannot be chosen, the entries under it are indented. A key or
    // the mouse wheel that lands on a heading steps over it in its direction. EntryChanged fires
    // only for a new entry, never for a heading or for the way back to the entry chosen before.
    internal sealed class HeadingComboBox : ComboBox
    {
        readonly HashSet<int> headings = new HashSet<int>();
        int last = -1;
        bool reverting;

        public HeadingComboBox() { SelectionChanged += OnChanged; }

        public event EventHandler EntryChanged;

        public void AddHeading(string text)
        {
            headings.Add(Items.Count);
            Items.Add(new ComboBoxItem { Content = text, IsEnabled = false, FontWeight = FontWeights.Bold, Foreground = Visuals.GrayText });
        }

        public void AddEntry(string text) => Items.Add(new ComboBoxItem { Content = text, Padding = new Thickness(22, 5, 12, 6) });

        public bool IsHeading(int index) => headings.Contains(index);

        void OnChanged(object sender, SelectionChangedEventArgs e)
        {
            if (reverting) { return; }
            int index = SelectedIndex;
            if (index >= 0 && headings.Contains(index))
            {
                int direction = index > last ? 1 : -1;
                int target = index;
                while (target >= 0 && target < Items.Count && headings.Contains(target)) { target += direction; }
                if (target < 0 || target >= Items.Count) { target = last; }
                reverting = true;
                SelectedIndex = target;
                reverting = false;
                if (target == last) { return; }
                index = target;
            }
            if (index == last) { return; }
            last = index;
            EntryChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
