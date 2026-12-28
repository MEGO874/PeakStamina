using System;
using System.Collections.Generic;

namespace PeakStamina
{
    internal struct Indicator
    {
        public int X, Y;
        public bool Edge;
        public double Angle;
    }

    internal sealed class MarkerLayout
    {
        private const int Margin = 16;
        private struct Region
        {
            public int X, Y, Width;
        }
        private readonly List<Region> labels = new List<Region>();
        private int width, height;
        public int ListsBottom { get; set; }

        public void Begin(int screenWidth, int screenHeight, int bottom)
        {
            width = screenWidth;
            height = screenHeight;
            ListsBottom = bottom;
            labels.Clear();
        }

        public Indicator Project(float viewportX, float viewportY, float depth)
        {
            double dx = (viewportX - .5) * width;
            double dy = (.5 - viewportY) * height;
            int halfX = width / 2, halfY = height / 2;
            bool edge = depth <= 0 || Math.Abs(dx) > halfX - Margin || Math.Abs(dy) > halfY - Margin;
            if (edge)
            {
                if (depth < 0) { dx = -dx; dy = -dy; }
                if (Math.Abs(dx) + Math.Abs(dy) < 0.01) dy = 1;
                double divisor = Math.Max(Math.Abs(dx) / (halfX - Margin), Math.Abs(dy) / (halfY - Margin));
                dx /= divisor;
                dy /= divisor;
            }
            return new Indicator { X = halfX + (int)Math.Round(dx), Y = halfY + (int)Math.Round(dy),
                Edge = edge, Angle = Math.Atan2(dy, dx) };
        }

        public void Draw(ICanvas c, Indicator point, string label, Ink tint, int textWidth)
        {
            if (point.Edge) Arrow(c, point, tint);
            else
            {
                c.Fill(point.X - 3, point.Y - 3, 7, 7, Ink.Black);
                c.Fill(point.X - 2, point.Y - 2, 5, 5, tint);
            }
            if (label.Length == 0) return;
            int w = Math.Min(width - 48, Math.Max(20, textWidth + 6));
            int x = Math.Min(width - w - 28, Math.Max(28, point.X - w / 2));
            int y = point.Y < 40 ? point.Y + 10 : point.Y - 29;
            y = Math.Min(height - 26, Math.Max(6, y));
            y = FindSpace(x, y, w);
            labels.Add(new Region { X = x, Y = y, Width = w });
            c.Hud(x, y, w, label, tint, Align.Center);
        }

        private int FindSpace(int x, int y, int w)
        {
            for (int i = 0; i < 25; i++)
            {
                int candidate = y + ((i + 1) / 2) * (i % 2 == 0 ? 21 : -21);
                if (candidate < 5 || candidate > height - 25) continue;
                if (ListsBottom > 0 && x + w > width - TeamLists.Width - 26 &&
                    candidate + 20 > TeamLists.Top && candidate < ListsBottom) continue;
                bool overlap = false;
                foreach (var r in labels)
                {
                    if (Math.Abs(r.Y - candidate) >= 20 || x >= r.X + r.Width || x + w <= r.X) continue;
                    overlap = true;
                    break;
                }
                if (!overlap) return candidate;
            }
            return y;
        }

        private static void Arrow(ICanvas canvas, Indicator p, Ink tint)
        {
            double x = Math.Cos(p.Angle), y = Math.Sin(p.Angle);
            for (int pass = 0; pass < 2; pass++)
            {
                int r = pass == 0 ? 2 : 1;
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i <= 8; i++)
                    {
                        int px = p.X + (int)Math.Round((4 - i) * x + side * i * .75 * y);
                        int py = p.Y + (int)Math.Round((4 - i) * y - side * i * .75 * x);
                        canvas.Fill(px - r, py - r, r * 2 + 1, r * 2 + 1, pass == 0 ? Ink.Black : tint);
                    }
            }
        }
    }
}
