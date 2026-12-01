using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace CalmSight
{
    internal static class Ui
    {
        public static readonly FontFamily Font = new FontFamily("Segoe UI, Microsoft YaHei UI, Microsoft YaHei");

        public static SolidColorBrush B(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static SolidColorBrush Bo(Color c, double alpha)
        {
            var b = new SolidColorBrush(Color.FromArgb((byte)Math.Round(Math.Max(0, Math.Min(1, alpha)) * 255), c.R, c.G, c.B));
            b.Freeze();
            return b;
        }

        public static Color Mix(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }

        public static Color Dark(Color c, double f)
        {
            return Color.FromRgb((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f));
        }

        public static DropShadowEffect SoftShadow(double opacity, double blur, double depth)
        {
            return new DropShadowEffect
            {
                Color = Colors.Black,
                Opacity = opacity,
                BlurRadius = blur,
                ShadowDepth = depth,
                Direction = 270
            };
        }

        public static TextBlock T(string text, double size, Color color)
        {
            return T(text, size, color, FontWeights.Normal);
        }

        public static TextBlock T(string text, double size, Color color, FontWeight weight)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = size,
                FontFamily = Font,
                Foreground = B(color),
                FontWeight = weight,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        public static TextBlock Hint(string text)
        {
            var t = T(text, 10.5, CalmSight.T.TextFaint);
            t.Margin = new Thickness(0, 5, 0, 0);
            return t;
        }

        public static Border Divider(double top, double bottom)
        {
            return new Border
            {
                Height = 1,
                Background = B(CalmSight.T.Line),
                Margin = new Thickness(0, top, 0, bottom)
            };
        }
    }

    internal enum BtnKind
    {
        Primary,
        Ghost,
        Chip,
        Segment
    }

    /// <summary>胶囊按钮：主按钮（黑底）/ 幽灵 / 选项胶囊 / 分段控件。</summary>
    internal class SoftButton : Border
    {
        private readonly TextBlock label;
        private readonly BtnKind kind;
        private readonly TranslateTransform lift;
        private bool hover;
        private bool down;
        private bool active;

        public event Action Clicked;

        public SoftButton(string text, BtnKind kind)
        {
            this.kind = kind;
            Cursor = Cursors.Hand;
            CornerRadius = new CornerRadius(999);
            HorizontalAlignment = HorizontalAlignment.Left;
            VerticalAlignment = VerticalAlignment.Center;
            RenderTransform = lift = new TranslateTransform(0, 0);

            if (kind == BtnKind.Primary) Padding = new Thickness(20, 10, 20, 10);
            else if (kind == BtnKind.Chip) Padding = new Thickness(14, 7, 14, 7);
            else if (kind == BtnKind.Segment) Padding = new Thickness(14, 6, 14, 6);
            else Padding = new Thickness(14, 8, 14, 8);

            label = new TextBlock
            {
                Text = text,
                FontFamily = Ui.Font,
                FontSize = kind == BtnKind.Primary ? 12.5 : 12,
                FontWeight = kind == BtnKind.Primary ? FontWeights.Medium : FontWeights.Normal,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Child = label;

            MouseEnter += delegate
            {
                hover = true;
                Paint();
                if (kind == BtnKind.Primary) Lift(-1.5);
            };
            MouseLeave += delegate
            {
                hover = false;
                down = false;
                Paint();
                if (kind == BtnKind.Primary) Lift(0);
            };
            MouseLeftButtonDown += delegate { down = true; Paint(); };
            MouseLeftButtonUp += delegate
            {
                down = false;
                Paint();
                if (Clicked != null) Clicked();
            };
            Paint();
        }

        public void SetActive(bool value)
        {
            active = value;
            Paint();
        }

        public void SetText(string text)
        {
            label.Text = text;
        }

        private void Lift(double y)
        {
            var anim = new DoubleAnimation(y, TimeSpan.FromMilliseconds(120));
            anim.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            lift.BeginAnimation(TranslateTransform.YProperty, anim);
        }

        private void Paint()
        {
            Color bg;
            Color fg;

            if (kind == BtnKind.Primary)
            {
                bg = hover ? Ui.Mix(T.BtnBg, T.BtnFg, 0.14) : T.BtnBg;
                fg = T.BtnFg;
                Effect = hover ? Ui.SoftShadow(0.16, 14, 4) : Ui.SoftShadow(0.10, 10, 2);
            }
            else if (kind == BtnKind.Segment)
            {
                bg = active ? (T.Dark ? Color.FromArgb(42, 255, 255, 255) : Colors.White) : (hover ? T.Chip : Colors.Transparent);
                fg = active ? T.Text : T.TextSoft;
                Effect = active ? Ui.SoftShadow(0.10, 8, 1) : null;
            }
            else if (kind == BtnKind.Chip)
            {
                bg = active ? T.Accent : (hover ? T.ChipHover : T.Chip);
                fg = active ? Colors.White : T.TextSoft;
            }
            else
            {
                bg = hover ? T.Chip : Colors.Transparent;
                fg = T.TextSoft;
            }

            if (down) bg = Ui.Mix(bg, Colors.Black, 0.08);

            Background = Ui.B(bg);
            label.Foreground = Ui.B(fg);
        }
    }

    /// <summary>iOS 风格开关。</summary>
    internal class SoftToggle : Grid
    {
        private readonly Border track;
        private readonly Border knob;
        private readonly TranslateTransform move;
        private bool on;

        public event Action<bool> Changed;

        public SoftToggle(bool initial)
        {
            Width = 44;
            Height = 26;
            Cursor = Cursors.Hand;
            Background = Brushes.Transparent;
            HorizontalAlignment = HorizontalAlignment.Right;
            VerticalAlignment = VerticalAlignment.Center;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);

            track = new Border
            {
                Width = 44,
                Height = 26,
                CornerRadius = new CornerRadius(13)
            };
            knob = new Border
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(10),
                Background = Ui.B(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(3, 0, 0, 0),
                Effect = Ui.SoftShadow(0.22, 5, 1)
            };
            move = new TranslateTransform(initial ? 18 : 0, 0);
            knob.RenderTransform = move;

            Children.Add(track);
            Children.Add(knob);

            on = initial;
            Paint();
            MouseLeftButtonUp += delegate
            {
                Set(!on);
                if (Changed != null) Changed(on);
            };
        }

        public bool IsOn
        {
            get { return on; }
            set { Set(value); }
        }

        private void Set(bool value)
        {
            if (on == value) return;
            on = value;
            Paint();
            var anim = new DoubleAnimation(on ? 18 : 0, TimeSpan.FromMilliseconds(160));
            anim.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            move.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void Paint()
        {
            track.Background = Ui.B(on ? T.Accent : T.ChipHover);
        }
    }

    /// <summary>细轨道滑块。</summary>
    internal class SoftSlider : Grid
    {
        private const double Knob = 14;

        private readonly Border track;
        private readonly Border fill;
        private readonly Border thumb;
        private double val;
        private bool dragging;

        public event Action<double> ValueChanged;

        public SoftSlider()
        {
            Height = 24;
            Background = Brushes.Transparent;
            Cursor = Cursors.Hand;

            track = new Border
            {
                Height = 4,
                CornerRadius = new CornerRadius(2),
                VerticalAlignment = VerticalAlignment.Center,
                Background = Ui.B(T.Track),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            fill = new Border
            {
                Height = 4,
                CornerRadius = new CornerRadius(2),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = Ui.B(T.Accent)
            };
            thumb = new Border
            {
                Width = Knob,
                Height = Knob,
                CornerRadius = new CornerRadius(Knob / 2),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = Ui.B(Colors.White),
                Effect = Ui.SoftShadow(0.20, 4, 1)
            };

            Children.Add(track);
            Children.Add(fill);
            Children.Add(thumb);
            SizeChanged += delegate { LayoutParts(); };
        }

        public double Value
        {
            get { return val; }
            set
            {
                val = Math.Max(0, Math.Min(1, value));
                LayoutParts();
            }
        }

        private void LayoutParts()
        {
            double w = ActualWidth;
            if (w <= 0) return;
            double usable = Math.Max(1, w - Knob);
            double x = usable * val;
            fill.Width = Knob / 2 + x;
            thumb.Margin = new Thickness(x, 0, 0, 0);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            dragging = true;
            CaptureMouse();
            SetFromX(e.GetPosition(this).X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) SetFromX(e.GetPosition(this).X);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            dragging = false;
            ReleaseMouseCapture();
            e.Handled = true;
        }

        private void SetFromX(double x)
        {
            double w = ActualWidth;
            if (w <= Knob) return;
            double v = (x - Knob / 2) / (w - Knob);
            v = Math.Max(0, Math.Min(1, v));
            if (Math.Abs(v - val) < 0.002) return;
            val = v;
            LayoutParts();
            if (ValueChanged != null) ValueChanged(val);
        }
    }
}
