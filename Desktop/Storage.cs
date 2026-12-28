using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace PeakStamina
{
    internal static class Storage
    {
        public static byte[] Resource(string name)
        {
            using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (var output = new MemoryStream())
            {
                if (input == null) throw new InvalidDataException("Missing component: " + name);
                input.CopyTo(output);
                return output.ToArray();
            }
        }

        public static string Hash(byte[] input)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
        }

        public static void CheckPath(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Обнаружена ссылка. Проверьте путь " + path);
        }

        public static byte[] Read(string path)
        {
            CheckPath(path);
            return File.ReadAllBytes(path);
        }

        public static byte[] Verified(string path, string hash)
        {
            var bytes = Read(path);
            if (Hash(bytes) != hash) throw new IOException("Файл изменился. Проверьте " + Path.GetFileName(path));
            return bytes;
        }

        public static void Save(string path, byte[] data, bool createOnly = false)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N");
            try
            {
                using (var writer = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    writer.Write(data, 0, data.Length);
                    writer.Flush(true);
                }
                if (createOnly || !File.Exists(path)) File.Move(temporary, path);
                else File.Replace(temporary, path, null);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
