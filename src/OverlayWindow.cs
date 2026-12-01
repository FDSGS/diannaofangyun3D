using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace CalmSight
{
    /// <summary>
    /// 覆盖在游戏之上的透明窗口：点击穿透、置顶、不抢焦点。
    /// 只负责画视觉辅助，不拦截任何输入。
    /// </summary>
    internal class OverlayWindow : Window
    {
        private Settings s;

        private Rectangle vignette;
        private Rectangle sideL;
        private Rectangle sideR;
        private Rectangle warm;
        private Rectangle horizon;
        private Grid cross;
        private ScaleTransform crossScale;
        private Ellipse crossDot;
        private Grid crossPlus;
        private Ellipse ring;
        private ScaleTransform ringScale;
        private Border reminder;

        private DispatcherTimer clock;
        private DispatcherTimer topmost;
        private DispatcherTimer reminderOff;
        private double breakSeconds;
        private bool reminderVisible;

        public OverlayWindow(Settings settings)
        {
            s = settings;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Focusable = false;
            SnapsToDevicePixels = true;

            Left = 0;
            Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;

            Build();

            clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            clock.Tick += OnClock;
            clock.Start();

            topmost = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            topmost.Tick += delegate { ReassertTopmost(); };
            topmost.Start();

            reminderOff = new DispatcherTimer { Interval = TimeSpan.FromSeconds(11) };
            reminderOff.Tick += delegate { HideReminder(); };
        }

        private void Build()
        {
            var root = new Grid { Background = Brushes.Transparent, IsHitTestVisible = false };

            // 暗角：中心透明，四周压暗
            var radial = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.5, 0.5),
                Center = new Point(0.5, 0.5),
                RadiusX = 0.78,
                RadiusY = 0.98
            };
            radial.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.0));
            radial.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.38));
            radial.GradientStops.Add(new GradientStop(Color.FromArgb(255, 8, 10, 12), 1.0));
            vignette = new Rectangle { Fill = radial };
            root.Children.Add(vignette);

            // 左右两侧收窄（赛车 / 高速场景）
            var sideBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0)
            };
            sideBrush.GradientStops.Add(new GradientStop(Color.FromArgb(255, 8, 10, 12), 0));
            sideBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 8, 10, 12), 1));

            sideL = new Rectangle
            {
                Fill = sideBrush,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            var sideBrushR = sideBrush.Clone();
            sideBrushR.StartPoint = new Point(1, 0);
            sideBrushR.EndPoint = new Point(0, 0);
            sideR = new Rectangle
            {
                Fill = sideBrushR,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            root.Children.Add(sideL);
            root.Children.Add(sideR);

            // 暖色柔化
            warm = new Rectangle { Fill = Ui.B(T.C("#FFB07A")) };
            root.Children.Add(warm);

            // 水平参考线
            var hb = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            hb.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0));
            hb.GradientStops.Add(new GradientStop(Color.FromArgb(255, 255, 255, 255), 0.22));
            hb.GradientStops.Add(new GradientStop(Color.FromArgb(255, 255, 255, 255), 0.78));
            hb.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1));
            horizon = new Rectangle
            {
                Height = 2,
                Fill = hb,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            root.Children.Add(horizon);

            // 准星
            cross = new Grid { Width = 72, Height = 72, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            crossScale = new ScaleTransform(1, 1);
            cross.RenderTransformOrigin = new Point(0.5, 0.5);
            cross.RenderTransform = crossScale;

            var dot = new Ellipse
            {
                Width = 5,
                Height = 5,
                Fill = Ui.Bo(Colors.White, 0.95),
                Stroke = Ui.Bo(Colors.Black, 0.55),
                StrokeThickness = 1,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var plus = new Grid();
            plus.Children.Add(new Rectangle
            {
                Width = 1.6,
                Height = 18,
                Fill = Ui.Bo(Colors.White, 0.85),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            plus.Children.Add(new Rectangle
            {
                Width = 18,
                Height = 1.6,
                Fill = Ui.Bo(Colors.White, 0.85),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            crossDot = dot;
            crossPlus = plus;
            cross.Children.Add(dot);
            cross.Children.Add(plus);
            root.Children.Add(cross);

            // 呼吸引导环
            ringScale = new ScaleTransform(1, 1);
            ring = new Ellipse
            {
                Width = 104,
                Height = 104,
                Stroke = Ui.Bo(Colors.White, 0.9),
                StrokeThickness = 2,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 96, 96),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = ringScale,
                Opacity = 0
            };
            root.Children.Add(ring);

            // 休息提醒
            var card = new StackPanel();
            var t1 = Ui.T("该休息一下了", 15, Colors.White, FontWeights.SemiBold);
            var t2 = Ui.T("看向 6 米外，保持 20 秒，让眼睛放松", 12, Color.FromRgb(214, 214, 210));
            t2.Margin = new Thickness(0, 4, 0, 0);
            card.Children.Add(t1);
            card.Children.Add(t2);

            reminder = new Border
            {
                Background = Ui.Bo(Color.FromRgb(22, 24, 27), 0.88),
                BorderBrush = Ui.Bo(Colors.White, 0.12),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(22, 16, 22, 16),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 64, 0, 0),
                Child = card,
                Opacity = 0,
                Visibility = Visibility.Collapsed
            };
            root.Children.Add(reminder);

            Content = root;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            MakeClickThrough();
            ReassertTopmost();
        }

        private void MakeClickThrough()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
            ex |= Native.WS_EX_TRANSPARENT | Native.WS_EX_LAYERED | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW;
            Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE, ex);
        }

        private void ReassertTopmost()
        {
            if (!IsVisible) return;
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        public void Apply(Settings settings)
        {
            s = settings;

            vignette.Opacity = settings.Vignette * 0.92;

            double w = ActualWidth > 1 ? ActualWidth : Width;
            double sideWidth = w * (0.08 + 0.24 * settings.SideMask);
            sideL.Width = sideWidth;
            sideR.Width = sideWidth;
            sideL.Opacity = settings.SideMask * 0.92;
            sideR.Opacity = settings.SideMask * 0.92;

            warm.Opacity = settings.WarmFilter ? settings.WarmStrength * 0.22 : 0;

            horizon.Visibility = settings.Horizon ? Visibility.Visible : Visibility.Collapsed;
            horizon.Opacity = settings.HorizonOpacity;
            double h = ActualHeight > 1 ? ActualHeight : Height;
            horizon.Margin = new Thickness(0, h * settings.HorizonPos, 0, 0);

            cross.Visibility = settings.Crosshair ? Visibility.Visible : Visibility.Collapsed;
            cross.Opacity = settings.CrosshairOpacity;
            double scale = 0.55 + settings.CrosshairSize * 1.15;
            crossScale.ScaleX = scale;
            crossScale.ScaleY = scale;
            crossDot.Visibility = settings.CrosshairStyle == "dot" ? Visibility.Visible : Visibility.Collapsed;
            crossPlus.Visibility = settings.CrosshairStyle == "plus" ? Visibility.Visible : Visibility.Collapsed;

            UpdateBreathing();
            if (!settings.BreakReminder) HideReminder();
        }

        private void UpdateBreathing()
        {
            ringScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            ringScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            ring.BeginAnimation(OpacityProperty, null);

            if (!s.Breathing)
            {
                ring.Visibility = Visibility.Collapsed;
                return;
            }

            ring.Visibility = Visibility.Visible;
            double half = 60.0 / Math.Max(3, s.BreathRate) / 2.0;

            var grow = new DoubleAnimation(0.78, 1.18, TimeSpan.FromSeconds(half));
            grow.AutoReverse = true;
            grow.RepeatBehavior = RepeatBehavior.Forever;
            grow.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
            ringScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            ringScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);

            var fade = new DoubleAnimation(0.16, 0.42, TimeSpan.FromSeconds(half));
            fade.AutoReverse = true;
            fade.RepeatBehavior = RepeatBehavior.Forever;
            fade.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
            ring.BeginAnimation(OpacityProperty, fade);
        }

        private void OnClock(object sender, EventArgs e)
        {
            if (!IsVisible || reminderVisible) return;
            if (!s.BreakReminder)
            {
                breakSeconds = 0;
                return;
            }
            breakSeconds += 1;
            if (breakSeconds >= Math.Max(1, s.BreakMinutes) * 60)
            {
                breakSeconds = 0;
                ShowReminder();
            }
        }

        private void ShowReminder()
        {
            reminderVisible = true;
            reminder.Visibility = Visibility.Visible;
            var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320));
            anim.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            reminder.BeginAnimation(OpacityProperty, anim);
            reminderOff.Start();
        }

        private void HideReminder()
        {
            reminderOff.Stop();
            reminderVisible = false;
            var anim = new DoubleAnimation(reminder.Opacity, 0, TimeSpan.FromMilliseconds(260));
            anim.Completed += delegate
            {
                if (!reminderVisible) reminder.Visibility = Visibility.Collapsed;
            };
            reminder.BeginAnimation(OpacityProperty, anim);
        }
    }
}
