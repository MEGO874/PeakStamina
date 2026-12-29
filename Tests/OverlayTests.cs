using System;
using System.Collections.Generic;
using System.IO;

namespace PeakStamina
{
    internal sealed class CharacterData
    {
        public bool dead, passedOut, fullyPassedOut;
        public static implicit operator bool(CharacterData data) { return data != null; }
    }

    internal sealed class PlayerGhost
    {
        public Character m_owner, m_target;
        public static implicit operator bool(PlayerGhost value) { return value != null; }
    }

    internal static class PlayerHandler
    {
        public static readonly List<Character> Players = new List<Character>();
        public static List<Character> GetAllPlayerCharacters() { return Players; }
    }

    internal static class MainCameraMovement
    {
        public static Character specCharacter;
    }

    internal static class OverlayTests
    {
        private static void Check(bool value, string label) { Tests.Check(value, label); }

        public static void Run(string temp, string output)
        {
            TestRoster();
            TestSettings(temp);
            TestProjection();
            TestMenu();
            Preview.Render(output);
        }

        private static void TestRoster()
        {
            var roster = new PlayerRoster();
            var me = Character.localCharacter = new Character { characterName = "Me" };
            var scout = new Character { IsLocal = false, characterName = "Scout" };
            var teammate = new Character { IsLocal = false, characterName = "Alex" };
            var ghost = new PlayerGhost { m_owner = scout, m_target = me };
            scout.Ghost = ghost;
            scout.data.dead = scout.data.passedOut = true;
            teammate.data.fullyPassedOut = true;
            PlayerHandler.Players.AddRange(new[] { me, scout, teammate, null, new Character { data = null },
                new Character { IsPlayerControlled = false } });
            roster.Refresh();
            var rows = roster.Team;
            Check(rows.Count == 3 && rows[0].Local && !rows[1].Local, "human teammates only");
            Check(rows[1].State == Condition.Dead && rows[1].WatchingMe && rows[1].Watching == "YOU", "ghost watching local");
            Check(!rows[2].Spectating && rows[2].State == Condition.Down, "unconscious is not dead");
            ghost.m_target = teammate;
            roster.Refresh();
            Check(!rows[1].WatchingMe && rows[1].Watching == "Alex", "target changed");
            var settings = new OverlaySettings();
            settings[Option.OnlyWatchingMe] = true;
            var canvas = new TextProbe();
            TeamLists.Draw(canvas, rows, settings, 800, 600);
            Check(!canvas.Has("Spectators") && canvas.Has("Dead  [1]"), "my watchers filter preserves dead list");
            ghost.m_target = null;
            roster.Refresh();
            Check(rows[1].Spectating && rows[1].Watching == "?", "unknown target");
            scout.Ghost = null;
            roster.Refresh();
            Check(!rows[1].Spectating && rows[1].State == Condition.Dead, "dead without ghost");
            scout.data.dead = scout.data.passedOut = false;
            me.data.passedOut = true;
            MainCameraMovement.specCharacter = scout;
            roster.Refresh();
            Check(rows[1].State == Condition.Alive && !rows[1].Spectating, "revival");
            Check(rows[0].Watching == "Scout" && !rows[0].WatchingMe, "local downed camera");
            MainCameraMovement.specCharacter = null;
            PlayerHandler.Players.Remove(teammate);
            roster.Refresh();
            Check(rows.Count == 2 && roster.Characters.Count == 2, "left lobby");
            Character.localCharacter = null;
            roster.Refresh();
            Check(rows.Count == 0 && roster.Characters.Count == 0, "clear on session transition");
            PlayerHandler.Players.Clear();
            Check(Teammate.Clean("  A\nB  ") == "A B" && Teammate.Clean(null) == "Player", "sanitize names");
            Check(Teammate.Shorten("123456789", 5) == "1234…", "compact label");
        }

