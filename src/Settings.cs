using System;
using System.Globalization;
using System.IO;

namespace ClickerCn
{
    /// <summary>全部配置。用 key=value 文本保存，不依赖任何 JSON 库。</summary>
    internal sealed class Settings
    {
        public int Cps = 100;
        public int JitterPercent = 0;

        public int MouseButton = 0;      // 0 左 1 中 2 右
        public int PositionMode = 0;     // 0 跟随鼠标 1 固定坐标 2 图像瞄准
        public int FixedX = 0;
        public int FixedY = 0;
        public int PressMs = 0;          // 按下保持时长
        public bool UseBackground = false;
        public long BackgroundHwnd = 0;

        public bool LimitClicks = false;
        public int MaxClicks = 1000;
        public bool LimitSeconds = false;
        public int MaxSeconds = 60;

        public int ActivationMode = 0;   // 0 切换 1 按住
        public string HotkeyStart = "F6";
        public string HotkeyStop = "F7";
        public string HotkeyPick = "F8";
        public int HotStartMods = 0;     // 1 Alt 2 Ctrl 4 Shift 8 Win
        public int HotStopMods = 0;
        public int HotPickMods = 0;

        public int AimOffsetX = 0;
        public int AimOffsetY = 0;
        public int AimStable = 1;        // 连续命中多少次才点

        public bool OnlyWhenForeground = false;
        public long ForegroundHwnd = 0;

        public bool TopMost = false;
        public bool CloseToTray = true;

        public string TemplatePath = "";
        public double Threshold = 0.85;
        public int SearchMode = 0;       // 0 全屏 1 指定窗口
        public long SearchHwnd = 0;

        public int MacroLoops = 1;

        public bool DarkTheme = true;

        public static string Dir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "中文连点器");
            }
        }

        public static string FilePath { get { return Path.Combine(Dir, "settings.txt"); } }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                string[] lines = File.ReadAllLines(FilePath);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    int p = line.IndexOf('=');
                    if (p <= 0) continue;
                    s.Apply(line.Substring(0, p).Trim(), line.Substring(p + 1).Trim());
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                using (StreamWriter w = new StreamWriter(FilePath, false))
                {
                    w.WriteLine("cps=" + Cps.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("jitter=" + JitterPercent.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("button=" + MouseButton.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("mode=" + PositionMode.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("fx=" + FixedX.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("fy=" + FixedY.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("press=" + PressMs.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("background=" + (UseBackground ? "1" : "0"));
                    w.WriteLine("bghwnd=" + BackgroundHwnd.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("limitclicks=" + (LimitClicks ? "1" : "0"));
                    w.WriteLine("maxclicks=" + MaxClicks.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("limitsec=" + (LimitSeconds ? "1" : "0"));
                    w.WriteLine("maxsec=" + MaxSeconds.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("activation=" + ActivationMode.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("hkstart=" + HotkeyStart);
                    w.WriteLine("hkstop=" + HotkeyStop);
                    w.WriteLine("hkpick=" + HotkeyPick);
                    w.WriteLine("hkstartmods=" + HotStartMods.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("hkstopmods=" + HotStopMods.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("hkpickmods=" + HotPickMods.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("aimdx=" + AimOffsetX.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("aimdy=" + AimOffsetY.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("aimstable=" + AimStable.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("onlyfg=" + (OnlyWhenForeground ? "1" : "0"));
                    w.WriteLine("fghwnd=" + ForegroundHwnd.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("topmost=" + (TopMost ? "1" : "0"));
                    w.WriteLine("closetotray=" + (CloseToTray ? "1" : "0"));
                    w.WriteLine("template=" + TemplatePath);
                    w.WriteLine("threshold=" + Threshold.ToString("0.###", CultureInfo.InvariantCulture));
                    w.WriteLine("searchmode=" + SearchMode.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("searchhwnd=" + SearchHwnd.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("macroloops=" + MacroLoops.ToString(CultureInfo.InvariantCulture));
                    w.WriteLine("theme=" + (DarkTheme ? "dark" : "light"));
                }
            }
            catch { }
        }

        private void Apply(string k, string v)
        {
            switch (k)
            {
                case "cps": Cps = ToInt(v, Cps); break;
                case "jitter": JitterPercent = ToInt(v, JitterPercent); break;
                case "button": MouseButton = ToInt(v, MouseButton); break;
                case "mode": PositionMode = ToInt(v, PositionMode); break;
                case "fx": FixedX = ToInt(v, FixedX); break;
                case "fy": FixedY = ToInt(v, FixedY); break;
                case "press": PressMs = ToInt(v, PressMs); break;
                case "background": UseBackground = ToBool(v); break;
                case "bghwnd": BackgroundHwnd = ToLong(v, BackgroundHwnd); break;
                case "limitclicks": LimitClicks = ToBool(v); break;
                case "maxclicks": MaxClicks = ToInt(v, MaxClicks); break;
                case "limitsec": LimitSeconds = ToBool(v); break;
                case "maxsec": MaxSeconds = ToInt(v, MaxSeconds); break;
                case "activation": ActivationMode = ToInt(v, ActivationMode); break;
                case "hkstart": HotkeyStart = v; break;
                case "hkstop": HotkeyStop = v; break;
                case "hkpick": HotkeyPick = v; break;
                case "hkstartmods": HotStartMods = ToInt(v, HotStartMods); break;
                case "hkstopmods": HotStopMods = ToInt(v, HotStopMods); break;
                case "hkpickmods": HotPickMods = ToInt(v, HotPickMods); break;
                case "aimdx": AimOffsetX = ToInt(v, AimOffsetX); break;
                case "aimdy": AimOffsetY = ToInt(v, AimOffsetY); break;
                case "aimstable": AimStable = ToInt(v, AimStable); break;
                case "onlyfg": OnlyWhenForeground = ToBool(v); break;
                case "fghwnd": ForegroundHwnd = ToLong(v, ForegroundHwnd); break;
                case "topmost": TopMost = ToBool(v); break;
                case "closetotray": CloseToTray = ToBool(v); break;
                case "template": TemplatePath = v; break;
                case "threshold": Threshold = ToDouble(v, Threshold); break;
                case "searchmode": SearchMode = ToInt(v, SearchMode); break;
                case "searchhwnd": SearchHwnd = ToLong(v, SearchHwnd); break;
                case "macroloops": MacroLoops = ToInt(v, MacroLoops); break;
                case "theme": DarkTheme = !string.Equals(v, "light", StringComparison.OrdinalIgnoreCase); break;
            }
        }

        private static int ToInt(string v, int fallback)
        {
            int r;
            return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out r) ? r : fallback;
        }

        private static long ToLong(string v, long fallback)
        {
            long r;
            return long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out r) ? r : fallback;
        }

        private static double ToDouble(string v, double fallback)
        {
            double r;
            return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out r) ? r : fallback;
        }

        private static bool ToBool(string v)
        {
            return v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
        }
    }
}
