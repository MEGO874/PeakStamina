using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace PeakStamina
{
    internal sealed class PanelWindow : Form
    {
        private static readonly TimeSpan LaunchTimeout = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan ExitDelay = TimeSpan.FromSeconds(3);
        private readonly Timer timer = new Timer { Interval = 750 };
        private readonly Stopwatch wait = new Stopwatch();
        private readonly Installation game;
        private readonly Label status;
        private readonly Button action;
        private bool sawGame;
        private bool recoveryFailed;
        private bool closeWhenDone;

        public PanelWindow(Installation installation)
        {
            game = installation;
            Font = new Font("Segoe UI", 9.5f);
            Text = "Peak Stamina";
            ClientSize = new Size(344, 127);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            ShowIcon = false;
            BackColor = Color.FromArgb(36, 38, 42);
            ForeColor = Color.Gainsboro;
            var key = Caption("Ins", 12, 13, 43, 38);
            key.Font = new Font("Consolas", 12, FontStyle.Bold);
            key.TextAlign = ContentAlignment.MiddleCenter;
            key.BackColor = Color.FromArgb(65, 77, 94);
            Caption("Insert — меню и список команды", 64, 9, 273, 22).ForeColor = Color.White;
            Caption("J — выносливость     F8 — метки", 64, 30, 273, 22).ForeColor = Color.Silver;
            status = Caption("Готово к запуску", 12, 65, 174, 49);
            action = new Button
            {
                Bounds = new Rectangle(190, 73, 142, 34), Text = "Запустить PEAK",
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.FromArgb(66, 90, 119)
            };
            action.FlatAppearance.BorderSize = 0;
            Controls.Add(action);
            action.Click += ActivateAction;
            timer.Tick += (sender, args) => Poll();
        }

        private Label Caption(string text, int x, int y, int width, int height)
        {
            var label = new Label { Text = text, Bounds = new Rectangle(x, y, width, height),
                TextAlign = ContentAlignment.MiddleLeft };
            Controls.Add(label);
            return label;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Poll();
            timer.Start();
        }

        private void ShowState(string message, string button, bool enabled)
        {
            status.Text = message;
            action.Text = button;
            action.Enabled = enabled;
        }

        private void ActivateAction(object sender, EventArgs e)
        {
            if (recoveryFailed)
            {
                recoveryFailed = false;
                Poll();
                return;
            }
            if (game.Pending)
            {
                WindowState = FormWindowState.Minimized;
                return;
            }
            try
            {
                game.Prepare();
                sawGame = false;
                wait.Restart();
                Process.Start(new ProcessStartInfo(Installation.SteamUri) { UseShellExecute = true });
            }
            catch (Exception error)
            {
                wait.Reset();
                MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            Poll();
        }

        private void Poll()
        {
            if (recoveryFailed) return;
            bool running = Installation.Running();
            if (!game.Pending)
            {
                ShowState(running ? "Сначала закройте PEAK" : "Готово к запуску", "Запустить PEAK", !running);
                return;
            }
            if (running)
            {
                sawGame = true;
                wait.Restart();
                ShowState("PEAK запущена", "Свернуть", true);
                return;
            }
            if (wait.IsRunning && wait.Elapsed < (sawGame ? ExitDelay : LaunchTimeout))
            {
                ShowState(sawGame ? "Завершение игры" : "Ожидание Steam", "Свернуть", true);
                return;
            }
            try
            {
                game.Restore();
                wait.Reset();
                sawGame = false;
                if (closeWhenDone) Close();
                else ShowState("Файлы восстановлены", "Запустить PEAK", true);
            }
            catch (Exception error)
            {
                recoveryFailed = true;
                WindowState = FormWindowState.Normal;
                ShowState("Нужно восстановление", "Повторить", true);
                MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (game.Pending && !recoveryFailed && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                closeWhenDone = true;
                WindowState = FormWindowState.Minimized;
            }
            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            if (WindowState == FormWindowState.Normal) closeWhenDone = false;
            base.OnResize(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
