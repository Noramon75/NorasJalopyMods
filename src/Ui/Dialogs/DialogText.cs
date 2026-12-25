using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NorasJalopyMods.App
{
    // Lays out a plain text (help texts, messages) for a dialog. An empty line separates paragraphs.
    // Inside a paragraph, consecutive lines of one form become:
    //   "- text"         a bulleted list
    //   "label: text"    two columns with the label in bold (at least two such lines: the settings of a mod)
    //   "a<tab>b"        a table, the first column in bold
    // Every piece is a read-only text box, so the text can be selected and copied.
    internal static class DialogText
    {
        // Longer lines are hard to read in a wide window.
        const double MaxTextWidth = 860;
        const double ParagraphGap = 12, LineGap = 4, ColumnGap = 16;

        enum Form { Plain, Bullet, Labelled, Table }

        static readonly Regex Label = new Regex("^([^:.,\"]{1,24}): (.+)$");

        internal static StackPanel Build(string text)
        {
            var panel = new StackPanel { MaxWidth = MaxTextWidth, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (var paragraph in Regex.Split(text.Replace("\r\n", "\n").Trim('\n'), "\n{2,}"))
            {
                bool first = true;
                foreach (var run in Runs(paragraph.Split('\n')))
                {
                    FrameworkElement part = Part(run.Key, run.Value);
                    part.Margin = new Thickness(0, panel.Children.Count == 0 ? 0 : first ? ParagraphGap : LineGap, 0, 0);
                    panel.Children.Add(part);
                    first = false;
                }
            }
            return panel;
        }

        // The lines in groups of consecutive lines of the same form.
        static List<KeyValuePair<Form, List<string>>> Runs(string[] lines)
        {
            // One line with a colon is a sentence, several are the entries of a list.
            bool Labelled(int i) => i >= 0 && i < lines.Length && Label.IsMatch(lines[i]);
            var runs = new List<KeyValuePair<Form, List<string>>>();
            for (int i = 0; i < lines.Length; i++)
            {
                Form form = lines[i].StartsWith("- ", StringComparison.Ordinal) ? Form.Bullet : lines[i].Contains('\t') ? Form.Table
                    : Labelled(i) && (Labelled(i - 1) || Labelled(i + 1)) ? Form.Labelled : Form.Plain;
                if (runs.Count == 0 || runs.Last().Key != form) { runs.Add(new KeyValuePair<Form, List<string>>(form, new List<string>())); }
                runs.Last().Value.Add(lines[i]);
            }
            return runs;
        }

        static FrameworkElement Part(Form form, List<string> lines)
        {
            switch (form)
            {
                case Form.Bullet: return Rows(lines.Select(l => new[] { "\u2022", l.Substring(2) }), 8, false);
                case Form.Labelled: return Rows(lines.Select(l => { var m = Label.Match(l); return new[] { m.Groups[1].Value, m.Groups[2].Value }; }), ColumnGap, true);
                case Form.Table: return Rows(lines.Select(l => l.Split('\t')), ColumnGap, true);
                default: return Cell(string.Join("\n", lines), false);
            }
        }

        // The rows in columns as wide as their longest entry; the last one takes the rest and wraps.
        static Grid Rows(IEnumerable<string[]> rows, double gap, bool boldFirst)
        {
            var list = rows.ToList();
            int columns = list.Max(r => r.Length);
            var grid = new Grid();
            Visuals.Columns(grid, string.Join(",", Enumerable.Repeat("Auto", columns - 1).Append("*")));
            for (int row = 0; row < list.Count; row++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                for (int column = 0; column < list[row].Length; column++)
                {
                    var cell = Cell(list[row][column], boldFirst && column == 0);
                    cell.Margin = new Thickness(0, row == 0 ? 0 : LineGap, column < columns - 1 ? gap : 0, 0);
                    Grid.SetRow(cell, row);
                    Grid.SetColumn(cell, column);
                    grid.Children.Add(cell);
                }
            }
            return grid;
        }

        static TextBox Cell(string text, bool bold) => new TextBox
        {
            Text = text, TextWrapping = TextWrapping.Wrap, IsReadOnly = true, IsTabStop = false, BorderThickness = new Thickness(0), Padding = new Thickness(0),
            Background = Brushes.Transparent, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        };
    }
}
