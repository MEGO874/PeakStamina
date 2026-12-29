using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace PeakStamina
{
    internal sealed class Preview : ICanvas, IDisposable
    {
        private readonly Font font;
        private readonly Graphics graphics;
        private readonly Bitmap image;

        private Preview(int width, int height, bool hud)
        {
            image = new Bitmap(width * 2, height * 2);
            graphics = Graphics.FromImage(image);
            graphics.Clear(Color.FromArgb(52, 61, 70));
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.ScaleTransform(2f, 2f);
            font = new Font("Segoe UI", hud ? 14 : 13, hud ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public static void Render(string output)
        {
            var team = new List<Teammate>
            {
                new Teammate { Name = "YOU", Local = true },
                new Teammate { Name = "Nora", Meters = 39, Height = 22, HasLocation = true },
                new Teammate { Name = "Eli", Meters = 27, Height = -14, HasLocation = true, State = Condition.Down },
                new Teammate { Name = "Max", Meters = 86, Height = -63, HasLocation = true, State = Condition.Dead }
            };
            team[3].SetTarget(true, null, true);
            var settings = new OverlaySettings();
            var panel = new MenuPanel(settings, team);
            using (var menu = new Preview(MenuPanel.Width, MenuPanel.Height, false))
            {
                panel.Draw(menu, true, -1, -1);
                menu.image.Save(Path.Combine(output, "Menu.png"), ImageFormat.Png);
                panel.Click(108, 38);
                panel.Draw(menu, true, -1, -1);
                menu.image.Save(Path.Combine(output, "Team.png"), ImageFormat.Png);
                panel.Click(211, 38);
                panel.Draw(menu, true, -1, -1);
                menu.image.Save(Path.Combine(output, "Items.png"), ImageFormat.Png);
            }
            using (var hud = new Preview(620, 230, true))
            {
                var layout = new MarkerLayout();
                layout.Begin(620, 230, TeamLists.Draw(hud, team, settings, 620, 230));
                for (int i = 1; i < team.Count; i++)
                {
                    var person = team[i];
                    var label = person.Label(settings);
                    var point = layout.Project(i == 1 ? .32f : i == 2 ? -.25f : .59f, i == 1 ? .7f : .21f, 1f);
                    layout.Draw(hud, point, label, Interface.Tint(person.State), (int)hud.graphics.MeasureString(label, hud.font).Width);
                }
                if (!layout.DrawItem(hud, IconArt.Burger, 76, 73, settings.IconSize, 12, true) ||
                    !layout.DrawItem(hud, IconArt.Suitcase, 309, 91, settings.IconSize, 35, true))
                    throw new InvalidOperationException("Item preview overlaps another label.");
                hud.image.Save(Path.Combine(output, "Hud.png"), ImageFormat.Png);
            }
        }

        private static Brush BrushFor(Ink color)
        {
            return new SolidBrush(Color.FromArgb(unchecked((int)0xff000000) | Interface.Rgb[(int)color]));
        }

        public void Icon(IconArt art, int centerX, int top, int size)
        {
            using (var stream = new MemoryStream(art.Read()))
            using (var picture = Image.FromStream(stream))
            {
                int width = art.DrawWidth(size);
                var target = new Rectangle(centerX - width / 2, top, width, art.DrawHeight(size));
                var state = graphics.Save();
                graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(picture, target, art.Left, art.Top, art.Width, art.Height, GraphicsUnit.Pixel);
                graphics.Restore(state);
            }
        }

        public void Fill(int x, int y, int width, int height, Ink color)
        {
            using (var brush = BrushFor(color)) graphics.FillRectangle(brush, x, y, width, height);
        }

        public void Text(int x, int y, int width, int height, string text, Ink color, Align align)
        {
            using (var brush = BrushFor(color))
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center,
                Alignment = (StringAlignment)align, FormatFlags = StringFormatFlags.NoWrap })
                graphics.DrawString(text, font, brush, new RectangleF(x, y, width, height), format);
        }

        public void Dispose()
        {
            font.Dispose();
            graphics.Dispose();
            image.Dispose();
        }
    }
}
