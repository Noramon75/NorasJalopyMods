using System;
using System.Collections.Generic;

namespace NorasJalopyMods
{
    // The log of the debug console (DevConsole): the last MaxEntries outputs, a command with its
    // result being one, split into lines, and the part of it that is on view. The heights come from
    // the caller, since a long line wraps and only the engine can measure it. Linked into the
    // tests; no Unity calls.
    internal sealed class DevLogRules
    {
        internal const int MaxEntries = 500;

        readonly List<string> lines = new List<string>();
        // Lines per entry, oldest first.
        readonly Queue<int> entries = new Queue<int>();
        // tops[i]: the height of the lines before line i; one more than there are lines.
        readonly List<float> tops = new List<float> { 0f };
        float width = -1f;
        float scroll;
        // The view follows the newest line until it is scrolled up.
        bool following = true;

        internal int Entries { get { return entries.Count; } }
        internal int Lines { get { return lines.Count; } }
        internal bool Following { get { return following; } }
        internal string this[int line] { get { return lines[line]; } }
        internal float Top(int line) { return tops[line]; }
        internal float Height { get { return tops[tops.Count - 1]; } }

        internal void Add(string text)
        {
            string[] added = (text ?? "").Replace("\r", "").Split('\n');
            lines.AddRange(added);
            entries.Enqueue(added.Length);
            while (entries.Count > MaxEntries)
            {
                int gone = entries.Dequeue();
                lines.RemoveRange(0, gone);
                // A view scrolled up stays on its lines; lines not measured yet have no height.
                float height = gone < tops.Count ? tops[gone] : Height;
                scroll = Math.Max(0f, scroll - height);
                tops.RemoveRange(0, Math.Min(gone, tops.Count));
                for (int i = 0; i < tops.Count; i++) { tops[i] -= height; }
                if (tops.Count == 0) { tops.Add(0f); }
            }
        }

        // Measures the lines added since the last call, or all of them for a new width.
        internal void Measure(float forWidth, Func<string, float> heightOf)
        {
            if (forWidth != width)
            {
                width = forWidth;
                tops.Clear();
                tops.Add(0f);
            }
            for (int i = tops.Count - 1; i < lines.Count; i++) { tops.Add(tops[i] + heightOf(lines[i])); }
        }

        // The offset of the view's upper edge from the first line.
        internal float Offset(float view)
        {
            float last = Math.Max(0f, Height - view);
            return following ? last : Math.Min(scroll, last);
        }

        internal void ScrollTo(float offset, float view)
        {
            float last = Math.Max(0f, Height - view);
            scroll = Math.Max(0f, Math.Min(offset, last));
            following = scroll >= last - 0.5f;
        }

        internal void ScrollBy(float distance, float view)
        {
            ScrollTo(Offset(view) + distance, view);
        }

        internal void Follow()
        {
            following = true;
        }

        // The first line of which something lies below the offset.
        internal int LineAt(float offset)
        {
            int low = 0, high = Math.Max(0, tops.Count - 2);
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (tops[middle + 1] > offset) { high = middle; } else { low = middle + 1; }
            }
            return low;
        }
    }
}
