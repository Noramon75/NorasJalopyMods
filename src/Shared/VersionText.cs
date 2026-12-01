using System;

namespace NorasJalopyMods
{
    // Versions as the app shows them: "2.3-prev" (major.minor, the patch only when not 0, the
    // preview suffix), with the build number of a package build: "2.3-prev, build 191".
    public static class VersionText
    {
        // informational: the product version ("2.3.0-prev", possibly with "+<commit>"); null when it
        // cannot be read.
        public static string Short(string informational)
        {
            if (string.IsNullOrEmpty(informational)) { return null; }
            string info = informational;
            int plus = info.IndexOf('+');
            if (plus >= 0) { info = info.Substring(0, plus); }
            int dash = info.IndexOf('-');
            string suffix = dash >= 0 ? info.Substring(dash) : "";
            Version v = Parse(dash >= 0 ? info.Substring(0, dash) : info);
            if (v == null) { return null; }
            return v.Major + "." + v.Minor + (v.Build > 0 ? "." + v.Build : "") + suffix;
        }

        // Shown when an installed mod file's version cannot be read: every mod file is from a 2.x
        // app (1.x had none).
        public const string Unknown = "2.x";

        // The description (file comment) of a mod assembly built with the debug console
        // (NorasJalopyMods.Game.csproj).
        public const string DebugDescription = "debug console";

        public static bool IsDebug(string fileComment)
        {
            return string.Equals(fileComment, DebugDescription, StringComparison.Ordinal);
        }

        // An installed file: its product version, plus the build number (the fourth part of the file
        // version, 0 for builds without one). The mod assembly's own assembly version stays 2.0.0.0
        // for the patch, so only these two tell its version; without a readable product version,
        // Unknown.
        // fileComment: the debug one is marked "debug console".
        public static string OfFile(string productVersion, string fileVersion, string fileComment = null)
        {
            string text = Short(productVersion) ?? Unknown;
            Version file = Parse(fileVersion);
            if (text != Unknown && file != null && file.Revision > 0) { text += ", build " + file.Revision; }
            return IsDebug(fileComment) ? text + ", " + DebugDescription : text;
        }

        // Version.TryParse does not exist on .NET 3.5 (the game side).
        static Version Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) { return null; }
            try { return new Version(text); }
            catch (ArgumentException) { return null; }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
        }
    }
}
