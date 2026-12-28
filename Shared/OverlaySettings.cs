using System;
using System.IO;

namespace PeakStamina
{
    internal enum Option
    {
        Overlay, Markers, Outline, Names, Distance, Altitude, Directions, LastPositions, Spectators, Dead, OnlyWatchingMe
    }

    internal sealed class OverlaySettings
    {
        public const int MaxRangeStep = 40;
        public const int RangeIncrement = 25;
        private readonly bool[] flags = { true, true, true, true, true, true, true, true, true, true, false };
        public int RangeStep;
        public int Width = 2;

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
            var lines = new string[flags.Length + 2];
            for (int i = 0; i < flags.Length; i++)
                lines[i] = (Option)i + "=" + (flags[i] ? "1" : "0");
            lines[flags.Length] = "RangeStep=" + RangeStep;
            lines[flags.Length + 1] = "Width=" + Width;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file, lines);
        }
    }
}
