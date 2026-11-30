using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;

namespace ClickerCn
{
    /// <summary>
    /// 点击引擎。瞄准模式做了两级搜索：先在上一帧命中点附近小范围跟踪（快），
    /// 跟踪失败才按节奏做一次全屏兜底（慢）。
    /// </summary>
    internal sealed class ClickEngine
    {
        public volatile bool Running;
        public long Clicks;
        public DateTime StartedAt;
        public string LastError = "";
        public string Status = "";
        public string AimInfo = "";

        public volatile bool AimHit;
        public int AimHitX;
        public int AimHitY;

        private Settings cfg;
        private AimFinder aimer;
        private Rectangle searchArea;

        private Thread thread;
        private readonly ManualResetEvent stopEvent = new ManualResetEvent(false);
        private readonly Random rnd = new Random();

        private int aimX;
        private int aimY;
        private bool aimFound;
        private int stableHits;
        private double aimScore;
        private DateTime lastSearchAt = DateTime.MinValue;
        private DateTime lastFullAt = DateTime.MinValue;
        private DateTime lastHitAt = DateTime.MinValue;

        public double ElapsedSeconds
        {
            get
            {
                if (StartedAt == default(DateTime)) return 0;
                return (DateTime.UtcNow - StartedAt).TotalSeconds;
            }
        }

        public void Start(Settings snapshot, AimFinder finder, Rectangle area)
        {
            if (Running) return;

            cfg = snapshot;
            aimer = finder;
            searchArea = area;

            LastError = "";
            Status = "";
            AimInfo = "";
            Clicks = 0;
            AimHit = false;
            aimFound = false;
            stableHits = 0;
            lastSearchAt = DateTime.MinValue;
            lastFullAt = DateTime.MinValue;
            lastHitAt = DateTime.MinValue;
            StartedAt = DateTime.UtcNow;

            stopEvent.Reset();
            Running = true;

            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Priority = ThreadPriority.AboveNormal;
            thread.Start();
        }

        public void Stop()
        {
            Running = false;
            stopEvent.Set();
            Thread t = thread;
            thread = null;
            if (t != null && t != Thread.CurrentThread)
            {
                try { t.Join(2000); }
                catch { }
            }
        }

