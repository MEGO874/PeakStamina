using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;

namespace PeakStamina
{
    internal static class Tests
    {
        private static int count;

        public static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            count++;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            var output = Path.GetFullPath(args[1]);
            var temp = Directory.CreateDirectory(Path.Combine(output, "test-" + Guid.NewGuid().ToString("N")));
            try
            {
                ModeTests.Run();
                OverlayTests.Run(temp.FullName, output);
                ItemTests.Run(temp.FullName);
                TestSession(args[0], temp.FullName, output);
                Console.WriteLine("Passed " + count + " checks.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
            finally
            {
                if (temp.Parent.FullName == output && temp.Name.StartsWith("test-", StringComparison.Ordinal))
                    temp.Delete(true);
            }
        }

        private static void TestSession(string game, string root, string output)
        {
            string installed = Path.Combine(game, "PEAK_Data");
            string data = Path.Combine(root, "PEAK_Data");
            string managed = Directory.CreateDirectory(Path.Combine(data, "Managed")).FullName;
            string home = Path.Combine(root, "profile");
            string scripts = Path.Combine(data, Installation.Scripts);
            string startup = Path.Combine(data, Installation.Startup);
            string runtime = Path.Combine(managed, Installation.Runtime);
            File.WriteAllText(Path.Combine(root, "PEAK.exe"), "offline test");
            File.Copy(Path.Combine(installed, Installation.Scripts), scripts);
            File.Copy(Path.Combine(installed, Installation.Startup), startup);
            File.Copy(Path.Combine(installed, "Managed", Installation.GameLibrary), Path.Combine(managed, Installation.GameLibrary));
            byte[] names = File.ReadAllBytes(scripts);
            byte[] entries = File.ReadAllBytes(startup);

            var session = new Installation(root, home);
            session.Check();
            Check(!File.Exists(runtime) && !session.Pending, "check reads only");
            session.Prepare();
            Check(session.Pending, "journal created");
            Check(File.ReadAllBytes(runtime).SequenceEqual(Storage.Resource("runtime")), "embedded component");
            var registry = ManifestFormat.Parse(File.ReadAllBytes(scripts));
            var library = registry.Element("names").Elements().Last();
            var type = registry.Element("types").Elements().Last();
            Check(library.Value == Installation.Runtime && type.Value == "16", "registered library");
            library.Remove();
            type.Remove();
            Check(XNode.DeepEquals(ManifestFormat.Parse(names), registry), "all prior references preserved");
            var hooks = ManifestFormat.Parse(File.ReadAllBytes(startup));
            var entry = hooks.Element("root").Elements().Last();
            Check(entry.Element("assemblyName").Value == Installation.Library &&
                entry.Element("nameSpace").Value == "PeakStamina" && entry.Element("className").Value == "Hotkey" &&
                entry.Element("methodName").Value == "Startup" && entry.Element("loadTypes").Value == "1", "startup");
            entry.Remove();
            Check(XNode.DeepEquals(ManifestFormat.Parse(entries), hooks), "prior hooks preserved");
            new Installation(root, home).Restore();
            Check(!session.Pending && !File.Exists(runtime), "restart recovery");
            Check(File.ReadAllBytes(scripts).SequenceEqual(names), "scripts restored");
            Check(File.ReadAllBytes(startup).SequenceEqual(entries), "startup restored");
            session.Prepare();
            byte[] changed = File.ReadAllBytes(startup);
            File.AppendAllText(startup, " ");
            ExpectFailure(session.Restore, "external edit");
            Check(session.Pending, "journal retained");
            File.WriteAllBytes(startup, changed);
            session.Restore();
            session.Prepare();
            File.WriteAllBytes(startup, entries.Concat(new byte[] { 10 }).ToArray());
            session.Restore();
            Check(File.ReadAllBytes(startup).Length == entries.Length + 1, "Steam replacement preserved");
            File.WriteAllText(runtime, "foreign");
            ExpectFailure(session.Prepare, "foreign runtime");
            Check(File.ReadAllText(runtime) == "foreign", "did not replace foreign file");
            File.Delete(runtime);
            File.AppendAllText(Path.Combine(managed, Installation.GameLibrary), "changed");
            ExpectFailure(session.Prepare, "unknown build");
            Check(!session.Pending && !File.Exists(runtime), "blocked build untouched");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new PanelWindow(session))
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-24000, -24000);
                form.ShowInTaskbar = false;
                form.Opacity = 0;
                form.Show();
                form.PerformLayout();
                using (var full = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(full, new Rectangle(Point.Empty, form.Size));
                    full.Save(Path.Combine(output, "Window.png"), ImageFormat.Png);
                }
                form.Close();
            }
        }

        private static void ExpectFailure(Action action, string name)
        {
            bool rejected = false;
            try { action(); }
            catch (IOException) { rejected = true; }
            Check(rejected, name);
        }
    }
}
