using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ClickerCn
{
    /// <summary>鼠标点击录制（WH_MOUSE_LL，只记按下/抬起，不记移动）与回放。</summary>
    internal sealed class Macro
    {
        public sealed class Step
        {
            public int DelayMs;
            public int X;
            public int Y;
            public int Button;   // 0 左 1 中 2 右
            public bool Down;
        }

        private readonly List<Step> steps = new List<Step>();
        private IntPtr hook = IntPtr.Zero;
        private Native.LowLevelMouseProc proc;
        private DateTime lastAt;

        public bool Recording { get; private set; }
        public string LastError = "";

        /// <summary>录制时忽略落在这个矩形内的点击（本程序自己的窗口）。</summary>
        public bool HasExclude;
        public System.Drawing.Rectangle ExcludeBounds;

        public int Count
        {
            get { lock (steps) { return steps.Count; } }
        }

        public string Start()
        {
            if (Recording) return null;
            lock (steps) { steps.Clear(); }
            lastAt = DateTime.UtcNow;
            proc = HookProc;
            hook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, proc, Native.GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero)
            {
                LastError = "安装鼠标钩子失败（错误码 " + Marshal.GetLastWin32Error() + "）";
                return LastError;
            }
            Recording = true;
            LastError = "";
            return null;
        }

        public void StopRecord()
        {
            Recording = false;
            if (hook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(hook);
                hook = IntPtr.Zero;
            }
        }

        private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Recording)
            {
                int msg = wParam.ToInt32();
                int button = -1;
                bool down = false;

                if (msg == Native.WM_LBUTTONDOWN) { button = 0; down = true; }
                else if (msg == Native.WM_LBUTTONUP) { button = 0; }
                else if (msg == Native.WM_MBUTTONDOWN) { button = 1; down = true; }
                else if (msg == Native.WM_MBUTTONUP) { button = 1; }
                else if (msg == Native.WM_RBUTTONDOWN) { button = 2; down = true; }
                else if (msg == Native.WM_RBUTTONUP) { button = 2; }

                if (button >= 0)
                {
                    Native.MSLLHOOKSTRUCT d = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(
                        lParam, typeof(Native.MSLLHOOKSTRUCT));

                    bool skip = HasExclude && ExcludeBounds.Contains(d.pt.X, d.pt.Y);
                    if (!skip)
                    {
                        DateTime now = DateTime.UtcNow;
                        int delay = (int)(now - lastAt).TotalMilliseconds;
                        lastAt = now;
                        Step s = new Step();
                        s.DelayMs = delay;
                        s.X = d.pt.X;
                        s.Y = d.pt.Y;
                        s.Button = button;
                        s.Down = down;
                        lock (steps) { steps.Add(s); }
                    }
                }
            }
            return Native.CallNextHookEx(hook, nCode, wParam, lParam);
        }

        public Step[] Snapshot()
        {
            lock (steps) { return steps.ToArray(); }
        }

        public string Save(string path)
        {
            try
            {
                Step[] copy = Snapshot();
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# delay_ms,x,y,button(0左1中2右),down(1/0)");
                for (int i = 0; i < copy.Length; i++)
                {
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4}",
                        copy[i].DelayMs, copy[i].X, copy[i].Y, copy[i].Button, copy[i].Down ? 1 : 0));
                }
                File.WriteAllText(path, sb.ToString());
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        public string Load(string path)
        {
            try
            {
                string[] lines = File.ReadAllLines(path);
                List<Step> loaded = new List<Step>();
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    string[] parts = line.Split(',');
                    if (parts.Length < 5) continue;
                    Step s = new Step();
                    s.DelayMs = int.Parse(parts[0], CultureInfo.InvariantCulture);
                    s.X = int.Parse(parts[1], CultureInfo.InvariantCulture);
                    s.Y = int.Parse(parts[2], CultureInfo.InvariantCulture);
                    s.Button = int.Parse(parts[3], CultureInfo.InvariantCulture);
                    s.Down = parts[4].Trim() == "1";
                    loaded.Add(s);
                }
                lock (steps) { steps.Clear(); steps.AddRange(loaded); }
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        /// <summary>回放。会阻塞直到放完或被 stop 打断。</summary>
        public void Play(Step[] seq, int loops, ManualResetEvent stop)
        {
            if (seq == null || seq.Length == 0) return;
            int total = loops <= 0 ? 1 : loops;
            for (int loop = 0; loop < total; loop++)
            {
                for (int i = 0; i < seq.Length; i++)
                {
                    Step s = seq[i];
                    if (s.DelayMs > 0)
                    {
                        if (stop.WaitOne(s.DelayMs)) return;
                    }
                    else if (stop.WaitOne(0))
                    {
                        return;
                    }
                    if (stop.WaitOne(0)) return;
                    SendStep(s);
                }
            }
        }

        public static void SendStep(Step s)
        {
            uint flags;
            if (s.Button == 1) flags = s.Down ? Native.MIDDLEDOWN : Native.MIDDLEUP;
            else if (s.Button == 2) flags = s.Down ? Native.RIGHTDOWN : Native.RIGHTUP;
            else flags = s.Down ? Native.LEFTDOWN : Native.LEFTUP;

            Native.SetCursorPos(s.X, s.Y);
            Native.INPUT[] buf = new Native.INPUT[1];
            buf[0].type = Native.INPUT_MOUSE;
            buf[0].mi.dx = 0;
            buf[0].mi.dy = 0;
            buf[0].mi.mouseData = 0;
            buf[0].mi.dwFlags = flags;
            buf[0].mi.time = 0;
            buf[0].mi.dwExtraInfo = IntPtr.Zero;
            Native.SendInput(1, buf, Native.InputSize);
        }
    }
}
