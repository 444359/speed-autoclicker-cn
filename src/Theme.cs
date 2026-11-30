using System.Drawing;

namespace ClickerCn
{
    internal sealed class Palette
    {
        public bool Dark;
        public Color Bg;
        public Color Card;
        public Color Input;
        public Color Text;
        public Color Sub;
        public Color Dim;
        public Color Line;
        public Color Blue;
        public Color BlueHot;
        public Color Red;
        public Color RedHot;
        public Color Gray;
        public Color GrayHot;
        public Color Green;
        public Color Warn;
        public Color GhostText;
        public Color DisabledText;
        public Color DisabledFill;
    }

    internal static class Theme
    {
        public static readonly Palette Dark = new Palette
        {
            Dark = true,
            Bg = Color.FromArgb(11, 18, 32),
            Card = Color.FromArgb(17, 26, 46),
            Input = Color.FromArgb(13, 22, 42),
            Text = Color.FromArgb(234, 240, 255),
            Sub = Color.FromArgb(181, 196, 227),
            Dim = Color.FromArgb(120, 136, 168),
            Line = Color.FromArgb(40, 53, 82),
            Blue = Color.FromArgb(37, 99, 235),
            BlueHot = Color.FromArgb(59, 130, 246),
            Red = Color.FromArgb(153, 27, 27),
            RedHot = Color.FromArgb(190, 40, 40),
            Gray = Color.FromArgb(30, 41, 59),
            GrayHot = Color.FromArgb(45, 58, 82),
            Green = Color.FromArgb(74, 222, 128),
            Warn = Color.FromArgb(248, 180, 80),
            GhostText = Color.FromArgb(234, 240, 255),
            DisabledText = Color.FromArgb(110, 124, 148),
            DisabledFill = Color.FromArgb(26, 34, 51)
        };

        public static readonly Palette Light = new Palette
        {
            Dark = false,
            Bg = Color.FromArgb(243, 246, 251),
            Card = Color.FromArgb(255, 255, 255),
            Input = Color.FromArgb(247, 249, 252),
            Text = Color.FromArgb(15, 23, 42),
            Sub = Color.FromArgb(91, 107, 133),
            Dim = Color.FromArgb(138, 151, 172),
            Line = Color.FromArgb(220, 227, 237),
            Blue = Color.FromArgb(37, 99, 235),
            BlueHot = Color.FromArgb(59, 130, 246),
            Red = Color.FromArgb(220, 38, 38),
            RedHot = Color.FromArgb(239, 68, 68),
            Gray = Color.FromArgb(231, 236, 245),
            GrayHot = Color.FromArgb(214, 222, 234),
            Green = Color.FromArgb(22, 163, 74),
            Warn = Color.FromArgb(194, 118, 10),
            GhostText = Color.FromArgb(31, 42, 61),
            DisabledText = Color.FromArgb(154, 166, 184),
            DisabledFill = Color.FromArgb(237, 241, 247)
        };

        public static Palette Current = Dark;

        public static void Set(bool dark)
        {
            Current = dark ? Dark : Light;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }
}
