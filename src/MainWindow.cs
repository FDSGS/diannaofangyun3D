using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace CalmSight
{
    internal class MainWindow : Window
    {
        private Settings s;
        private OverlayWindow overlay;
        private DispatcherTimer watch;
        private DispatcherTimer saveDebounce;
        private DateTime previewUntil = DateTime.MinValue;
        private TextBlock statePill;
        private Grid host;

        private string tab = "tune";
        private string genre = "fps";
        private readonly List<string> symptoms = new List<string>();

        private ImageSource iconLight;
        private ImageSource iconDark;

        public MainWindow()
        {
            s = Settings.Load();
            T.Load(s.Dark);
            if (Array.IndexOf(Advice.GenreKeys, s.Preset) >= 0) genre = s.Preset;

            Title = "静视 · 3D 防晕辅助";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Width = 1080;
            Height = 740;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = Ui.Font;
            UseLayoutRounding = true;

            iconLight = LoadIcon(false);
            iconDark = LoadIcon(true);

            BuildUi();

            overlay = new OverlayWindow(s);
            overlay.Apply(s);

            if (!s.SeenGuide) previewUntil = DateTime.Now.AddSeconds(6);

            watch = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            watch.Tick += delegate { SyncOverlayVisibility(); };
            watch.Start();

            var updateTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            updateTimer.Tick += delegate
            {
                updateTimer.Stop();
                Updater.Check(delegate (UpdateInfo info)
                {
                    if (info == null || !info.Newer) return;
                    Dispatcher.BeginInvoke(new Action(delegate { ShowUpdate(info); }));
                });
            };
            updateTimer.Start();

            saveDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
            saveDebounce.Tick += delegate
            {
                saveDebounce.Stop();
                s.Save();
            };

            Closing += delegate
            {
                s.Save();
                try { overlay.Close(); }
                catch { }
            };

            SyncOverlayVisibility();
        }

        // ---------------- 图标 ----------------

        private static string AssetsDir
        {
            get
            {
                string home = Environment.GetEnvironmentVariable("CALMSIGHT_HOME");
                if (string.IsNullOrEmpty(home)) home = AppDomain.CurrentDomain.BaseDirectory;
                return System.IO.Path.Combine(home, "assets");
            }
        }

        private static ImageSource LoadIcon(bool dark)
        {
            try
            {
                string path = System.IO.Path.Combine(AssetsDir, dark ? "icon-dark.ico" : "icon-light.ico");
                var dec = new IconBitmapDecoder(new Uri(path), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                BitmapFrame best = null;
                for (int i = 0; i < dec.Frames.Count; i++)
                {
                    BitmapFrame f = dec.Frames[i];
                    if (f.PixelWidth >= 64 && (best == null || f.PixelWidth < best.PixelWidth)) best = f;
                }
                if (best == null)
                {
                    for (int i = 0; i < dec.Frames.Count; i++)
                    {
                        BitmapFrame f = dec.Frames[i];
                        if (best == null || f.PixelWidth > best.PixelWidth) best = f;
                    }
                }
                return best;
            }
            catch
            {
                return null;
            }
        }

        private ImageSource CurrentIcon
        {
            get { return T.Dark ? iconDark : iconLight; }
        }

        // ---------------- 热键 ----------------

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var helper = new WindowInteropHelper(this);
            IntPtr hwnd = helper.Handle;
            HwndSource source = HwndSource.FromHwnd(hwnd);
            if (source != null) source.AddHook(WndProc);

            Native.RegisterHotKey(hwnd, 1, Native.MOD_CONTROL | Native.MOD_ALT, 0x4D);
            Native.RegisterHotKey(hwnd, 2, Native.MOD_CONTROL | Native.MOD_ALT, 0x53);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Native.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == 1)
                {
                    s.OverlayOn = !s.OverlayOn;
                    BuildUi();
                    ApplyLive();
                    handled = true;
                }
                else if (id == 2)
                {
                    Show();
                    if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
                    Activate();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        // ---------------- 覆盖层显隐 ----------------

        private void SyncOverlayVisibility()
        {
            if (overlay == null) return;

            if (DateTime.Now < previewUntil) EnsureVisible(true);
            else if (!s.OverlayOn) EnsureVisible(false);
            else EnsureVisible(!s.AutoFullscreen || Native.IsFullscreenForeground());

            UpdatePill();
        }

        private void UpdatePill()
        {
            if (statePill == null) return;
            if (!s.OverlayOn) statePill.Text = "遮罩已关闭";
            else if (DateTime.Now < previewUntil) statePill.Text = "预览中 · 桌面上也能看到";
            else if (overlay != null && overlay.IsVisible) statePill.Text = "遮罩显示中";
            else if (s.AutoFullscreen) statePill.Text = "待机中 · 只在全屏游戏上出现";
            else statePill.Text = "遮罩显示中";
        }

        private void EnsureVisible(bool show)
        {
            if (show)
            {
                if (!overlay.IsVisible) overlay.Show();
            }
            else
            {
                if (overlay.IsVisible) overlay.Hide();
            }
        }

        private void ApplyLive()
        {
            if (overlay != null) overlay.Apply(s);
            SyncOverlayVisibility();
            ScheduleSave();
        }

        private void ScheduleSave()
        {
            if (saveDebounce == null) return;
            saveDebounce.Stop();
            saveDebounce.Start();
        }

        // ---------------- 界面骨架 ----------------

        private void BuildUi()
        {
            Icon = CurrentIcon;

            var shell = new Border
            {
                CornerRadius = new CornerRadius(20),
                Background = T.BaseBrush(),
                BorderBrush = Ui.Bo(Colors.White, T.Dark ? 0.10 : 0.55),
                BorderThickness = new Thickness(1)
            };
            shell.SizeChanged += delegate
            {
                shell.Clip = new RectangleGeometry(new Rect(0, 0, shell.ActualWidth, shell.ActualHeight), 20, 20);
            };

            var layers = new Grid();
            for (int i = 0; i < 3; i++)
            {
                layers.Children.Add(new Rectangle { Fill = T.Glow(i), IsHitTestVisible = false });
            }

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(42) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            FrameworkElement titleBar = BuildTitleBar();
            root.Children.Add(titleBar);

            var body = new Grid();
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            FrameworkElement header = BuildHeader();
            body.Children.Add(header);

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(30, 4, 22, 24)
            };
            scroll.Content = tab == "tune" ? BuildTuneView() : BuildAdviceView();
            Grid.SetRow(scroll, 1);
            body.Children.Add(scroll);

            Grid.SetRow(body, 1);
            root.Children.Add(body);

            layers.Children.Add(root);
            shell.Child = layers;

            host = new Grid();
            host.Children.Add(shell);
            Content = host;
        }

        private FrameworkElement BuildTitleBar()
        {
            var bar = new Grid { Background = Brushes.Transparent, Height = 42 };
            bar.MouseLeftButtonDown += delegate
            {
                try { DragMove(); }
                catch { }
            };

            var left = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(22, 0, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            if (CurrentIcon != null)
            {
                var img = new Image
                {
                    Source = CurrentIcon,
                    Width = 15,
                    Height = 15,
                    Margin = new Thickness(0, 0, 7, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                left.Children.Add(img);
            }
            left.Children.Add(Ui.T("静视", 11.5, T.TitlebarFg, FontWeights.Medium));
            var sep = Ui.T("CalmSight", 10.5, T.TextFaint);
            sep.Margin = new Thickness(8, 1, 0, 0);
            left.Children.Add(sep);
            bar.Children.Add(left);

            var btns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            btns.Children.Add(WindowButton("—", delegate { WindowState = WindowState.Minimized; }, false));
            btns.Children.Add(WindowButton("✕", delegate { Close(); }, true));
            bar.Children.Add(btns);

            return bar;
        }

        private Border WindowButton(string glyph, Action action, bool isClose)
        {
            var b = new Border
            {
                Width = 34,
                Height = 26,
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Margin = new Thickness(4, 0, 0, 0)
            };
            var t = new TextBlock
            {
                Text = glyph,
                FontSize = 11,
                Foreground = Ui.B(T.TitlebarFg),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            b.Child = t;
            b.MouseEnter += delegate
            {
                b.Background = Ui.B(T.Chip);
                if (isClose) b.Background = Ui.B(T.C("#C7564F"));
            };
            b.MouseLeave += delegate
            {
                b.Background = Brushes.Transparent;
                t.Foreground = Ui.B(T.TitlebarFg);
            };
            b.MouseLeftButtonDown += delegate (object o, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate (object o, MouseButtonEventArgs e)
            {
                e.Handled = true;
                action();
            };
            return b;
        }

        private FrameworkElement BuildHeader()
        {
            var head = new Grid { Margin = new Thickness(30, 2, 30, 8) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var h1 = Ui.T("静视", 26, T.Text, FontWeights.Light);
            titleCol.Children.Add(h1);
            var sub = Ui.T("3D 防晕辅助 · 让画面安静下来", 12, T.TextSoft);
            sub.Margin = new Thickness(2, 4, 0, 0);
            titleCol.Children.Add(sub);
            head.Children.Add(titleCol);

            var tools = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            var viewSeg = Segmented(new string[] { "调节", "建议" }, tab == "tune" ? 0 : 1, delegate (int i)
            {
                tab = i == 0 ? "tune" : "advice";
                BuildUi();
            });
            viewSeg.Margin = new Thickness(0, 0, 10, 0);
            tools.Children.Add(viewSeg);

            var themeSeg = Segmented(new string[] { "日间", "暗夜" }, T.Dark ? 1 : 0, delegate (int i)
            {
                s.Dark = i == 1;
                T.Load(s.Dark);
                BuildUi();
                ScheduleSave();
            });
            themeSeg.Margin = new Thickness(0, 0, 10, 0);
            tools.Children.Add(themeSeg);

            var about = new SoftButton("关于", BtnKind.Ghost);
            about.Margin = new Thickness(0, 0, 6, 0);
            about.Clicked += delegate { ShowAbout(); };
            tools.Children.Add(about);

            var reset = new SoftButton("恢复默认", BtnKind.Ghost);
            reset.Margin = new Thickness(0, 0, 10, 0);
            reset.Clicked += delegate
            {
                ShowConfirm("恢复默认设置？",
                    "所有调节项会回到初始状态：遮罩 45%、准星圆点、参考线关闭、滤镜关闭、呼吸与休息提醒恢复默认。主题保持不变，此操作不可撤销。",
                    "确认恢复",
                    delegate
                    {
                        ResetDefaults();
                        ShowToast("已恢复默认设置");
                    });
            };
            tools.Children.Add(reset);

            var preview = new SoftButton("预览 5 秒", BtnKind.Primary);
            preview.Clicked += delegate
            {
                previewUntil = DateTime.Now.AddSeconds(5);
                overlay.Apply(s);
                SyncOverlayVisibility();
            };
            tools.Children.Add(preview);

            Grid.SetColumn(tools, 1);
            head.Children.Add(tools);

            return head;
        }

        private Border Segmented(string[] labels, int activeIndex, Action<int> onPick)
        {
            var track = new Border
            {
                Background = Ui.B(T.Track),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(3),
                VerticalAlignment = VerticalAlignment.Center
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                var b = new SoftButton(labels[i], BtnKind.Segment);
                b.SetActive(i == activeIndex);
                b.Margin = new Thickness(i == 0 ? 0 : 2, 0, 0, 0);
                b.Clicked += delegate { onPick(idx); };
                row.Children.Add(b);
            }
            track.Child = row;
            return track;
        }

        // ---------------- 调节页 ----------------

        private FrameworkElement BuildTuneView()
        {
            var sp = new StackPanel();

            if (!s.SeenGuide) sp.Children.Add(GuideCard());
            sp.Children.Add(PresetPanel());

            var cols = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var left = new StackPanel { Margin = new Thickness(0, 0, 7, 0) };
            var right = new StackPanel { Margin = new Thickness(7, 0, 0, 0) };

            left.Children.Add(Card("边缘遮罩", "收窄周边视觉，减少画面流动带来的晕动感。",
                SliderField("暗角强度", s.Vignette,
                    delegate (double v) { return Math.Round(v * 100) + "%"; },
                    delegate (double v) { s.Vignette = v; },
                    "四周压暗的深浅，建议 35%–60%。"),
                SliderField("两侧收窄", s.SideMask,
                    delegate (double v) { return Math.Round(v * 100) + "%"; },
                    delegate (double v) { s.SideMask = v; },
                    "加强左右边缘遮挡，赛车与高速移动时更明显。")));

            left.Children.Add(Card("注视锚点", "固定一个视觉落点，转身时眼睛不容易失去参照。",
                ToggleRow("显示准星", "屏幕中心的小圆点或十字。", s.Crosshair,
                    delegate (bool v) { s.Crosshair = v; }),
                Chips("准星样式", new string[] { "圆点", "十字" }, new string[] { "dot", "plus" }, s.CrosshairStyle,
                    delegate (string v) { s.CrosshairStyle = v; }),
                SliderField("准星大小", s.CrosshairSize,
                    delegate (double v) { return Math.Round(v * 100) + "%"; },
                    delegate (double v) { s.CrosshairSize = v; }, null),
                SliderField("准星不透明度", s.CrosshairOpacity,
                    delegate (double v) { return Math.Round(v * 100) + "%"; },
                    delegate (double v) { s.CrosshairOpacity = v; }, null)));

            left.Children.Add(Card("水平参考线", "在画面中给出一条静止的水平参照，降低速度感。",
                ToggleRow("显示参考线", "赛车与开放世界跑图时尤其有用。", s.Horizon,
                    delegate (bool v) { s.Horizon = v; }),
                SliderField("参考线位置", (s.HorizonPos - 0.2) / 0.6,
                    delegate (double v) { return Math.Round((0.2 + v * 0.6) * 100) + "%"; },
                    delegate (double v) { s.HorizonPos = 0.2 + v * 0.6; },
                    "按屏幕高度百分比定位，默认略低于画面中线。"),
                SliderField("参考线不透明度", s.HorizonOpacity,
                    delegate (double v) { return Math.Round(v * 100) + "%"; },
                    delegate (double v) { s.HorizonOpacity = v; }, null)));

            right.Children.Add(Card("画面柔化", "降低蓝光与强对比，减轻眼睛酸胀。",
                ToggleRow("暖色滤镜", "在画面上叠加极淡的暖色。", s.WarmFilter,
                    delegate (bool v) { s.WarmFilter = v; }),
                SliderField("柔化强度", s.WarmStrength,
                    delegate (double v) { return Math.Round(v * 100) + "%"; },
                    delegate (double v) { s.WarmStrength = v; },
                    "建议 15%–30%，过高会影响颜色判断。")));

            right.Children.Add(Card("呼吸引导", "右下角圆环按节奏缩放，跟着呼吸能缓解恶心。",
                ToggleRow("开启呼吸引导", "适合已经有点晕、需要稳住状态的时候。", s.Breathing,
                    delegate (bool v) { s.Breathing = v; }),
                Chips("呼吸频率", new string[] { "4 次/分", "5 次/分", "6 次/分" }, new string[] { "4", "5", "6" },
                    s.BreathRate.ToString(),
                    delegate (string v) { s.BreathRate = int.Parse(v); })));

            right.Children.Add(Card("休息提醒", "到时间在屏幕上方提示休息，避免长时间盯住画面。",
                ToggleRow("定时休息提醒", "每次提示约 10 秒，不打断操作。", s.BreakReminder,
                    delegate (bool v) { s.BreakReminder = v; }),
                Chips("提醒间隔", new string[] { "10 分钟", "15 分钟", "20 分钟", "30 分钟" },
                    new string[] { "10", "15", "20", "30" }, s.BreakMinutes.ToString(),
                    delegate (string v) { s.BreakMinutes = int.Parse(v); })));

            right.Children.Add(Card("显示与快捷键", null,
                ToggleRow("仅全屏时显示", "切到桌面或其他窗口时自动隐藏遮罩。", s.AutoFullscreen,
                    delegate (bool v) { s.AutoFullscreen = v; }),
                InfoBlock(new string[]
                {
                    "Ctrl + Alt + M    显示 / 隐藏遮罩",
                    "Ctrl + Alt + S    打开设置窗口",
                    "游戏请用「无边框窗口 / 窗口化全屏」，独占全屏会盖住遮罩。"
                })));

            Grid.SetColumn(right, 1);
            cols.Children.Add(left);
            cols.Children.Add(right);
            sp.Children.Add(cols);

            return sp;
        }

        private FrameworkElement PresetPanel()
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel();
            var label = Ui.T("场景预设", 10.5, T.TextFaint, FontWeights.Medium);
            left.Children.Add(label);

            var chips = new WrapPanel { Margin = new Thickness(0, 9, 0, 0) };
            string[] keys = new string[] { "fps", "racing", "world" };
            string[] names = new string[] { "第一人称射击", "赛车竞速", "开放世界" };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var b = new SoftButton(names[i], BtnKind.Chip);
                b.SetActive(s.OverlayOn && s.Preset == key);
                b.Margin = new Thickness(0, 0, 8, 0);
                b.Clicked += delegate { ApplyPreset(key); };
                chips.Children.Add(b);
            }
            left.Children.Add(chips);

            var status = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 12, 0, 0) };
            status.Children.Add(new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = Ui.B(s.OverlayOn ? T.Accent : T.TextFaint),
                VerticalAlignment = VerticalAlignment.Center
            });
            statePill = Ui.T("", 10.5, T.TextFaint);
            statePill.Margin = new Thickness(7, 0, 0, 0);
            status.Children.Add(statePill);
            left.Children.Add(status);
            UpdatePill();

            grid.Children.Add(left);

            var right = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(16, 0, 0, 0)
            };
            var masterLabel = Ui.T("遮罩", 11.5, T.TextSoft);
            masterLabel.Margin = new Thickness(0, 0, 10, 0);
            right.Children.Add(masterLabel);

            var master = new SoftToggle(s.OverlayOn);
            master.Changed += delegate (bool v)
            {
                s.OverlayOn = v;
                BuildUi();
                ApplyLive();
            };
            right.Children.Add(master);

            Grid.SetColumn(right, 1);
            grid.Children.Add(right);

            return new Border
            {
                Background = Ui.B(T.Panel),
                BorderBrush = Ui.B(T.PanelBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(22),
                Padding = new Thickness(20, 16, 20, 16),
                Child = grid
            };
        }

        private FrameworkElement GuideCard()
        {
            var sp = new StackPanel();
            sp.Children.Add(Ui.T("第一次使用：三步上手", 13, T.Text, FontWeights.Medium));

            var intro = Ui.T("这个窗口只负责设置。遮罩是盖在游戏画面上的另一层，桌面上默认看不到任何变化，这是正常的。", 11.5, T.TextSoft);
            intro.Margin = new Thickness(0, 6, 0, 0);
            sp.Children.Add(intro);

            sp.Children.Add(GuideStep("1", "把游戏打开，画面设置里选「无边框窗口」或「窗口化全屏」。"));
            sp.Children.Add(GuideStep("2", "切到游戏窗口，遮罩会自动出现：四周变暗、中心一个准星圆点。"));
            sp.Children.Add(GuideStep("3", "Ctrl + Alt + M 随时开关遮罩，Ctrl + Alt + S 唤回这个窗口。"));

            var note = Ui.T("注意：刚启动时桌面上出现的那 6 秒就是遮罩效果。想再看一遍，点右上角「预览 5 秒」。", 10.5, T.TextFaint);
            note.Margin = new Thickness(0, 10, 0, 0);
            sp.Children.Add(note);

            var ok = new SoftButton("知道了，开始设置", BtnKind.Primary);
            ok.HorizontalAlignment = HorizontalAlignment.Left;
            ok.Margin = new Thickness(0, 14, 0, 0);
            ok.Clicked += delegate
            {
                s.SeenGuide = true;
                s.Save();
                BuildUi();
            };
            sp.Children.Add(ok);

            return new Border
            {
                Background = Ui.Bo(T.Accent, T.Dark ? 0.10 : 0.08),
                BorderBrush = Ui.Bo(T.Accent, 0.22),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(20, 18, 20, 18),
                Margin = new Thickness(0, 0, 0, 14),
                Child = sp
            };
        }

        private FrameworkElement GuideStep(string n, string text)
        {
            var g = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var num = Ui.T(n, 11.5, T.Accent, FontWeights.SemiBold);
            num.VerticalAlignment = VerticalAlignment.Top;
            g.Children.Add(num);

            var t = Ui.T(text, 11.5, T.TextSoft);
            t.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            return g;
        }

        // ---------------- 建议页 ----------------

        private FrameworkElement BuildAdviceView()
        {
            var sp = new StackPanel();

            var genreChips = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            for (int i = 0; i < Advice.GenreKeys.Length; i++)
            {
                string key = Advice.GenreKeys[i];
                var b = new SoftButton(Advice.GenreNames[i], BtnKind.Chip);
                b.SetActive(genre == key);
                b.Margin = new Thickness(0, 0, 8, 0);
                b.Clicked += delegate
                {
                    genre = key;
                    s.Preset = key;
                    BuildUi();
                    ScheduleSave();
                };
                genreChips.Children.Add(b);
            }
            sp.Children.Add(Card("先选游戏类型", "不同类型的画面，让人晕的原因并不一样。", genreChips));

            var symptomChips = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            for (int i = 0; i < Advice.SymptomKeys.Length; i++)
            {
                string key = Advice.SymptomKeys[i];
                var b = new SoftButton(Advice.SymptomNames[i], BtnKind.Chip);
                b.SetActive(symptoms.Contains(key));
                b.Margin = new Thickness(0, 0, 8, 0);
                b.Clicked += delegate
                {
                    if (symptoms.Contains(key)) symptoms.Remove(key);
                    else symptoms.Add(key);
                    BuildUi();
                };
                symptomChips.Children.Add(b);
            }
            sp.Children.Add(Card("再勾选你的不适", "可以多选，建议会按类型叠加。", symptomChips));

            var list = new StackPanel();
            List<AdviceItem> items = Advice.Get(genre, symptoms);
            string lastGroup = null;
            for (int i = 0; i < items.Count; i++)
            {
                AdviceItem item = items[i];
                if (item.Group != lastGroup)
                {
                    lastGroup = item.Group;
                    var g = Ui.T(item.Group, 10.5, T.TextFaint, FontWeights.Medium);
                    g.Margin = new Thickness(0, i == 0 ? 2 : 14, 0, 0);
                    list.Children.Add(g);
                }
                list.Children.Add(Bullet(item.Text));
            }
            sp.Children.Add(Card("建议清单", "按顺序逐条调整，通常前几条就有效果。", list));

            var apply = new SoftButton("应用「" + Advice.GenreName(genre) + "」预设", BtnKind.Primary);
            apply.HorizontalAlignment = HorizontalAlignment.Left;
            apply.Margin = new Thickness(0, 2, 0, 6);
            apply.Clicked += delegate { ApplyPreset(genre); };
            sp.Children.Add(apply);

            return sp;
        }

        // ---------------- 通用组件 ----------------

        private Border Card(string title, string desc, params UIElement[] items)
        {
            var sp = new StackPanel();
            sp.Children.Add(Ui.T(title, 13, T.Text, FontWeights.Medium));

            if (desc != null && desc.Length > 0)
            {
                var d = Ui.T(desc, 11.5, T.TextSoft);
                d.Margin = new Thickness(0, 5, 0, 0);
                sp.Children.Add(d);
            }
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) sp.Children.Add(items[i]);
            }

            return new Border
            {
                Background = Ui.B(T.Card),
                BorderBrush = Ui.B(T.CardBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(18, 16, 18, 17),
                Margin = new Thickness(0, 0, 0, 14),
                Child = sp
            };
        }

        private FrameworkElement ToggleRow(string label, string hint, bool value, Action<bool> set)
        {
            var g = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var text = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
            text.Children.Add(Ui.T(label, 12, T.Text));
            if (hint != null && hint.Length > 0)
            {
                var h = Ui.T(hint, 10.5, T.TextFaint);
                h.Margin = new Thickness(0, 3, 0, 0);
                text.Children.Add(h);
            }
            g.Children.Add(text);

            var toggle = new SoftToggle(value);
            toggle.Changed += delegate (bool v)
            {
                set(v);
                ApplyLive();
            };
            Grid.SetColumn(toggle, 1);
            g.Children.Add(toggle);
            return g;
        }

        private FrameworkElement SliderField(string label, double value, Func<double, string> fmt, Action<double> set, string hint)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };

            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.Children.Add(Ui.T(label, 11.5, T.TextSoft));

            TextBlock valueText = Ui.T(fmt(value), 10.5, T.TextFaint);
            valueText.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(valueText, 1);
            head.Children.Add(valueText);
            sp.Children.Add(head);

            var slider = new SoftSlider { Value = value, Margin = new Thickness(0, 4, 0, 0) };
            slider.ValueChanged += delegate (double v)
            {
                valueText.Text = fmt(v);
                set(v);
                ApplyLive();
            };
            sp.Children.Add(slider);

            if (hint != null && hint.Length > 0) sp.Children.Add(Ui.Hint(hint));
            return sp;
        }

        private FrameworkElement Chips(string label, string[] names, string[] keys, string current, Action<string> set)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            sp.Children.Add(Ui.T(label, 11.5, T.TextSoft));

            var wrap = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            for (int i = 0; i < names.Length; i++)
            {
                string key = keys[i];
                var b = new SoftButton(names[i], BtnKind.Chip);
                b.SetActive(key == current);
                b.Margin = new Thickness(0, 0, 8, 8);
                b.Clicked += delegate
                {
                    set(key);
                    ApplyLive();
                    BuildUi();
                };
                wrap.Children.Add(b);
            }
            sp.Children.Add(wrap);
            return sp;
        }

        private FrameworkElement InfoBlock(string[] lines)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            for (int i = 0; i < lines.Length; i++)
            {
                var t = Ui.T(lines[i], 10.5, T.TextFaint);
                t.Margin = new Thickness(0, i == 0 ? 0 : 5, 0, 0);
                sp.Children.Add(t);
            }
            return new Border
            {
                Background = Ui.B(T.Track),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 11, 14, 11),
                Child = sp
            };
        }

        private FrameworkElement Bullet(string text)
        {
            var g = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(13) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            g.Children.Add(new Ellipse
            {
                Width = 4,
                Height = 4,
                Fill = Ui.B(T.Accent),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 6, 0, 0)
            });

            var t = Ui.T(text, 11.5, T.TextSoft);
            t.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            return g;
        }

        // ---------------- 关于 ----------------

        private void ShowAbout()
        {
            if (host == null) return;

            var layer = new Grid { Background = Ui.Bo(Color.FromRgb(8, 12, 10), 0.34) };
            layer.MouseLeftButtonDown += delegate (object o, MouseButtonEventArgs e)
            {
                if (e.OriginalSource == layer) host.Children.Remove(layer);
            };

            var box = new Border
            {
                Width = 430,
                Background = Ui.Bo(T.Dark ? Color.FromRgb(22, 26, 24) : Color.FromRgb(252, 253, 252), 0.98),
                BorderBrush = Ui.B(T.Dark ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(20, 17, 17, 17)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(24, 18, 24, 22),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = Ui.SoftShadow(0.22, 40, 10)
            };

            var sp = new StackPanel();

            var head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.Children.Add(Ui.T("关于", 11, T.TextFaint, FontWeights.Medium));

            var close = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            var closeGlyph = Ui.T("✕", 10, T.TextFaint);
            closeGlyph.HorizontalAlignment = HorizontalAlignment.Center;
            closeGlyph.VerticalAlignment = VerticalAlignment.Center;
            close.Child = closeGlyph;
            close.MouseEnter += delegate { close.Background = Ui.B(T.Chip); };
            close.MouseLeave += delegate { close.Background = Brushes.Transparent; };
            close.MouseLeftButtonUp += delegate { host.Children.Remove(layer); };
            Grid.SetColumn(close, 1);
            head.Children.Add(close);
            sp.Children.Add(head);

            var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 0) };
            if (CurrentIcon != null)
            {
                var img = new Image { Source = CurrentIcon, Width = 44, Height = 44, VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                brand.Children.Add(img);
            }
            var nameCol = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            nameCol.Children.Add(Ui.T("静视", 15, T.Text, FontWeights.Medium));
            var ver = Ui.T("方城县破默网络科技工作室 · v1.0", 11, T.TextFaint);
            ver.Margin = new Thickness(0, 4, 0, 0);
            nameCol.Children.Add(ver);
            brand.Children.Add(nameCol);
            sp.Children.Add(brand);

            sp.Children.Add(Ui.Divider(18, 0));

            sp.Children.Add(AboutRow("作者", "李德胜", null));
            sp.Children.Add(AboutRow("微信", "18625698675", "18625698675"));
            sp.Children.Add(AboutRow("邮箱", "1316737309@qq.com", "1316737309@qq.com"));

            var verRow = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            verRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            verRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            verRow.Children.Add(Ui.T("版本 v" + Updater.Version, 10.5, T.TextFaint));

            var check = new SoftButton("检查更新", BtnKind.Ghost);
            check.Padding = new Thickness(10, 5, 10, 5);
            check.Clicked += delegate
            {
                check.SetText("检查中…");
                Updater.Check(delegate (UpdateInfo info)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        check.SetText("检查更新");
                        if (info == null) ShowToast("无法连接 GitHub，请稍后再试");
                        else if (info.Newer) ShowUpdate(info);
                        else ShowToast("已是最新版本 v" + Updater.Version);
                    }));
                });
            };
            Grid.SetColumn(check, 1);
            verRow.Children.Add(check);
            sp.Children.Add(verRow);

            var note = Ui.T("纯本地运行，不联网、不读取或修改游戏文件。只在屏幕上叠加一层可点击穿透的视觉遮罩。", 10.5, T.TextFaint);
            note.Margin = new Thickness(0, 18, 0, 0);
            sp.Children.Add(note);

            box.Child = sp;
            layer.Children.Add(box);
            host.Children.Add(layer);
        }

        private FrameworkElement AboutRow(string label, string value, string copyValue)
        {
            var g = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            g.Children.Add(Ui.T(label, 10.5, T.TextFaint));

            var v = Ui.T(value, 12.5, T.Text);
            Grid.SetColumn(v, 1);
            g.Children.Add(v);

            if (copyValue != null)
            {
                var copy = new Border
                {
                    Width = 26,
                    Height = 26,
                    CornerRadius = new CornerRadius(8),
                    Background = Ui.B(T.Chip),
                    Cursor = Cursors.Hand,
                    VerticalAlignment = VerticalAlignment.Center
                };
                copy.Child = CopyGlyph();
                copy.MouseEnter += delegate { copy.Background = Ui.B(T.ChipHover); };
                copy.MouseLeave += delegate { copy.Background = Ui.B(T.Chip); };
                copy.MouseLeftButtonUp += delegate
                {
                    try
                    {
                        Clipboard.SetText(copyValue);
                        ShowToast("已复制：" + copyValue);
                    }
                    catch
                    {
                        ShowToast("复制失败，请手动记录");
                    }
                };
                Grid.SetColumn(copy, 2);
                g.Children.Add(copy);
            }

            return g;
        }

        private FrameworkElement CopyGlyph()
        {
            var g = new Grid { Width = 12, Height = 12 };
            g.Children.Add(new Border
            {
                Width = 7.5,
                Height = 8.5,
                CornerRadius = new CornerRadius(2),
                BorderBrush = Ui.B(T.TextSoft),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            });
            g.Children.Add(new Border
            {
                Width = 7.5,
                Height = 8.5,
                CornerRadius = new CornerRadius(2),
                BorderBrush = Ui.B(T.TextSoft),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom
            });
            return g;
        }

        // ---------------- 弹窗与提示 ----------------

        private void ShowConfirm(string title, string message, string okText, Action onOk)
        {
            ShowDialog(title, message, "取消", okText, onOk);
        }

        private void ShowUpdate(UpdateInfo info)
        {
            ShowDialog("发现新版本 v" + info.Version,
                "当前版本 v" + Updater.Version + "，最新版本 v" + info.Version + "。\n\n建议更新到新版本，获得更顺畅的防晕体验。",
                "稍后",
                "前往下载",
                delegate { OpenUrl(info.PageUrl != null ? info.PageUrl : Updater.RepoUrl); });
        }

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
            }
        }

        private void ShowDialog(string title, string message, string cancelText, string okText, Action onOk)
        {
            if (host == null) return;

            var layer = new Grid { Background = Ui.Bo(Color.FromRgb(8, 12, 10), 0.34) };
            layer.MouseLeftButtonDown += delegate (object o, MouseButtonEventArgs e)
            {
                if (e.OriginalSource == layer) host.Children.Remove(layer);
            };

            var card = new Border
            {
                Width = 410,
                Background = Ui.Bo(T.Dark ? Color.FromRgb(22, 26, 24) : Color.FromRgb(252, 253, 252), 0.98),
                BorderBrush = Ui.B(T.Dark ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(20, 17, 17, 17)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(20),
                Padding = new Thickness(24, 22, 24, 20),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = Ui.SoftShadow(0.22, 40, 10)
            };

            var sp = new StackPanel();
            sp.Children.Add(Ui.T(title, 14.5, T.Text, FontWeights.Medium));
            var msg = Ui.T(message, 11.5, T.TextSoft);
            msg.Margin = new Thickness(0, 9, 0, 0);
            sp.Children.Add(msg);

            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };
            var cancel = new SoftButton(cancelText, BtnKind.Ghost);
            cancel.Margin = new Thickness(0, 0, 10, 0);
            cancel.Clicked += delegate { host.Children.Remove(layer); };
            var ok = new SoftButton(okText, BtnKind.Primary);
            ok.Clicked += delegate
            {
                host.Children.Remove(layer);
                if (onOk != null) onOk();
            };
            row.Children.Add(cancel);
            row.Children.Add(ok);
            sp.Children.Add(row);

            card.Child = sp;
            layer.Children.Add(card);
            host.Children.Add(layer);
        }

        private void ShowToast(string text)
        {
            if (host == null) return;
            var toast = new Border
            {
                Background = Ui.Bo(Color.FromRgb(20, 24, 22), 0.92),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(16, 9, 16, 9),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 26),
                Effect = Ui.SoftShadow(0.18, 20, 6),
                Child = Ui.T(text, 11.5, Colors.White)
            };
            host.Children.Add(toast);

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.7) };
            timer.Tick += delegate
            {
                timer.Stop();
                host.Children.Remove(toast);
            };
            timer.Start();
        }

        // ---------------- 预设与重置 ----------------

        private void ApplyPreset(string key)
        {
            s.Preset = key;
            s.OverlayOn = true;
            genre = key;

            if (key == "fps")
            {
                s.Vignette = 0.42;
                s.SideMask = 0.20;
                s.Crosshair = true;
                s.CrosshairStyle = "dot";
                s.CrosshairSize = 0.55;
                s.CrosshairOpacity = 0.75;
                s.Horizon = false;
                s.WarmFilter = false;
                s.Breathing = false;
                s.BreakReminder = true;
            }
            else if (key == "racing")
            {
                s.Vignette = 0.34;
                s.SideMask = 0.60;
                s.Crosshair = false;
                s.Horizon = true;
                s.HorizonPos = 0.56;
                s.HorizonOpacity = 0.34;
                s.WarmFilter = false;
                s.Breathing = false;
                s.BreakReminder = true;
            }
            else
            {
                s.Vignette = 0.50;
                s.SideMask = 0.30;
                s.Crosshair = true;
                s.CrosshairStyle = "dot";
                s.CrosshairSize = 0.45;
                s.CrosshairOpacity = 0.60;
                s.Horizon = false;
                s.WarmFilter = false;
                s.Breathing = true;
                s.BreathRate = 5;
                s.BreakReminder = true;
            }

            BuildUi();
            ApplyLive();
            s.Save();
        }

        private void ResetDefaults()
        {
            s.ResetValues();
            genre = s.Preset;
            previewUntil = DateTime.MinValue;
            s.Save();
            BuildUi();
            ApplyLive();
        }
    }
}
