using System;
using System.IO;

namespace PeakStamina
{
    internal sealed class IconArt
    {
        public static readonly IconArt Burger = new IconArt("Food.png", 184, 208, 656, 608);
        public static readonly IconArt Suitcase = new IconArt("Luggage.png", 275, 76, 488, 872);
        public readonly string Resource;
        public readonly int Left, Top, Width, Height;

        private IconArt(string resource, int left, int top, int width, int height)
        {
            Resource = resource;
            Left = left;
            Top = top;
            Width = width;
            Height = height;
        }

        public int DrawWidth(int size)
        {
            return (int)Math.Round((double)size * Width / Math.Max(Width, Height));
        }

        public int DrawHeight(int size)
        {
            return (int)Math.Round((double)size * Height / Math.Max(Width, Height));
        }

        public byte[] Read()
        {
            using (var input = typeof(IconArt).Assembly.GetManifestResourceStream(Resource))
            using (var bytes = new MemoryStream())
            {
                if (input == null) throw new InvalidDataException("Missing embedded icon " + Resource);
                input.CopyTo(bytes);
                return bytes.ToArray();
            }
        }

        public void Draw(ICanvas canvas, int centerX, int top, int size, int meters, bool distance)
        {
            canvas.Icon(this, centerX, top, size);
            if (distance) canvas.Hud(centerX - 32, top + DrawHeight(size), 64, meters + "m", Ink.Text, Align.Center);
        }
    }
}
