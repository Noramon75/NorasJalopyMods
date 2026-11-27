using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace NorasJalopyMods.Core
{
    public static class Hashes
    {
        public static string Sha256(byte[] data)
        {
            using (var sha = SHA256.Create()) { return Hex(sha.ComputeHash(data)); }
        }

        public static string Sha256File(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path)) { return Hex(sha.ComputeHash(stream)); }
        }

        static string Hex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) { sb.Append(b.ToString("x2")); }
            return sb.ToString();
        }
    }
}
