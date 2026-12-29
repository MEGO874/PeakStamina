using System;
using System.Collections.Generic;

namespace PeakStamina
{
    internal enum MenuAction { None, Close, Stamina, Save, Drag }
    internal enum Tab { Overlay, Team, Items }

    internal sealed class MenuPanel
    {
        public const int Width = 414;
        public const int Height = 270;
        private const int PageSize = 7;
        private const int Column = 201;
        private const int FirstRow = 59;
        private const int Row = 23;
        private const int SliderY = 186;
        private const int ItemsSliderY = 119;
        private const int SliderWidth = 191;
        private const int Footer = 239;
        private static readonly Option[] Options =
        {
            Option.Markers, Option.Outline, Option.Names, Option.Distance, Option.Altitude,
            Option.Directions, Option.LastPositions, Option.Spectators, Option.OnlyWatchingMe, Option.Dead
        };
        private static readonly string[] Titles =
        {
            "Player markers", "Model outlines", "Player names", "Distance", "Vertical difference",
            "Off-screen arrows", "Last living positions", "Spectators", "Watching me only", "Dead players"
        };
        private readonly OverlaySettings settings;
        private static readonly Option[] ItemOptions = { Option.Food, Option.ItemDistance, Option.Luggage, Option.Backpacks };
        private static readonly string[] ItemTitles = { "Food", "Item distance", "Unopened luggage", "Ground backpacks" };
        private readonly List<Teammate> team;
        private int page;
        private int dragSlider = -1;
        public Tab Current { get; private set; }
        public bool OnTeam { get { return Current == Tab.Team; } }
        private int Pages { get { return Math.Max(1, (team.Count + PageSize - 1) / PageSize); } }

        public MenuPanel(OverlaySettings settings, List<Teammate> team)
        {
            this.settings = settings;
            this.team = team;
        }

        public void Scroll(int direction)
        {
            if (OnTeam) page = Math.Max(0, Math.Min(Pages - 1, page + direction));
        }

        public MenuAction Click(int x, int y)
        {
            dragSlider = -1;
            if (x < 0 || y < 0 || x >= Width || y >= Height) return MenuAction.None;
            if (y < 24) return x >= Width - 26 ? MenuAction.Close : MenuAction.Drag;
            if (y >= 30 && y < 52)
            {
                if (x >= 10 && x < 86) Current = Tab.Overlay;
                if (x >= 89 && x < 176) Current = Tab.Team;
                if (x >= 179 && x < 255) Current = Tab.Items;
                if (x >= 274 && x < Width - 10) return Toggle(Option.Overlay);
                return MenuAction.None;
            }
            if (y >= Footer && y < Footer + 22 && x >= 10 && x < 202) return MenuAction.Stamina;
            if (OnTeam)
            {
                if (y >= 210 && y < 232 && x >= 346 && x < 404) Scroll(x < 375 ? -1 : 1);
                return MenuAction.None;
            }
            if (x < 10 || x >= Width - 10 || (x - 10) % Column >= SliderWidth) return MenuAction.None;
            int column = (x - 10) / Column;
            bool items = Current == Tab.Items;
            var options = items ? ItemOptions : Options;
            int rows = options.Length / 2;
            if (y >= FirstRow && y < FirstRow + rows * Row)
                return Toggle(options[column * rows + (y - FirstRow) / Row]);
            int sliderTop = items ? ItemsSliderY : SliderY;
            if (y < sliderTop || y >= sliderTop + 20) return MenuAction.None;
            dragSlider = column;
            Drag(x);
            return MenuAction.Save;
        }

        private MenuAction Toggle(Option option)
        {
            settings[option] = !settings[option];
            return MenuAction.Save;
        }

        public void Drag(int x)
        {
            if (dragSlider < 0) return;
            double fraction = Math.Max(0, Math.Min(1, (x - 10 - dragSlider * Column) / (SliderWidth - 1.0)));
            if (Current == Tab.Items)
            {
                if (dragSlider == 0) settings.ItemRangeStep = (int)Math.Round(fraction * OverlaySettings.MaxItemRangeStep);
                else settings.IconSize = OverlaySettings.MinIconSize +
                    (int)Math.Round(fraction * (OverlaySettings.MaxIconSize - OverlaySettings.MinIconSize));
            }
            else if (dragSlider == 0) settings.RangeStep = (int)Math.Round(fraction * OverlaySettings.MaxRangeStep);
            else settings.Width = 1 + (int)Math.Round(fraction * 3);
        }

        public void Release() { dragSlider = -1; }

        public void Draw(ICanvas c, bool stamina, int mouseX, int mouseY)
        {
            c.Fill(0, 0, Width, Height, Ink.Border);
            c.Fill(1, 1, Width - 2, Height - 2, Ink.Panel);
            c.Fill(1, 1, Width - 2, 23, Ink.Bar);
            c.Label(10, 2, 160, "Peak Stamina");
            c.Label(Width - 26, 2, 24, "×", Ink.Text, Align.Center);
            Button(c, 10, 30, 76, "Overlay", Current == Tab.Overlay);
            Button(c, 89, 30, 87, "Team (" + team.Count + ")", OnTeam);
            Button(c, 179, 30, 76, "Items", Current == Tab.Items);
            Check(c, 274, 30, 130, "Show HUD  [F8]", settings[Option.Overlay], false);
            if (OnTeam) DrawTeam(c);
            else DrawControls(c, mouseX, mouseY);
            Check(c, 10, Footer, 192, "Infinite stamina  [J]", stamina, false);
            c.Label(204, Footer, 198, "Insert / Esc to close", Ink.Muted, Align.Right);
        }

