using System;
using System.Globalization;
using System.IO;

namespace CalmSight
{
    /// <summary>所有可调项，保存在 %APPDATA%\CalmSight\settings.ini。</summary>
    internal class Settings
    {
        public bool OverlayOn = true;
        public string Preset = "fps";
        public bool AutoFullscreen = true;
        public bool Dark;
        public bool SeenGuide;

        // 遮罩
        public double Vignette = 0.45;
        public double SideMask = 0.25;

        // 注视锚点
        public bool Crosshair = true;
        public string CrosshairStyle = "dot";
        public double CrosshairSize = 0.55;
        public double CrosshairOpacity = 0.75;

        public bool Horizon;
        public double HorizonPos = 0.52;
        public double HorizonOpacity = 0.35;

        // 画面柔化
        public bool WarmFilter;
        public double WarmStrength = 0.35;

        // 呼吸引导
        public bool Breathing;
        public int BreathRate = 5;

        // 休息提醒
        public bool BreakReminder = true;
        public int BreakMinutes = 20;

        private static string DirPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CalmSight"); }
        }

        private static string FilePath
        {
            get { return Path.Combine(DirPath, "settings.ini"); }
        }

        /// <summary>把所有调节项恢复为初始值；主题与“已看过引导”保持不变。</summary>
        public void ResetValues()
        {
            var d = new Settings();
            OverlayOn = d.OverlayOn;
            Preset = d.Preset;
            AutoFullscreen = d.AutoFullscreen;
            Vignette = d.Vignette;
            SideMask = d.SideMask;
            Crosshair = d.Crosshair;
            CrosshairStyle = d.CrosshairStyle;
            CrosshairSize = d.CrosshairSize;
            CrosshairOpacity = d.CrosshairOpacity;
            Horizon = d.Horizon;
            HorizonPos = d.HorizonPos;
            HorizonOpacity = d.HorizonOpacity;
            WarmFilter = d.WarmFilter;
            WarmStrength = d.WarmStrength;
            Breathing = d.Breathing;
            BreathRate = d.BreathRate;
            BreakReminder = d.BreakReminder;
            BreakMinutes = d.BreakMinutes;
            SeenGuide = true;
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                string[] lines = File.ReadAllLines(FilePath);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line == null || line.Length == 0 || line[0] == '#') continue;
                    int cut = line.IndexOf('=');
                    if (cut <= 0) continue;
                    string key = line.Substring(0, cut).Trim();
                    string val = line.Substring(cut + 1).Trim();
                    s.Apply(key, val);
                }
            }
            catch
            {
                // 配置损坏时回退到默认值
            }
            return s;
        }

        private void Apply(string key, string val)
        {
            switch (key)
            {
                case "overlay": OverlayOn = Bool(val, OverlayOn); break;
                case "preset": Preset = val; break;
                case "autofullscreen": AutoFullscreen = Bool(val, AutoFullscreen); break;
                case "dark": Dark = Bool(val, Dark); break;
                case "guide": SeenGuide = Bool(val, SeenGuide); break;
                case "vignette": Vignette = Num(val, Vignette); break;
                case "sidemask": SideMask = Num(val, SideMask); break;
                case "crosshair": Crosshair = Bool(val, Crosshair); break;
                case "crosshairstyle": CrosshairStyle = val; break;
                case "crosshairsize": CrosshairSize = Num(val, CrosshairSize); break;
                case "crosshairopacity": CrosshairOpacity = Num(val, CrosshairOpacity); break;
                case "horizon": Horizon = Bool(val, Horizon); break;
                case "horizonpos": HorizonPos = Num(val, HorizonPos); break;
                case "horizonopacity": HorizonOpacity = Num(val, HorizonOpacity); break;
                case "warm": WarmFilter = Bool(val, WarmFilter); break;
                case "warmstrength": WarmStrength = Num(val, WarmStrength); break;
                case "breathing": Breathing = Bool(val, Breathing); break;
                case "breathrate": BreathRate = Int(val, BreathRate); break;
                case "breakreminder": BreakReminder = Bool(val, BreakReminder); break;
                case "breakminutes": BreakMinutes = Int(val, BreakMinutes); break;
            }
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(DirPath)) Directory.CreateDirectory(DirPath);
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("# CalmSight 静视 · 防晕辅助设置");
                sb.AppendLine("overlay=" + B(OverlayOn));
                sb.AppendLine("preset=" + Preset);
                sb.AppendLine("autofullscreen=" + B(AutoFullscreen));
                sb.AppendLine("dark=" + B(Dark));
                sb.AppendLine("guide=" + B(SeenGuide));
                sb.AppendLine("vignette=" + N(Vignette));
                sb.AppendLine("sidemask=" + N(SideMask));
                sb.AppendLine("crosshair=" + B(Crosshair));
                sb.AppendLine("crosshairstyle=" + CrosshairStyle);
                sb.AppendLine("crosshairsize=" + N(CrosshairSize));
                sb.AppendLine("crosshairopacity=" + N(CrosshairOpacity));
                sb.AppendLine("horizon=" + B(Horizon));
                sb.AppendLine("horizonpos=" + N(HorizonPos));
                sb.AppendLine("horizonopacity=" + N(HorizonOpacity));
                sb.AppendLine("warm=" + B(WarmFilter));
                sb.AppendLine("warmstrength=" + N(WarmStrength));
                sb.AppendLine("breathing=" + B(Breathing));
                sb.AppendLine("breathrate=" + BreathRate.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("breakreminder=" + B(BreakReminder));
                sb.AppendLine("breakminutes=" + BreakMinutes.ToString(CultureInfo.InvariantCulture));
                File.WriteAllText(FilePath, sb.ToString(), System.Text.Encoding.UTF8);
            }
            catch
            {
                // 写入失败不影响使用
            }
        }

        private static string B(bool v) { return v ? "1" : "0"; }
        private static string N(double v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }
        private static bool Bool(string v, bool fallback) { return v == "1" || v == "true" || v == "True" ? true : (v == "0" || v == "false" ? false : fallback); }
        private static double Num(string v, double fallback) { double d; return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : fallback; }
        private static int Int(string v, int fallback) { int i; return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out i) ? i : fallback; }
    }
}
