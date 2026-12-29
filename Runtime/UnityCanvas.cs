using UnityEngine;

namespace PeakStamina
{
    internal sealed class UnityCanvas : ICanvas
    {
        private static readonly Color[] Colors = MakePalette();
        private GUIStyle style;
        private readonly GUIContent content = new GUIContent();
        private float scale;
        private Vector2 origin;

        private static Color[] MakePalette()
        {
            var colors = new Color[Interface.Rgb.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                int rgb = Interface.Rgb[i];
                colors[i] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb,
                    (byte)(i == (int)Ink.Panel ? 241 : 255));
            }
            return colors;
        }

        public void Begin(Vector2 topLeft, float zoom, bool hud)
        {
            scale = zoom;
            origin = topLeft;
            if (style == null) style = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false,
                padding = new RectOffset(), clipping = TextClipping.Clip };
            style.fontSize = Mathf.RoundToInt((hud ? 14 : 13) * zoom);
            style.fontStyle = hud ? FontStyle.Bold : FontStyle.Normal;
        }

        public int Measure(string text)
        {
            content.text = text;
            return Mathf.CeilToInt(style.CalcSize(content).x / scale);
        }

        private Rect Area(int x, int y, int w, int h)
        {
            return Rect.MinMaxRect(Mathf.Round(origin.x + x * scale), Mathf.Round(origin.y + y * scale),
                Mathf.Round(origin.x + (x + w) * scale), Mathf.Round(origin.y + (y + h) * scale));
        }

        public void Icon(IconArt art, int centerX, int top, int size)
        {
            int width = art.DrawWidth(size);
            GUI.color = Color.white;
            IconTextures.Draw(art, Area(centerX - width / 2, top, width, art.DrawHeight(size)));
        }

        public void Fill(int x, int y, int width, int height, Ink color)
        {
            if (width <= 0 || height <= 0) return;
            GUI.color = Colors[(int)color];
            GUI.DrawTexture(Area(x, y, width, height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public void Text(int x, int y, int width, int height, string text, Ink color, Align align)
        {
            style.normal.textColor = Colors[(int)color];
            style.alignment = align == Align.Left ? TextAnchor.MiddleLeft :
                align == Align.Right ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            content.text = text;
            GUI.Label(Area(x, y, width, height), content, style);
        }
    }
}
