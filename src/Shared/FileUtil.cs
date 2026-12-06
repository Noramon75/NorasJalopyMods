using System.IO;

namespace NorasJalopyMods
{
    internal static class FileUtil
    {
        // Writes a temporary file next to the target and moves it into place, so a failure never
        // leaves a half-written game DLL or settings file.
        public static void WriteAtomic(string path, byte[] data)
        {
            string tmp = path + ".njm-tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(path)) { File.Delete(path); }
            File.Move(tmp, path);
        }

        // Like WriteAtomic, but an existing target is swapped in one step (File.Replace), so it is
        // never missing, not even for a moment. Used for the save, which the game reads by name.
        public static void ReplaceAtomic(string path, byte[] data)
        {
            string tmp = path + ".njm-tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(path)) { File.Replace(tmp, path, null); } else { File.Move(tmp, path); }
        }
    }
}
