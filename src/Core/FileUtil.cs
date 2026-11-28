using System.IO;

namespace NorasJalopyMods.Core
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
    }
}
