using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace SwfToExe.Native
{
    internal static class Win32
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForSystem();

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        // 命令行模式：从当前控制台启动时把标准输出接回父控制台
        public static void AttachParentConsole()
        {
            try { AttachConsole(-1); }
            catch (Exception) { }
        }

        public static int SystemDpi
        {
            get
            {
                try
                {
                    uint dpi = GetDpiForSystem();
                    if (dpi > 0) return (int)dpi;
                }
                catch
                {
                }
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                    return (int)Math.Round(g.DpiX);
            }
        }

        public static void SetDarkTitleBar(IntPtr hwnd, bool dark)
        {
            if (hwnd == IntPtr.Zero) return;
            int value = dark ? 1 : 0;
            // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE（20H1+），19 = 旧预览版编号
            if (DwmSetWindowAttribute(hwnd, 20, ref value, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, 19, ref value, sizeof(int));
        }

        public static void RevealInExplorer(string path)
        {
            string args = "/select,\"" + path + "\"";
            Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });
        }

        public static void OpenFolder(string path)
        {
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"") { UseShellExecute = true });
        }
    }
}
