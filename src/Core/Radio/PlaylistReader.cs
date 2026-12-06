using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace NorasJalopyMods.Core
{
    // Reads a playlist file (M3U, M3U8, PLS, XSPF, WPL, ZPL, ASX) into the file paths it names, in list
    // order. Only text is processed; the named files are never touched. Entries are Windows paths
    // handled as strings (the tests run on Linux): a path is absolute when it starts with X:\ or \\.
    // Relative entries resolve against the playlist's folder, file: URIs become paths, other URIs
    // (http, rtsp, ...) are skipped. Duplicates stay: a playlist may repeat a track.
    internal static class PlaylistReader
    {
        public static readonly string[] Extensions = { ".m3u", ".m3u8", ".pls", ".xspf", ".wpl", ".zpl", ".asx" };

        const RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant;
        static readonly Regex Scheme = new Regex(@"^[a-z][a-z0-9+.\-]+:(?=//|[^\\/])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex PlsFile = new Regex(@"^\s*file(\d+)\s*=(.*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex XspfTrack = new Regex(@"<track\b.*?</track\s*>", Opt);
        static readonly Regex XspfLocation = new Regex(@"<location\b[^>]*>(.*?)</location\s*>", Opt);
        static readonly Regex MediaSrc = new Regex(@"<media\b[^>]*?\bsrc\s*=\s*(?:""([^""]*)""|'([^']*)')", Opt);
        static readonly Regex RefHref = new Regex(@"<ref\b[^>]*?\bhref\s*=\s*(?:""([^""]*)""|'([^']*)')", Opt);

        public static bool Supports(string path)
        {
            string ext = Path.GetExtension(path);
            return Extensions.Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase));
        }

        public static List<string> Read(string playlistPath)
        {
            return Parse(Path.GetExtension(playlistPath), File.ReadAllBytes(playlistPath), Path.GetDirectoryName(Path.GetFullPath(playlistPath)));
        }

        // extension includes the dot; baseFolder is the playlist's folder.
        public static List<string> Parse(string extension, byte[] data, string baseFolder)
        {
            string text = Decode(data);
            var raw = new List<string>();
            bool uri = false;
            switch ((extension ?? "").ToLowerInvariant())
            {
                case ".m3u":
                case ".m3u8":
                    foreach (string line in text.Split('\n'))
                    {
                        string t = line.Trim();
                        if (t.Length > 0 && t[0] != '#') { raw.Add(t); }
                    }
                    break;
                case ".pls":
                    var entries = new List<KeyValuePair<int, string>>();
                    foreach (string line in text.Split('\n'))
                    {
                        Match m = PlsFile.Match(line.TrimEnd('\r'));
                        int n;
                        if (m.Success && int.TryParse(m.Groups[1].Value, out n)) { entries.Add(new KeyValuePair<int, string>(n, m.Groups[2].Value)); }
                    }
                    // OrderBy is stable, so repeated numbers keep file order.
                    raw.AddRange(entries.OrderBy(e => e.Key).Select(e => e.Value));
                    break;
                case ".xspf":
                    uri = true;
                    foreach (Match track in XspfTrack.Matches(text))
                    {
                        Match loc = XspfLocation.Match(track.Value);
                        if (loc.Success) { raw.Add(Unescape(loc.Groups[1].Value)); }
                    }
                    break;
                case ".wpl":
                case ".zpl":
                    AddAttributes(MediaSrc, text, raw);
                    break;
                case ".asx":
                    AddAttributes(RefHref, text, raw);
                    break;
                default:
                    throw new NotSupportedException("Unsupported playlist format: " + extension);
            }
            var result = new List<string>();
            foreach (string r in raw)
            {
                string path = Resolve(r, baseFolder, uri);
                if (path != null) { result.Add(path); }
            }
            return result;
        }

        static void AddAttributes(Regex re, string text, List<string> into)
        {
            foreach (Match m in re.Matches(text))
            {
                into.Add(Unescape(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value));
            }
        }

        static string Unescape(string s) { return WebUtility.HtmlDecode(s.Trim()); }

        // UTF-8 when it has a BOM or is valid UTF-8, else Latin-1 (every byte decodes).
        static string Decode(byte[] data)
        {
            if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF) { return Encoding.UTF8.GetString(data, 3, data.Length - 3); }
            try { return new UTF8Encoding(false, true).GetString(data); }
            catch (ArgumentException) { return Encoding.GetEncoding(28591).GetString(data); }
        }

        // Entry text to an absolute path, or null when it is empty or not a local file.
        // uriText: the entry is a URI reference, so a relative one is percent-encoded too.
        internal static string Resolve(string entry, string baseFolder, bool uriText)
        {
            string e = entry.Trim().TrimStart('\uFEFF');
            if (e.Length == 0) { return null; }
            if (e.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) { return Combine(baseFolder, FileUriToPath(e.Substring(5))); }
            if (Scheme.IsMatch(e)) { return null; }
            return Combine(baseFolder, uriText ? Uri.UnescapeDataString(e) : e);
        }

        static string FileUriToPath(string rest)
        {
            string p = rest;
            if (p.StartsWith("//", StringComparison.Ordinal))
            {
                int slash = p.IndexOf('/', 2);
                string host = slash < 0 ? p.Substring(2) : p.Substring(2, slash - 2);
                string tail = slash < 0 ? "" : p.Substring(slash);
                if (host.Length > 0 && !host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                {
                    return @"\\" + Uri.UnescapeDataString(host) + Uri.UnescapeDataString(tail).Replace('/', '\\');
                }
                p = tail;
            }
            p = Uri.UnescapeDataString(p);
            // "/C:/x" is a drive path; "/x" stays rooted without a drive.
            if (p.Length >= 3 && p[0] == '/' && char.IsLetter(p[1]) && p[2] == ':') { p = p.Substring(1); }
            return p;
        }

        internal static bool IsWindowsAbsolute(string p)
        {
            if (p.Length >= 3 && char.IsLetter(p[0]) && p[1] == ':' && (p[2] == '\\' || p[2] == '/')) { return true; }
            return p.Length >= 2 && (p[0] == '\\' || p[0] == '/') && (p[1] == '\\' || p[1] == '/');
        }

        // Combines and normalizes without Path: on a Windows-style base the result uses backslashes and
        // resolved "." and ".." segments; any other base (a native path of the running system, only
        // seen in tests) goes through Path.
        internal static string Combine(string baseFolder, string path)
        {
            if (IsWindowsAbsolute(path)) { return Normalize(path); }
            if (!string.IsNullOrEmpty(baseFolder) && !IsWindowsAbsolute(baseFolder))
            {
                string rel = path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
                return Path.GetFullPath(Path.Combine(baseFolder, rel));
            }
            return Normalize((baseFolder ?? "") + "\\" + path.TrimStart('\\', '/'));
        }

        static string Normalize(string path)
        {
            string p = path.Replace('/', '\\');
            string prefix;
            if (p.StartsWith(@"\\", StringComparison.Ordinal)) { prefix = @"\\"; p = p.Substring(2); }
            else { prefix = p.Substring(0, 3); p = p.Substring(3); }
            var parts = new List<string>();
            foreach (string seg in p.Split('\\'))
            {
                if (seg.Length == 0 || seg == ".") { continue; }
                if (seg == "..") { if (parts.Count > 0) { parts.RemoveAt(parts.Count - 1); } continue; }
                parts.Add(seg);
            }
            return prefix + string.Join("\\", parts.ToArray());
        }
    }
}
