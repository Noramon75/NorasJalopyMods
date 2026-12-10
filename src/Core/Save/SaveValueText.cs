using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core
{
    // How the save editor shows a value as text, and the titles of its backups. Shared by both
    // app UIs.
    public static class SaveValueText
    {
        public const string EditorWarning = "Wrong values can break your save, and changed values can unlock achievements you have not earned. "
            + "The app backs up the whole save before every change (Restore puts a backup back).";

        // Numbers as the number fields show them: with the thousands separator and the decimal
        // sign of the user's culture; list items are parted by the culture's list separator,
        // since a comma may be the decimal sign. An ID is shown by its name when the catalogue
        // (null without the game's data files) knows it.
        public static string Display(GameCatalogue catalogue, SaveGame save, SaveField field, Es2Record record)
        {
            if (record == null) { return "false"; }
            // An ID by its name; a list of IDs with one element per line.
            string named = catalogue?.Describe(save, field.Key, record);
            if (named != null) { return named; }
            if (field.Choices.Count > 0 && field.Matches(record) && field.Kind == SaveKind.Int)
            {
                int v = record.AsInt() - (double.IsNaN(field.Min) ? 0 : (int)field.Min);
                if (v >= 0 && v < field.Choices.Count) { return field.Choices[v]; }
            }
            try
            {
                CultureInfo culture = CultureInfo.CurrentCulture;
                string comma = culture.TextInfo.ListSeparator + " ";
                switch (record.Type)
                {
                    case Es2ValueType.Int32 when record.IsSingle: return record.AsInt().ToString("N0", culture);
                    case Es2ValueType.Single when record.IsSingle: return record.AsFloat().ToString("#,##0.###", culture);
                    case Es2ValueType.Int32 when record.IsList: return "[" + string.Join(comma, record.AsIntList().Select(v => v.ToString("N0", culture))) + "]";
                    case Es2ValueType.Single when record.IsList: return "[" + string.Join(comma, record.AsFloatList().Select(v => v.ToString("#,##0.###", culture))) + "]";
                    case Es2ValueType.Color when record.IsSingle: return Hex(record.AsColor());
                }
            }
            catch (InvalidDataException) { }
            return record.Describe();
        }

        // A colour channel (0..1) as 0..255.
        public static int Byte(float v) => Math.Max(0, Math.Min(255, (int)Math.Round(v * 255)));

        public static string Hex(Es2Color c) => "#" + Byte(c.R).ToString("X2") + Byte(c.G).ToString("X2") + Byte(c.B).ToString("X2");

        // "2026-12-06_183000" as "2026-12-06 18:30:00"; "first" as the first backup.
        public static string BackupTitle(string backup)
        {
            string name = Path.GetFileName(backup);
            if (name == SaveBackup.FirstName) { return "The first backup (before the first change)"; }
            return DateTime.TryParseExact(name.Length >= 17 ? name.Substring(0, 17) : name, "yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime t)
                ? t.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + (name.Length > 17 ? " (" + name.Substring(17).TrimStart('_') + ")" : "")
                : name;
        }
    }
}