        private void DrawControls(ICanvas c, int mouseX, int mouseY)
        {
            bool items = Current == Tab.Items;
            var options = items ? ItemOptions : Options;
            var titles = items ? ItemTitles : Titles;
            int rows = options.Length / 2;
            for (int i = 0; i < options.Length; i++)
            {
                int x = 10 + (i / rows) * Column;
                int y = FirstRow + (i % rows) * Row;
                bool hover = mouseX >= x && mouseX < x + SliderWidth && mouseY >= y && mouseY < y + Row;
                Check(c, x, y, SliderWidth, titles[i], settings[options[i]], hover);
            }
            if (items)
            {
                DrawItems(c);
                return;
            }
            string range = settings.RangeStep == 0 ? "All" : settings.RangeStep * OverlaySettings.RangeIncrement + " m";
            Slider(c, 10, SliderY, settings.RangeStep, OverlaySettings.MaxRangeStep, "Range   " + range);
            Slider(c, 10 + Column, SliderY, settings.Width - 1, 3, "Outline   " + settings.Width + " px");
            c.Label(10, 211, 105, "Alive", Ink.Mint);
            c.Label(10 + Column / 2, 211, 100, "Down", Ink.Amber);
            c.Label(10 + Column, 211, 190, "Dead  ·  last position", Ink.Rose);
        }

        private void DrawItems(ICanvas c)
        {
            string range = settings.ItemRangeStep == 0 ? "All" :
                settings.ItemRangeStep * OverlaySettings.ItemRangeIncrement + " m";
            Slider(c, 10, ItemsSliderY, settings.ItemRangeStep, OverlaySettings.MaxItemRangeStep, "Item range   " + range);
            Slider(c, 10 + Column, ItemsSliderY, settings.IconSize - OverlaySettings.MinIconSize,
                OverlaySettings.MaxIconSize - OverlaySettings.MinIconSize, "Icon size   " + settings.IconSize + " px");
            c.Fill(10, 150, Width - 20, 79, Ink.Bar);
            bool distance = settings[Option.ItemDistance];
            int top = 190 - (settings.IconSize + (distance ? 20 : 0)) / 2;
            if (settings[Option.Food]) IconArt.Burger.Draw(c, 105, top, settings.IconSize, 12, distance);
            else c.Label(10, 180, SliderWidth, "Food off", Ink.Muted, Align.Center);
            if (settings[Option.Luggage] || settings[Option.Backpacks])
                IconArt.Suitcase.Draw(c, 306, top, settings.IconSize, 35, distance);
            else c.Label(211, 180, SliderWidth, "Bags off", Ink.Muted, Align.Center);
        }

        private void DrawTeam(ICanvas c)
        {
            page = Math.Min(page, Pages - 1);
            c.Label(10, 57, 122, "Player", Ink.Muted);
            c.Label(139, 57, 66, "State", Ink.Muted);
            c.Label(208, 57, 65, "Range", Ink.Muted);
            c.Label(278, 57, 126, "Watching", Ink.Muted);
            if (team.Count == 0) c.Label(10, 127, Width - 20, "Waiting for players", Ink.Muted, Align.Center);
            for (int row = 0; row < PageSize && row + page * PageSize < team.Count; row++)
            {
                var player = team[row + page * PageSize];
                int y = 77 + row * 19;
            c.Label(10, y, 122, player.Local ? "YOU" : Teammate.Shorten(player.Name, 15));
                c.Label(139, y, 66, player.State.ToString(), Interface.Tint(player.State));
                string distance = !player.Local && player.HasLocation ? player.Meters + "m" : "–";
                c.Label(208, y, 65, distance);
            c.Label(278, y, 126, player.Spectating ? Teammate.Shorten(player.Watching, 15) : "–",
                player.WatchingMe ? Ink.Amber : Ink.Text);
            }
            if (Pages <= 1) return;
            c.Label(271, 211, 68, (page + 1) + " / " + Pages, Ink.Muted, Align.Right);
            Button(c, 346, 210, 27, "<", false);
            Button(c, 377, 210, 27, ">", false);
        }

        private static void Check(ICanvas c, int x, int y, int width, string label, bool enabled, bool hover)
        {
            if (hover) c.Fill(x, y, width, 20, Ink.Bar);
            c.Fill(x, y + 3, 15, 15, enabled ? Ink.Active : Ink.Control);
            if (enabled) c.Label(x, y, 15, "X", Ink.Text, Align.Center);
            c.Label(x + 21, y, width - 21, label);
        }

        private static void Slider(ICanvas c, int x, int y, int value, int maximum, string label)
        {
            c.Fill(x, y, SliderWidth, 20, Ink.Control);
            int cursor = value * (SliderWidth - 7) / maximum;
            c.Fill(x, y, cursor, 20, Ink.Active);
            c.Fill(x + cursor, y, 7, 20, Ink.Muted);
            c.Label(x, y, SliderWidth, label, Ink.Text, Align.Center);
        }

        private static void Button(ICanvas c, int x, int y, int width, string label, bool selected)
        {
            c.Fill(x, y, width, 22, selected ? Ink.Active : Ink.Control);
            c.Label(x, y + 1, width, label, Ink.Text, Align.Center);
        }
    }
}
