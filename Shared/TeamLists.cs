using System;
using System.Collections.Generic;

namespace PeakStamina
{
    internal static class TeamLists
    {
        public const int Width = 243;
        public const int Top = 54;
        private const int Line = 19;

        public static int Draw(ICanvas canvas, List<Teammate> team, OverlaySettings settings, int screenWidth, int height)
        {
            if (!settings[Option.Overlay]) return 0;
            int watchers = 0, dead = 0;
            foreach (var member in team)
            {
                if (Shown(member, settings, true)) watchers++;
                if (Shown(member, settings, false)) dead++;
            }
            if (watchers + dead == 0) return 0;
            int sections = watchers > 0 && dead > 0 ? 2 : 1;
            int room = Math.Max(2, (height - Top - 75) / sections / Line - 1);
            int left = screenWidth - Width - 20;
            int y = Top;
            if (watchers > 0) y = Section(canvas, team, settings, left, y, true, watchers, room);
            if (dead > 0) y = Section(canvas, team, settings, left, y, false, dead, room);
            return y;
        }

        private static bool Shown(Teammate player, OverlaySettings settings, bool watchers)
        {
            if (!watchers) return settings[Option.Dead] && player.State == Condition.Dead;
            return settings[Option.Spectators] && player.Spectating &&
                (!settings[Option.OnlyWatchingMe] || player.WatchingMe);
        }

        private static int Section(ICanvas c, List<Teammate> team, OverlaySettings settings, int x, int y,
            bool watchers, int count, int room)
        {
            string title = !watchers ? "Dead" : settings[Option.OnlyWatchingMe] ? "Watching me" : "Spectators";
            c.Hud(x, y, Width, title + "  [" + count + "]", watchers ? Ink.Mint : Ink.Rose, Align.Right);
            y += Line + 1;
            int rows = 0;
            foreach (var person in team)
            {
                if (!Shown(person, settings, watchers)) continue;
                if (rows == room - 1 && count > room)
                {
                    c.Hud(x, y, Width, "+" + (count - rows) + " more in Team", Ink.Muted, Align.Right);
                    y += Line;
                    break;
                }
                string name = person.Local ? "YOU" : Teammate.Shorten(person.Name, watchers ? 11 : 16);
                if (watchers) name += "  >  " + Teammate.Shorten(person.Watching, 11);
                else if (person.HasLocation && !person.Local && settings[Option.Distance]) name += "  [" + person.Meters + "m]";
                c.Hud(x, y, Width, name, watchers && person.WatchingMe ? Ink.Amber : Ink.Text, Align.Right);
                rows++;
                y += Line;
            }
            return y + 10;
        }
    }
}
