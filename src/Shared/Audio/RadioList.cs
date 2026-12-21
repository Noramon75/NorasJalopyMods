using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NorasJalopyMods
{
    // The radio's track list as the app writes it for the game (Radio plays your own music): radio.m3u8 next to
    // mods.ini, UTF-8, one absolute file path per line, lines starting with '#' are comments. The app
    // builds it at Apply from the chosen playlist (any supported format) or folder; the game reads
    // only this file, so the source cannot change in the game.
    internal static class RadioList
    {
        public const string FileName = "radio.m3u8";

        // The formats the radio plays: MP3 through Windows' codec (Mp3Decoder), WAV and OGG Vorbis
        // through Unity.
        public static readonly string[] Extensions = { ".mp3", ".wav", ".ogg" };

        public static bool Playable(string path)
        {
            string ext;
            try { ext = Path.GetExtension(path); }
            catch (ArgumentException) { return false; }
            foreach (string e in Extensions) { if (string.Equals(e, ext, StringComparison.OrdinalIgnoreCase)) { return true; } }
            return false;
        }

        public static string Format(IEnumerable<string> paths)
        {
            var sb = new StringBuilder("#EXTM3U\r\n# Noras Jalopy Mods: tracks of Radio plays your own music, written by NorasJalopyMods.exe at Apply.\r\n");
            foreach (string p in paths) { sb.Append(p).Append("\r\n"); }
            return sb.ToString();
        }

        public static List<string> Parse(IEnumerable<string> lines)
        {
            var list = new List<string>();
            foreach (string raw in lines)
            {
                string line = raw.Trim().TrimStart('﻿');
                if (line.Length == 0 || line[0] == '#') { continue; }
                list.Add(line);
            }
            return list;
        }
    }
}
