namespace PeakStamina
{
    internal enum Ink { Panel, Bar, Border, Control, Active, Text, Muted, Mint, Amber, Rose, Black }
    internal enum Align { Left, Center, Right }

    internal interface ICanvas
    {
        void Fill(int x, int y, int width, int height, Ink color);
        void Icon(IconArt art, int centerX, int top, int size);
        void Text(int x, int y, int width, int height, string text, Ink color, Align align);
    }

    internal static class Interface
    {
        public static readonly int[] Rgb =
        {
            0x202327, 0x303842, 0x606975, 0x3a424c, 0x425f83,
            0xe9edf1, 0xb3bdc9, 0x71f3ce, 0xffc970, 0xff8998, 0x060709
        };

        public static Ink Tint(Condition state)
        {
            return state == Condition.Dead ? Ink.Rose : state == Condition.Down ? Ink.Amber : Ink.Mint;
        }

        public static void Label(this ICanvas canvas, int x, int y, int width, string text,
            Ink color = Ink.Text, Align align = Align.Left)
        {
            canvas.Text(x, y, width, 20, text, color, align);
        }

        public static void Hud(this ICanvas canvas, int x, int y, int width, string text, Ink color, Align align)
        {
            if (string.IsNullOrEmpty(text)) return;
            canvas.Label(x - 1, y, width, text, Ink.Black, align);
            canvas.Label(x + 1, y, width, text, Ink.Black, align);
            canvas.Label(x, y - 1, width, text, Ink.Black, align);
            canvas.Label(x, y + 1, width, text, Ink.Black, align);
            canvas.Label(x, y, width, text, color, align);
        }
    }
}
