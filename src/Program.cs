using System;
using System.Threading;
using System.Windows.Forms;

namespace ClickerCn
{
    internal static class Program
    {
        private const string MutexName =
#if SELFTEST
            "ClickerCn.SingleInstance.SELFTEST";
#else
            "ClickerCn.SingleInstance.9f21";
#endif

        private static Mutex instanceMutex;

        /// <summary>提权重启前先让出单实例锁，否则新进程会以为自己不是唯一实例。</summary>
        internal static void ReleaseInstanceMutex()
        {
            if (instanceMutex == null) return;
            try { instanceMutex.ReleaseMutex(); }
            catch { }
            try { instanceMutex.Dispose(); }
            catch { }
            instanceMutex = null;
        }

        [STAThread]
        private static void Main()
        {
            try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); }
            catch { try { Native.SetProcessDPIAware(); } catch { } }

            bool created = false;
            try
            {
                instanceMutex = new Mutex(true, MutexName, out created);
            }
            catch (UnauthorizedAccessException)
            {
                // 已有实例在跑，且它权限更高（比如管理员启动的），拿不到锁
                MessageBox.Show(
                    "中文连点器已经在运行了（可能是以管理员权限启动的实例）。\r\n请先到它的托盘图标右键退出，再启动这一份。",
                    "中文连点器", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            catch (Exception)
            {
                created = true;   // 拿不到锁也不要挡住启动
            }

            if (!created)
            {
                IntPtr existing = FindWindowByTitle("中文连点器");
                if (existing != IntPtr.Zero && Native.SetForegroundWindow(existing))
                {
                    return;
                }
                MessageBox.Show(
                    "中文连点器已经在运行了（可能是以管理员权限启动的实例，或已最小化到托盘）。\r\n" +
                    "请先在它的托盘图标上右键退出，再启动这一份。",
                    "中文连点器", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            GC.KeepAlive(instanceMutex);
        }

        private static IntPtr FindWindowByTitle(string title)
        {
            IntPtr found = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h)) return true;
                int len = Native.GetWindowTextLength(h);
                if (len <= 0) return true;
                System.Text.StringBuilder sb = new System.Text.StringBuilder(len + 1);
                Native.GetWindowText(h, sb, sb.Capacity);
                if (sb.ToString().IndexOf(title, StringComparison.Ordinal) >= 0)
                {
                    found = h;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }
    }
}
