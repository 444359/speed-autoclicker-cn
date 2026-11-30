using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ClickerCn
{
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public MOUSEINPUT mi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        public const uint INPUT_MOUSE = 0;
        public const uint LEFTDOWN = 0x0002;
        public const uint LEFTUP = 0x0004;
        public const uint RIGHTDOWN = 0x0008;
        public const uint RIGHTUP = 0x0010;
        public const uint MIDDLEDOWN = 0x0020;
        public const uint MIDDLEUP = 0x0040;

        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MBUTTONUP = 0x0208;
        public const int WH_MOUSE_LL = 14;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT p);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

        [DllImport("advapi32.dll", SetLastError = true)]
        public static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

        [DllImport("advapi32.dll", SetLastError = true)]
        public static extern bool GetTokenInformation(IntPtr token, int infoClass, out int info, int len, out int retLen);

        [DllImport("advapi32.dll", SetLastError = true, EntryPoint = "GetTokenInformation")]
        public static extern bool GetTokenInformationPtr(IntPtr token, int infoClass, IntPtr info, int len, out int retLen);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr h);

        [DllImport("advapi32.dll")]
        public static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);

        [DllImport("advapi32.dll")]
        public static extern IntPtr GetSidSubAuthority(IntPtr sid, int index);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(IntPtr handle, int cls, out byte info, int len, out int ret);

        private const int TokenIntegrityLevel = 25;
        private const int ProcessProtectionInformation = 61;

        public const uint GA_ROOT = 2;
        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        public const uint TOKEN_QUERY = 0x0008;
        public const int TokenElevation = 20;

        /// <summary>判断某个进程是否以管理员（高完整性）身份运行。</summary>
        public static bool IsProcessElevated(uint pid)
        {
            IntPtr proc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (proc == IntPtr.Zero) return false;
            IntPtr token;
            if (!OpenProcessToken(proc, TOKEN_QUERY, out token))
            {
                CloseHandle(proc);
                return false;
            }
            int elevation;
            int ret;
            bool ok = GetTokenInformation(token, TokenElevation, out elevation, sizeof(int), out ret);
            CloseHandle(token);
            CloseHandle(proc);
            return ok && elevation != 0;
        }

        public static bool IsWindowElevated(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            return pid != 0 && IsProcessElevated(pid);
        }

        public static bool IsSelfElevated()
        {
            return IsProcessElevated((uint)System.Diagnostics.Process.GetCurrentProcess().Id);
        }

        public static IntPtr RootWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return IntPtr.Zero;
            IntPtr root = GetAncestor(hwnd, GA_ROOT);
            return root == IntPtr.Zero ? hwnd : root;
        }

        private static IntPtr OpenForQuery(uint pid)
        {
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero)
            {
                h = OpenProcess(0x0400 /* PROCESS_QUERY_INFORMATION */, false, pid);
            }
            return h;
        }

        /// <summary>读取进程完整性级别（0x2000 普通 / 0x3000 管理员 / 0x4000 SYSTEM）。返回 0 表示成功，否则是 GetLastError。</summary>
        public static int TryGetIntegrityLevel(uint pid, out int level)
        {
            level = -1;
            IntPtr proc = OpenForQuery(pid);
            if (proc == IntPtr.Zero) return Marshal.GetLastWin32Error();

            IntPtr token;
            if (!OpenProcessToken(proc, TOKEN_QUERY, out token))
            {
                int err = Marshal.GetLastWin32Error();
                CloseHandle(proc);
                return err;
            }

            IntPtr buf = Marshal.AllocHGlobal(256);
            try
            {
                int ret;
                if (!GetTokenInformationPtr(token, TokenIntegrityLevel, buf, 256, out ret))
                {
                    return Marshal.GetLastWin32Error();
                }
                IntPtr sid = Marshal.ReadIntPtr(buf);
                int count = Marshal.ReadByte(GetSidSubAuthorityCount(sid));
                if (count <= 0) return 87;   // ERROR_INVALID_PARAMETER
                level = Marshal.ReadInt32(GetSidSubAuthority(sid, count - 1));
                return 0;
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
                CloseHandle(token);
                CloseHandle(proc);
            }
        }

        /// <summary>读取进程保护状态。type: 0 无 / 1 PPL / 2 PP。返回 0 表示成功。</summary>
        public static int TryGetProtection(uint pid, out int type, out int signer)
        {
            type = -1;
            signer = -1;
            IntPtr proc = OpenForQuery(pid);
            if (proc == IntPtr.Zero) return Marshal.GetLastWin32Error();
            try
            {
                byte level;
                int ret;
                int status = NtQueryInformationProcess(proc, ProcessProtectionInformation, out level, 1, out ret);
                if (status != 0) return status;
                type = level & 0x7;
                signer = (level >> 4) & 0xF;
                return 0;
            }
            finally
            {
                CloseHandle(proc);
            }
        }

        public static string ProtectionSignerName(int signer)
        {
            switch (signer)
            {
                case 0: return "无";
                case 1: return "Authenticode";
                case 2: return "CodeGen";
                case 3: return "反恶意软件";
                case 4: return "LSA";
                case 5: return "Windows";
                case 6: return "WinTcb";
                case 7: return "WinSystem";
                case 8: return "App";
                default: return "未知(" + signer + ")";
            }
        }

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint ms);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint ms);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hWnd, int attr, ref int value, int size);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT p);

        [DllImport("user32.dll")]
        public static extern bool ScreenToClient(IntPtr hWnd, ref POINT p);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder s, int max);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder s, int max);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc proc, IntPtr hMod, uint threadId);

        [DllImport("user32.dll")]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string name);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        public static readonly int InputSize = Marshal.SizeOf(typeof(INPUT));
    }
}
