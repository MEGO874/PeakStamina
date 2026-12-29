using System;
using System.IO;

namespace PeakStamina
{
    internal enum Option
    {
        Overlay, Markers, Outline, Names, Distance, Altitude, Directions, LastPositions, Spectators, Dead, OnlyWatchingMe,
        Food, Luggage, Backpacks, ItemDistance
    }

    internal sealed class OverlaySettings
    {
        public const int MaxRangeStep = 40;
        public const int RangeIncrement = 25;
        public const int MaxItemRangeStep = 30;
        public const int ItemRangeIncrement = 10;
        public const int MinIconSize = 18;
        public const int MaxIconSize = 42;
        private readonly bool[] flags = new bool[Enum.GetValues(typeof(Option)).Length];
        public int RangeStep;
        public int Width = 2;
        public int ItemRangeStep = 10;
        public int IconSize = 28;

        public OverlaySettings()
        {
            for (int i = 0; i < flags.Length; i++) flags[i] = (Option)i != Option.OnlyWatchingMe;
        }

        public bool ShowItems
        {
            get { return this[Option.Overlay] && (this[Option.Food] || this[Option.Luggage] || this[Option.Backpacks]); }
        }

        public bool InItemRange(float squaredMeters)
        {
            int range = ItemRangeStep * ItemRangeIncrement;
            return range == 0 || squaredMeters <= range * range;
        }

        public bool this[Option key]
        {
            get { return flags[(int)key]; }
            set { flags[(int)key] = value; }
        }

        public bool InRange(float meters)
        {
            return RangeStep == 0 || meters <= RangeStep * RangeIncrement;
        }

        public void Load(string file)
        {
            if (!File.Exists(file)) return;
            foreach (string line in File.ReadAllLines(file))
            {
                string[] pair = line.Split('=');
                int number;
                if (pair.Length != 2 || !int.TryParse(pair[1], out number)) continue;
                if (pair[0] == "RangeStep") RangeStep = Math.Min(MaxRangeStep, Math.Max(0, number));
                else if (pair[0] == "Width") Width = Math.Min(4, Math.Max(1, number));
                else if (pair[0] == "ItemRangeStep") ItemRangeStep = Math.Min(MaxItemRangeStep, Math.Max(0, number));
                else if (pair[0] == "IconSize") IconSize = Math.Min(MaxIconSize, Math.Max(MinIconSize, number));
                else
                {
                    Option key;
                    if (Enum.TryParse(pair[0], out key) && Enum.IsDefined(typeof(Option), key) &&
                        (number == 0 || number == 1)) this[key] = number == 1;
                }
            }
        }

        public void Save(string file)
        {
            var lines = new string[flags.Length + 4];
            for (int i = 0; i < flags.Length; i++)
                lines[i] = (Option)i + "=" + (flags[i] ? "1" : "0");
            lines[flags.Length] = "RangeStep=" + RangeStep;
            lines[flags.Length + 1] = "Width=" + Width;
            lines[flags.Length + 2] = "ItemRangeStep=" + ItemRangeStep;
            lines[flags.Length + 3] = "IconSize=" + IconSize;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file, lines);
        }
    }
}
