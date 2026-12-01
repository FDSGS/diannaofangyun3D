using System;
using System.Windows;
using System.Windows.Media;

namespace CalmSight
{
    /// <summary>日间 / 暗夜两套配色，取自「个人工作台」的视觉规范。</summary>
    internal static class T
    {
        public static bool Dark;

        public static Color Text;
        public static Color TextSoft;
        public static Color TextFaint;
        public static Color Accent;
        public static Color Panel;
        public static Color PanelBorder;
        public static Color Card;
        public static Color CardBorder;
        public static Color Chip;
        public static Color ChipHover;
        public static Color Line;
        public static Color BtnBg;
        public static Color BtnFg;
        public static Color Track;
        public static Color TitlebarFg;

        static T()
        {
            Load(false);
        }

        public static void Load(bool dark)
        {
            Dark = dark;
            if (dark)
            {
                Text = C("#EDF1EE");
                TextSoft = A("#EDF1EE", 0.56);
                TextFaint = A("#EDF1EE", 0.30);
                Accent = C("#0A84FF");
                Panel = A("#FFFFFF", 0.045);
                PanelBorder = A("#FFFFFF", 0.09);
                Card = A("#FFFFFF", 0.055);
                CardBorder = A("#FFFFFF", 0.07);
                Chip = A("#FFFFFF", 0.08);
                ChipHover = A("#FFFFFF", 0.16);
                Line = A("#FFFFFF", 0.14);
                BtnBg = C("#EDF1EE");
                BtnFg = C("#0B0F0D");
                Track = A("#FFFFFF", 0.06);
                TitlebarFg = A("#EDF1EE", 0.50);
            }
            else
            {
                Text = C("#111111");
                TextSoft = A("#111111", 0.55);
                TextFaint = A("#111111", 0.34);
                Accent = C("#007AFF");
                Panel = A("#FFFFFF", 0.50);
                PanelBorder = A("#FFFFFF", 0.72);
                Card = A("#FFFFFF", 0.72);
                CardBorder = A("#111111", 0.05);
                Chip = A("#111111", 0.06);
                ChipHover = A("#111111", 0.13);
                Line = A("#111111", 0.12);
                BtnBg = C("#111111");
                BtnFg = C("#FFFFFF");
                Track = A("#111111", 0.055);
                TitlebarFg = A("#111111", 0.52);
            }
        }

        public static Color C(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static Color A(string hex, double alpha)
        {
            Color c = C(hex);
            return Color.FromArgb((byte)Math.Round(alpha * 255), c.R, c.G, c.B);
        }

        /// <summary>窗口底色：柔和的浅绿灰 / 深墨绿渐变。</summary>
        public static LinearGradientBrush BaseBrush()
        {
            var b = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            if (Dark)
            {
                b.GradientStops.Add(new GradientStop(C("#161A18"), 0));
                b.GradientStops.Add(new GradientStop(C("#101413"), 0.48));
                b.GradientStops.Add(new GradientStop(C("#0B0F0D"), 1));
            }
            else
            {
                b.GradientStops.Add(new GradientStop(C("#E9ECEA"), 0));
                b.GradientStops.Add(new GradientStop(C("#DEE5E2"), 0.45));
                b.GradientStops.Add(new GradientStop(C("#D3E2DB"), 1));
            }
            b.Freeze();
            return b;
        }

        /// <summary>背景上的三团柔光。</summary>
        public static RadialGradientBrush Glow(int index)
        {
            Point center;
            Color tint;
            double rx;
            double ry;

            if (Dark)
            {
                if (index == 0) { center = new Point(0.12, 0.06); tint = Color.FromArgb(140, 52, 74, 62); rx = 0.62; ry = 0.65; }
                else if (index == 1) { center = new Point(0.94, 0.94); tint = Color.FromArgb(150, 40, 60, 50); rx = 0.55; ry = 0.7; }
                else { center = new Point(0.80, 0.14); tint = Color.FromArgb(100, 58, 78, 68); rx = 0.5; ry = 0.55; }
            }
            else
            {
                if (index == 0) { center = new Point(0.10, 0.06); tint = Color.FromArgb(242, 213, 232, 223); rx = 0.62; ry = 0.62; }
                else if (index == 1) { center = new Point(0.96, 0.96); tint = Color.FromArgb(216, 188, 220, 209); rx = 0.55; ry = 0.7; }
                else { center = new Point(0.82, 0.12); tint = Color.FromArgb(190, 232, 241, 237); rx = 0.5; ry = 0.55; }
            }

            var b = new RadialGradientBrush
            {
                Center = center,
                GradientOrigin = center,
                RadiusX = rx,
                RadiusY = ry
            };
            b.GradientStops.Add(new GradientStop(tint, 0));
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0, tint.R, tint.G, tint.B), 1));
            b.Freeze();
            return b;
        }
    }
}
