using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace NorasJalopyMods
{
    // route trial: Time trial's state (switch, story, the armed leg's group, its start and finish
    // line with the car's distance, the towns' areas against the car, the running time, the wear
    // check, the last run).
    // route trial lines: the start and finish lines of the towns in the scene, with the car's
    // distance and the surfaces below each line's middle (highest first).
    // route trial records: the records file, one line per record with its time.
    // route trial set <key> <ms>: sets the group's record to the time, better or not (for tests of
    // the book's line and of "new record"); the key is from|to|segments, optionally with the
    // run's weather|road|traffic.
    // route trial clear: deletes the records file.
    // route trial book: the travel book's record lines (keys of the three routes, texts,
    // positions, the layout values); "route trial book force on|off" shows them before the story's
    // end; "route trial book <shift|y|icon|x|gap|text> <value>" sets a layout value live
    // (QolTimeTrialRules.Book).
    static class DevTrial
    {
        internal static string Run(string[] a)
        {
            string act = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            switch (act)
            {
                case "": return QolTimeTrial.Describe();
                case "records": return Records();
                case "lines": return Lines();
                case "set": return a.Length == 4 ? Set(a[2], a[3]) : DevHelp.Usage("route trial");
                case "clear": return Clear();
                case "book": return Book(a);
                case "pages": return Pages(a);
                default: return DevHelp.Usage("route trial");
            }
        }

        static string Lines()
        {
            var lines = QolTimeTrial.SceneLines();
            if (lines.Count == 0) { return "time trial lines: no town in the scene"; }
            UnityEngine.Vector3 car = Scene.CarObject() != null ? Scene.CarObject().transform.position : UnityEngine.Vector3.zero;
            var sb = new StringBuilder("time trial lines (distance: + on the outbound side):");
            var c = CultureInfo.InvariantCulture;
            foreach (QolTimeTrial.TownLine l in lines)
            {
                float x, z;
                l.Line.Middle(out x, out z);
                float d = l.Line.Length > 0f ? l.Line.Side(car.x, car.z) / l.Line.Length : 0f;
                sb.Append("\n  ").Append(l.Name).Append(": middle ").Append(x.ToString("0.0", c)).Append(" ").Append(l.Y.ToString("0.0", c)).Append(" ").Append(z.ToString("0.0", c))
                    .Append(", ").Append(l.Line.Length.ToString("0", c)).Append(" wide, car ").Append(d.ToString("0.0", c)).Append(" m");
                sb.Append(", ground:");
                foreach (UnityEngine.RaycastHit h in QolTimeTrial.GroundHits(x, z, l.Hub.position.y)) { sb.Append(" ").Append(h.collider.name).Append(" ").Append(h.point.y.ToString("0.0", c)); }
            }
            return sb.ToString();
        }

        static string Records()
        {
            QolTimeTrialRules.RecordFile file = QolTimeTrial.ReadRecords();
            var sb = new StringBuilder("time trial records in " + QolTimeTrial.RecordsPath);
            if (!file.Writable) { return sb.Append(": format ").Append(file.Version).Append(", newer than this build reads").ToString(); }
            var records = file.Records;
            if (records.Count == 0) { return sb.Append(": none").ToString(); }
            foreach (QolTimeTrialRules.Record r in records)
            {
                QolTimeTrialRules.Group g = r.Group;
                sb.Append("\n  ").Append(g.Key).Append("  ").Append(QolTimeTrialRules.FormatTime(r.Ms))
                    .Append("  ").Append(InfoStrings.Town(g.From)).Append(" > ").Append(InfoStrings.Town(g.To))
                    .Append(", ").Append(g.Segments).Append(" segments; run ").Append(InfoStrings.Weather(g.Weather))
                    .Append(", ").Append(InfoStrings.Road(g.Road)).Append(", traffic ").Append(g.Traffic);
            }
            return sb.ToString();
        }

        static string Set(string key, string time)
        {
            QolTimeTrialRules.Group g = QolTimeTrialRules.ParseKey(key);
            if (g == null) { return "not a group key (from|to|segments, optionally |weather|road|traffic of the run): " + key; }
            long ms;
            if (!long.TryParse(time, NumberStyles.None, CultureInfo.InvariantCulture, out ms) || ms <= 0) { return "not a time in ms: " + time; }
            QolTimeTrialRules.RecordFile file = QolTimeTrial.ReadRecords();
            if (!file.Writable) { return "the records file has a newer format; not changed"; }
            file.Set(g, ms);
            QolTimeTrial.WriteRecords(file);
            return "record " + g.Key + " set to " + QolTimeTrialRules.FormatTime(ms) + " (" + ms + " ms), run " + g.Conditions;
        }

        static string Book(string[] a)
        {
            if (a.Length == 2) { return QolTimeTrial.DescribeBook(); }
            string what = a.Length > 2 ? a[2].ToLowerInvariant() : "";
            if (what == "1" || what == "2" || what == "3")
            {
                string which = a.Length > 3 ? a[3].ToLowerInvariant() : "";
                if (a.Length != 6 || (which != "circle" && which != "cross")) { return DevHelp.Usage("route trial"); }
                return Marker(what[0] - '1', which, a[4], a[5]);
            }
            if (a.Length != 4) { return DevHelp.Usage("route trial"); }
            if (what == "force")
            {
                string v = a[3].ToLowerInvariant();
                if (v != "on" && v != "off") { return DevHelp.Usage("route trial"); }
                TimeTrialBook.Forced = v == "on";
                return "time trial book: lines " + (TimeTrialBook.Forced ? "shown before the story's end" : "only after the story");
            }
            float value;
            if (!float.TryParse(a[3], NumberStyles.Float, CultureInfo.InvariantCulture, out value)) { return "not a number: " + a[3]; }
            switch (what)
            {
                case "shift": QolTimeTrialRules.Book.Shift = value; break;
                case "y": QolTimeTrialRules.Book.LineY = value; break;
                case "icon": QolTimeTrialRules.Book.IconSize = value; break;
                case "x": QolTimeTrialRules.Book.StartX = value; break;
                case "gap": QolTimeTrialRules.Book.Gap = value; break;
                case "text": QolTimeTrialRules.Book.TextSize = value; break;
                case "column": QolTimeTrialRules.Book.TimeColumn = value; break;
                default: return DevHelp.Usage("route trial");
            }
            return "time trial book: " + what + " " + a[3];
        }

        // "pages", "pages <tunable> <n>", or "pages left|right x|z <a,b,c>" (the page profile).
        static string Pages(string[] a)
        {
            if (a.Length == 2) { return QolTimeTrial.DescribePages(); }
            string what = a.Length > 3 ? a[3].ToLowerInvariant() : "";
            string name = a.Length > 2 ? a[2].ToLowerInvariant() : "";
            if (name == "left" || name == "right")
            {
                if (a.Length != 5 || (what != "x" && what != "z")) { return DevHelp.Usage("route trial"); }
                string[] parts = a[4].Split(',');
                var v = new float[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                {
                    if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i])) { return "not a number: " + parts[i]; }
                }
                float[] other = name == "left" ? (what == "x" ? QolTimeTrialRules.Pages.LeftZ : QolTimeTrialRules.Pages.LeftX) : (what == "x" ? QolTimeTrialRules.Pages.RightZ : QolTimeTrialRules.Pages.RightX);
                if (v.Length != other.Length) { return "give " + other.Length + " values, as many as the other axis has"; }
                if (name == "left" && what == "x") { QolTimeTrialRules.Pages.LeftX = v; }
                else if (name == "left") { QolTimeTrialRules.Pages.LeftZ = v; }
                else if (what == "x") { QolTimeTrialRules.Pages.RightX = v; }
                else { QolTimeTrialRules.Pages.RightZ = v; }
                return "time trial pages: " + name + " " + what + " " + a[4];
            }
            if (a.Length != 4) { return DevHelp.Usage("route trial"); }
            float value;
            if (!float.TryParse(a[3], NumberStyles.Float, CultureInfo.InvariantCulture, out value)) { return "not a number: " + a[3]; }
            switch (name)
            {
                case "lift": QolTimeTrialRules.Pages.Lift = value; break;
                case "leftstart": QolTimeTrialRules.Pages.LeftStart = value; break;
                case "rightstart": QolTimeTrialRules.Pages.RightStart = value; break;
                case "titley": QolTimeTrialRules.Pages.TitleY = value; break;
                case "title": QolTimeTrialRules.Pages.TitleSize = value; break;
                case "row": QolTimeTrialRules.Pages.FirstRowY = value; break;
                case "pitch": QolTimeTrialRules.Pages.RowPitch = value; break;
                case "gap": QolTimeTrialRules.Pages.LengthGap = value; break;
                default: return DevHelp.Usage("route trial");
            }
            return "time trial pages: " + name + " " + a[3];
        }

        // "<r> circle x <n>", "<r> circle y <n>", or "<r> circle <x> <y>"; the same for "cross".
        static string Marker(int route, string which, string first, string second)
        {
            bool circle = which == "circle";
            float[] xs = circle ? HelperRouteMarks.CircleX : HelperRouteMarks.CrossX;
            float[] ys = circle ? HelperRouteMarks.CircleY : HelperRouteMarks.CrossY;
            float x = xs[route], y = ys[route];
            string axis = first.ToLowerInvariant();
            float v;
            if (axis == "x" || axis == "y")
            {
                if (!float.TryParse(second, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) { return "not a number: " + second; }
                if (axis == "x") { x = v; } else { y = v; }
            }
            else
            {
                float w;
                if (!float.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) { return "not a number: " + first; }
                if (!float.TryParse(second, NumberStyles.Float, CultureInfo.InvariantCulture, out w)) { return "not a number: " + second; }
                x = v;
                y = w;
            }
            xs[route] = x;
            ys[route] = y;
            return "time trial book: route " + (route + 1) + " " + which + " x " + x.ToString(CultureInfo.InvariantCulture) + ", y " + y.ToString(CultureInfo.InvariantCulture);
        }

        static string Clear()
        {
            string path = QolTimeTrial.RecordsPath;
            if (!File.Exists(path)) { return "no records file (" + path + ")"; }
            File.Delete(path);
            QolTimeTrial.RecordsChanged();
            return "records file deleted (" + path + ")";
        }
    }
}