        private void Loop()
        {
            Native.timeBeginPeriod(1);
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                double baseInterval = 1000.0 / Math.Max(1, cfg.Cps);
                double next = 0;
                int requiredHits = Math.Max(1, cfg.AimStable);

                while (Running)
                {
                    int tx = 0;
                    int ty = 0;
                    bool hasTarget = false;

                    if (cfg.PositionMode == 1)
                    {
                        tx = cfg.FixedX;
                        ty = cfg.FixedY;
                        hasTarget = true;
                    }
                    else if (cfg.PositionMode == 2)
                    {
                        if (aimer == null || !aimer.HasTemplate)
                        {
                            LastError = "图像瞄准：还没有选择目标图片";
                            break;
                        }

                        DateTime now = DateTime.UtcNow;
                        if ((now - lastSearchAt).TotalMilliseconds >= 90)
                        {
                            lastSearchAt = now;
                            int fx = 0;
                            int fy = 0;
                            double sc = 0;
                            bool ok = false;
                            bool didFull = false;

                            if (aimFound && (now - lastHitAt).TotalSeconds < 3.0)
                            {
                                Rectangle track = TrackRect(aimX, aimY);
                                if (track.Width > aimer.TemplateWidth + 4 && track.Height > aimer.TemplateHeight + 4)
                                {
                                    ok = aimer.Find(track, out fx, out fy, out sc);
                                }
                            }

                            if (!ok && (now - lastFullAt).TotalMilliseconds >= 350)
                            {
                                lastFullAt = now;
                                ok = aimer.Find(searchArea, out fx, out fy, out sc);
                                didFull = true;
                            }

                            if (ok)
                            {
                                aimX = fx;
                                aimY = fy;
                                aimScore = sc;
                                stableHits++;
                                aimFound = true;
                                lastHitAt = now;
                                AimHit = true;
                                AimHitX = fx;
                                AimHitY = fy;
                            }
                            else if (didFull)
                            {
                                aimFound = false;
                                stableHits = 0;
                                AimHit = false;
                            }

                            AimInfo = aimFound
                                ? string.Format("命中 ({0},{1}) {2:0.00} · {3}ms", aimX, aimY, aimScore, aimer.LastMs)
                                : string.Format("未命中（最佳 {0:0.00}/{1:0.00}）", aimer.LastScore, aimer.Threshold);
                        }

                        if (!aimFound || stableHits < requiredHits)
                        {
                            if (stopEvent.WaitOne(30)) break;
                            continue;
                        }

                        tx = aimX + cfg.AimOffsetX;
                        ty = aimY + cfg.AimOffsetY;
                        hasTarget = true;
                    }

                    if (cfg.OnlyWhenForeground && cfg.ForegroundHwnd != 0)
                    {
                        IntPtr fg = Native.RootWindow(Native.GetForegroundWindow());
                        if (fg != new IntPtr(cfg.ForegroundHwnd))
                        {
                            if (stopEvent.WaitOne(80)) break;
                            continue;
                        }
                    }

                    DoClick(tx, ty, hasTarget);
                    Interlocked.Increment(ref Clicks);

                    long done = Interlocked.Read(ref Clicks);
                    if (cfg.LimitClicks && done >= cfg.MaxClicks)
                    {
                        Status = "已达到点击次数上限";
                        break;
                    }
                    if (cfg.LimitSeconds && sw.Elapsed.TotalSeconds >= cfg.MaxSeconds)
                    {
                        Status = "已达到运行时间上限";
                        break;
                    }

                    double interval = baseInterval;
                    if (cfg.JitterPercent > 0)
                    {
                        double f = 1.0 + (rnd.NextDouble() * 2.0 - 1.0) * (cfg.JitterPercent / 100.0);
                        interval = baseInterval * f;
                    }
                    if (interval < 0.2) interval = 0.2;

                    next += interval;
                    double remain = next - sw.Elapsed.TotalMilliseconds;

                    if (remain > 1.5)
                    {
                        int waitMs = (int)Math.Floor(remain - 0.6);
                        if (waitMs > 0 && stopEvent.WaitOne(waitMs)) break;
                    }
                    else if (remain > 0)
                    {
                        while (sw.Elapsed.TotalMilliseconds < next && Running)
                        {
                            Thread.SpinWait(30);
                        }
                    }
                    else if (remain < -baseInterval * 3.0)
                    {
                        next = sw.Elapsed.TotalMilliseconds;
                    }
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
            finally
            {
                Native.timeEndPeriod(1);
                Running = false;
            }
        }

        private Rectangle TrackRect(int cx, int cy)
        {
            int halfW = aimer.TemplateWidth / 2 + 80;
            int halfH = aimer.TemplateHeight / 2 + 80;
            Rectangle r = new Rectangle(cx - halfW, cy - halfH, halfW * 2, halfH * 2);
            return Rectangle.Intersect(r, searchArea);
        }

        private void DoClick(int x, int y, bool hasTarget)
        {
            uint down;
            uint up;
            int msgDown;
            int msgUp;

            if (cfg.MouseButton == 1)
            {
                down = Native.MIDDLEDOWN;
                up = Native.MIDDLEUP;
                msgDown = Native.WM_MBUTTONDOWN;
                msgUp = Native.WM_MBUTTONUP;
            }
            else if (cfg.MouseButton == 2)
            {
                down = Native.RIGHTDOWN;
                up = Native.RIGHTUP;
                msgDown = Native.WM_RBUTTONDOWN;
                msgUp = Native.WM_RBUTTONUP;
            }
            else
            {
                down = Native.LEFTDOWN;
                up = Native.LEFTUP;
                msgDown = Native.WM_LBUTTONDOWN;
                msgUp = Native.WM_LBUTTONUP;
            }

            if (cfg.UseBackground && cfg.BackgroundHwnd != 0)
            {
                int sx = x;
                int sy = y;
                if (!hasTarget)
                {
                    Native.POINT cp;
                    Native.GetCursorPos(out cp);
                    sx = cp.X;
                    sy = cp.Y;
                }
                Native.POINT p;
                p.X = sx;
                p.Y = sy;
                Native.ScreenToClient(new IntPtr(cfg.BackgroundHwnd), ref p);
                IntPtr lp = (IntPtr)((p.Y << 16) | (p.X & 0xFFFF));
                Native.PostMessage(new IntPtr(cfg.BackgroundHwnd), msgDown, (IntPtr)1, lp);
                if (cfg.PressMs > 0) stopEvent.WaitOne(cfg.PressMs);
                Native.PostMessage(new IntPtr(cfg.BackgroundHwnd), msgUp, IntPtr.Zero, lp);
                return;
            }

            if (hasTarget)
            {
                Native.SetCursorPos(x, y);
            }

            if (cfg.PressMs > 0)
            {
                SendFlags(down);
                stopEvent.WaitOne(cfg.PressMs);
                SendFlags(up);
                return;
            }

            Native.INPUT[] buf = new Native.INPUT[2];
            buf[0].type = Native.INPUT_MOUSE;
            buf[0].mi.dx = 0;
            buf[0].mi.dy = 0;
            buf[0].mi.mouseData = 0;
            buf[0].mi.dwFlags = down;
            buf[0].mi.time = 0;
            buf[0].mi.dwExtraInfo = IntPtr.Zero;

            buf[1].type = Native.INPUT_MOUSE;
            buf[1].mi.dx = 0;
            buf[1].mi.dy = 0;
            buf[1].mi.mouseData = 0;
            buf[1].mi.dwFlags = up;
            buf[1].mi.time = 0;
            buf[1].mi.dwExtraInfo = IntPtr.Zero;

            Native.SendInput(2, buf, Native.InputSize);
        }

        private static void SendFlags(uint flags)
        {
            Native.INPUT[] buf = new Native.INPUT[1];
            buf[0].type = Native.INPUT_MOUSE;
            buf[0].mi.dwFlags = flags;
            buf[0].mi.dwExtraInfo = IntPtr.Zero;
            Native.SendInput(1, buf, Native.InputSize);
        }
    }
}
