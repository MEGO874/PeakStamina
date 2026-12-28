using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace PeakStamina
{
    internal sealed class Installation
    {
        public const string AssemblyName = "Assembly-CSharp";
        public const string GameLibrary = AssemblyName + ".dll";
        public const string Library = "PeakStaminaRuntime";
        public const string Runtime = Library + ".dll";
        public const string Scripts = "ScriptingAssemblies.json";
        public const string Startup = "RuntimeInitializeOnLoads.json";
        public const string SteamUri = "steam://rungameid/3527290";
        private static readonly string[] Manifests = { Scripts, Startup };

        private readonly string root;
        private readonly string data;
        private readonly string managed;
        private readonly string runtime;
        private readonly string home;
        private readonly string journal;
        public bool Pending { get { return File.Exists(journal); } }

        public Installation(string gameFolder, string stateFolder)
        {
            root = Path.GetFullPath(gameFolder);
            data = Path.Combine(root, "PEAK_Data");
            managed = Path.Combine(data, "Managed");
            runtime = Path.Combine(managed, Runtime);
            home = Path.GetFullPath(stateFolder);
            journal = Path.Combine(home, "session.txt");
        }

        public static bool Running()
        {
            var processes = Process.GetProcessesByName("PEAK");
            foreach (var process in processes) process.Dispose();
            return processes.Length > 0;
        }

        private void CheckFolders()
        {
            if (!File.Exists(Path.Combine(root, "PEAK.exe"))) throw new IOException("Не найден PEAK.exe в " + root);
            foreach (string path in new[] { root, data, managed }) Storage.CheckPath(path);
        }

        public void Check()
        {
            CheckFolders();
            if (Pending) throw new IOException("Сначала восстановите предыдущий сеанс.");
            if (File.Exists(runtime)) throw new IOException("Уже существует " + Runtime + ". Проверьте файлы игры.");
            var expected = Encoding.ASCII.GetString(Storage.Resource("reference")).Trim();
            if (Storage.Hash(Storage.Read(Path.Combine(managed, GameLibrary))) != expected)
                throw new IOException("Сборка PEAK изменилась. Пересоберите EXE для установленной версии.");
            foreach (string name in Manifests)
                ManifestFormat.Prepare(name, Storage.Read(Path.Combine(data, name)));
        }

        private static void RequireClosed()
        {
            if (Running()) throw new IOException("Закройте PEAK и повторите попытку.");
        }

        public void Prepare()
        {
            RequireClosed();
            Check();
            Directory.CreateDirectory(home);
            Storage.CheckPath(home);
            byte[] module = Storage.Resource("runtime");
            var record = new List<string> { root, Storage.Hash(module) };
            var updates = new Dictionary<string, byte[]>();
            foreach (string name in Manifests)
            {
                var original = Storage.Read(Path.Combine(data, name));
                updates[name] = ManifestFormat.Prepare(name, original);
                Storage.Save(Path.Combine(home, name + ".backup"), original);
                record.Add(Storage.Hash(original));
                record.Add(Storage.Hash(updates[name]));
            }

            RequireClosed();
            Storage.Save(journal, Encoding.UTF8.GetBytes(string.Join("\n", record)), true);
            try
            {
                Storage.Save(runtime, module, true);
                for (int i = 0; i < Manifests.Length; i++)
                {
                    string path = Path.Combine(data, Manifests[i]);
                    Storage.Verified(path, record[2 + 2 * i]);
                    Storage.Save(path, updates[Manifests[i]]);
                }
            }
            catch
            {
                Restore();
                throw;
            }
        }

        public void Restore()
        {
            if (!Pending) return;
            RequireClosed();
            CheckFolders();
            Storage.CheckPath(home);
            string[] record = Encoding.UTF8.GetString(Storage.Read(journal)).Split('\n');
            if (record.Length != 2 + Manifests.Length * 2 || !root.Equals(record[0], StringComparison.OrdinalIgnoreCase))
                throw new IOException("Журнал не соответствует папке игры.");

            for (int i = Manifests.Length - 1; i >= 0; i--)
                RestoreManifest(Manifests[i], record[2 + 2 * i], record[3 + 2 * i]);

            if (File.Exists(runtime))
            {
                Storage.Verified(runtime, record[1]);
                File.Delete(runtime);
            }
            File.Delete(journal);
        }

        private void RestoreManifest(string name, string original, string applied)
        {
            string path = Path.Combine(data, name);
            byte[] current = Storage.Read(path);
            string hash = Storage.Hash(current);
            if (hash == original) return;
            if (hash == applied)
            {
                Storage.Save(path, Storage.Verified(Path.Combine(home, name + ".backup"), original));
                return;
            }
            if (Encoding.UTF8.GetString(current).Contains(Library))
                throw new IOException(name + " изменён другим приложением. Проверьте целостность игры в Steam.");
        }
    }
}
