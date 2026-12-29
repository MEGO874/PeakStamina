using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Peak Stamina")]
[assembly: AssemblyVersion("2.1.0.0")]

namespace PeakStamina
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                bool check = args.Length == 1 && args[0] == "--check";
                if (args.Length > 0 && !check) return 64;
                string game = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    @"Steam\steamapps\common\PEAK");
                string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PeakStamina");
                var installation = new Installation(game, home);
                if (check)
                {
                    installation.Check();
                    return 0;
                }

                SetProcessDPIAware();
                bool first;
                using (var gate = new Mutex(true, @"Local\PeakStamina.Panel", out first))
                {
                    if (!first)
                    {
                        MessageBox.Show("Панель уже открыта.", "Peak Stamina");
                        return 0;
                    }
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new PanelWindow(installation));
                }
                return 0;
            }
            catch (Exception error)
            {
                if (args.Length == 0) MessageBox.Show(error.Message, "Peak Stamina", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