        private static void TestSettings(string temp)
        {
            var settings = new OverlaySettings();
            string path = Path.Combine(temp, "overlay.ini");
            settings.Load(path);
            Check(settings.InRange(5000f) && settings[Option.Overlay], "unlimited range default");
            settings.RangeStep = 4;
            settings.Width = 3;
            settings[Option.Spectators] = false;
            settings.Save(path);
            var restored = new OverlaySettings();
            restored.Load(path);
            Check(restored.Width == 3 && restored.InRange(100) && !restored.InRange(101), "range persistence");
            Check(!restored[Option.Spectators] && restored[Option.Dead], "independent filters");
            File.WriteAllText(path, "999=1\nRangeStep=-99\nWidth=200\nSpectators=abc");
            restored.Load(path);
            Check(restored.RangeStep == 0 && restored.Width == 4 && !restored[Option.Spectators], "clamp invalid settings");
        }

        private static void TestProjection()
        {
            var layout = new MarkerLayout();
            layout.Begin(1280, 720, 0);
            var center = layout.Project(.5f, .5f, 8f);
            Check(center.X == 640 && center.Y == 360 && !center.Edge, "center projection");
            Check(layout.Project(.5f, 2f, 1f).Y == 16, "above viewport");
            Check(layout.Project(1.4f, .5f, 1f).X == 1264, "right viewport");
            Check(layout.Project(.5f, .5f, -2f).Y == 704, "directly behind");
            Check(layout.Project(.8f, .5f, -2f).X == 16, "behind left");
            var canvas = new TextProbe();
            layout.Draw(canvas, center, "first", Ink.Mint, 90);
            layout.Draw(canvas, center, "second", Ink.Mint, 90);
            Check(Math.Abs(canvas.Lines["first"] - canvas.Lines["second"]) >= 20, "stack overlapping tags");
            var player = new Teammate { State = Condition.Dead, Name = "Scout", Meters = 35, Height = -17 };
            Check(player.Label(new OverlaySettings()) == "Scout LAST [35m] -17m", "dead position label");
        }

        private static void TestMenu()
        {
            var team = new List<Teammate>();
            var settings = new OverlaySettings();
            var panel = new MenuPanel(settings, team);
            Check(panel.Click(402, 11) == MenuAction.Close, "close button");
            Check(panel.Click(27, 13) == MenuAction.Drag, "drag title");
            Check(panel.Click(32, 241) == MenuAction.Stamina, "stamina action");
            panel.Click(310, 41);
            Check(!settings[Option.Overlay], "HUD switch");
            panel.Click(15, 66);
            Check(!settings[Option.Markers], "marker switch");
            panel.Click(280, 113);
            Check(!settings[Option.Spectators], "spectator switch");
            panel.Click(10, 190);
            panel.Drag(900);
            panel.Release();
            panel.Drag(10);
            Check(settings.RangeStep == OverlaySettings.MaxRangeStep, "bounded slider and release");
            panel.Click(211, 190);
            Check(settings.Width == 1, "min width");
            panel.Click(109, 40);
            var probe = new TextProbe();
            panel.Draw(probe, false, -1, -1);
            Check(panel.OnTeam && probe.Has("Waiting for players"), "empty team");
            for (int i = 0; i < 9; i++) team.Add(new Teammate { Name = "Scout " + i });
            panel.Scroll(1);
            panel.Draw(probe, false, -1, -1);
            Check(probe.Has("Scout 8") && probe.Has("2 / 2"), "expanded lobby pagination");
        }

        internal sealed class TextProbe : ICanvas
        {
            public readonly Dictionary<string, int> Lines = new Dictionary<string, int>();
            public readonly List<IconArt> Icons = new List<IconArt>();
            public bool Has(string value) { return Lines.ContainsKey(value); }
            public void Icon(IconArt art, int centerX, int top, int size) { Icons.Add(art); }
            public void Fill(int x, int y, int width, int height, Ink color) { }
            public void Text(int x, int y, int w, int h, string text, Ink color, Align align) { Lines[text] = y; }
        }
    }
}
