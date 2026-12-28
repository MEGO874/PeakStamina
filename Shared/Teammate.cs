using System;

namespace PeakStamina
{
    internal enum Condition { Alive, Down, Dead }

    internal sealed class Teammate
    {
        public string Name;
        public bool Local;
        public Condition State;
        public bool Spectating;
        public bool WatchingMe;
        public string Watching;
        public bool HasLocation;
        public int Meters;
        public int Height;

        public static Condition Classify(bool dead, bool down, bool fullyDown)
        {
            if (dead) return Condition.Dead;
            return down || fullyDown ? Condition.Down : Condition.Alive;
        }

        public void SetTarget(bool spectating, string name, bool targetIsLocal)
        {
            Spectating = spectating;
            WatchingMe = spectating && targetIsLocal && !Local;
            Watching = !spectating ? "" : targetIsLocal ? "YOU" : name ?? "?";
        }

        public static string Clean(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Player";
            name = name.Trim().Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
            return Shorten(name, 24);
        }

        public static string Shorten(string name, int limit)
        {
            if (name.Length <= limit) return name;
            int end = limit - 1;
            if (char.IsHighSurrogate(name[end - 1])) end--;
            return name.Substring(0, end) + "…";
        }

        public string Label(OverlaySettings settings)
        {
            string text = settings[Option.Names] ? Shorten(Name, 16) : "";
            if (State != Condition.Alive) text += State == Condition.Dead ? " LAST" : " DOWN";
            if (settings[Option.Distance]) text += " [" + Meters + "m]";
            if (settings[Option.Altitude] && Math.Abs(Height) >= 3)
                text += (Height > 0 ? " +" : " ") + Height + "m";
            return text.Trim();
        }
    }
}
