using System;
using System.Drawing;

namespace SwfToExe
{
    public enum ThemeMode
    {
        Light,
        Dark
    }

    public sealed class Palette
    {
        public Color Background;
        public Color Surface;
        public Color SurfaceAlt;
        public Color Border;
        public Color BorderStrong;
        public Color Text;
        public Color TextMuted;
        public Color Accent;
        public Color AccentHover;
        public Color AccentPressed;
        public Color OnAccent;
        public Color Hover;
        public Color Selected;
        public Color Success;
        public Color Danger;
        public Color Warning;
        public Color Track;
    }

    public static class Theme
    {
        public static ThemeMode Mode = ThemeMode.Light;
        public static Palette P = Light();

        public static void Apply(ThemeMode mode)
        {
            Mode = mode;
            P = mode == ThemeMode.Dark ? Dark() : Light();
        }

        public static Color Mix(Color a, Color b, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * amount),
                (int)Math.Round(a.R + (b.R - a.R) * amount),
                (int)Math.Round(a.G + (b.G - a.G) * amount),
                (int)Math.Round(a.B + (b.B - a.B) * amount));
        }

        private static Palette Light()
        {
            Palette p = new Palette();
            p.Background = Color.FromArgb(0xF5, 0xF6, 0xF8);
            p.Surface = Color.White;
            p.SurfaceAlt = Color.FromArgb(0xFA, 0xFB, 0xFC);
            p.Border = Color.FromArgb(0xE4, 0xE7, 0xEC);
            p.BorderStrong = Color.FromArgb(0xD0, 0xD5, 0xDD);
            p.Text = Color.FromArgb(0x11, 0x18, 0x27);
            p.TextMuted = Color.FromArgb(0x6B, 0x72, 0x80);
            p.Accent = Color.FromArgb(0x25, 0x63, 0xEB);
            p.AccentHover = Color.FromArgb(0x1D, 0x4E, 0xD8);
            p.AccentPressed = Color.FromArgb(0x1E, 0x40, 0xAF);
            p.OnAccent = Color.White;
            p.Hover = Color.FromArgb(0xF3, 0xF4, 0xF6);
            p.Selected = Color.FromArgb(0xE8, 0xF0, 0xFE);
            p.Success = Color.FromArgb(0x15, 0x80, 0x3D);
            p.Danger = Color.FromArgb(0xDC, 0x26, 0x26);
            p.Warning = Color.FromArgb(0xB4, 0x53, 0x09);
            p.Track = Color.FromArgb(0xE5, 0xE7, 0xEB);
            return p;
        }

        private static Palette Dark()
        {
            Palette p = new Palette();
            p.Background = Color.FromArgb(0x14, 0x16, 0x1B);
            p.Surface = Color.FromArgb(0x1C, 0x1F, 0x26);
            p.SurfaceAlt = Color.FromArgb(0x22, 0x26, 0x2F);
            p.Border = Color.FromArgb(0x2C, 0x31, 0x3B);
            p.BorderStrong = Color.FromArgb(0x3A, 0x40, 0x4C);
            p.Text = Color.FromArgb(0xE8, 0xEA, 0xED);
            p.TextMuted = Color.FromArgb(0x9A, 0xA0, 0xAA);
            p.Accent = Color.FromArgb(0x3B, 0x82, 0xF6);
            p.AccentHover = Color.FromArgb(0x60, 0xA5, 0xFA);
            p.AccentPressed = Color.FromArgb(0x25, 0x63, 0xEB);
            p.OnAccent = Color.White;
            p.Hover = Color.FromArgb(0x25, 0x2A, 0x33);
            p.Selected = Color.FromArgb(0x1E, 0x2C, 0x44);
            p.Success = Color.FromArgb(0x4A, 0xDE, 0x80);
            p.Danger = Color.FromArgb(0xF8, 0x71, 0x71);
            p.Warning = Color.FromArgb(0xFB, 0xBF, 0x24);
            p.Track = Color.FromArgb(0x2A, 0x2F, 0x39);
            return p;
        }
    }

    public static class UiMetrics
    {
        public static float Scale = 1f;

        public static void Init()
        {
            float dpi = Native.Win32.SystemDpi;
            Scale = dpi / 96f;
            if (Scale < 1f) Scale = 1f;
        }

        public static int S(int value)
        {
            return (int)Math.Round(value * Scale);
        }

        public static float SF(float value)
        {
            return value * Scale;
        }
    }

    public static class UiFonts
    {
        public static string Family
        {
            get { return L.IsChinese ? "Microsoft YaHei UI" : "Segoe UI"; }
        }

        public static Font Get(float size, FontStyle style)
        {
            return new Font(Family, size, style, GraphicsUnit.Point);
        }

        public static Font Body
        {
            get { return Get(9.5f, FontStyle.Regular); }
        }

        public static Font Small
        {
            get { return Get(8.5f, FontStyle.Regular); }
        }

        public static Font Strong
        {
            get { return Get(9.5f, FontStyle.Bold); }
        }

        public static Font Title
        {
            get { return Get(15f, FontStyle.Bold); }
        }

        public static Font Subtitle
        {
            get { return Get(9f, FontStyle.Regular); }
        }
    }
}
