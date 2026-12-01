using System;
using System.Runtime.InteropServices;

namespace KlaviaturaAlmashtirish
{
    internal static class NativeMethods
    {
        public const int WH_KEYBOARD_LL = 13;

        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;

        public const uint LLKHF_EXTENDED = 0x01;
        public const uint LLKHF_INJECTED = 0x10;

        public const uint VK_PAUSE = 0x13;
        public const uint VK_NUMLOCK = 0x90;
        public const uint VK_LSHIFT = 0xA0;
        public const uint VK_RSHIFT = 0xA1;
        public const uint VK_UNASSIGNED = 0xFF;

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        /// <summary>Dark title bar on Windows 10 (20H1+) and 11; ignored elsewhere.</summary>
        public static void UseDarkTitleBar(IntPtr handle, System.Drawing.Color caption)
        {
            try
            {
                var on = 1;
                if (DwmSetWindowAttribute(handle, 20, ref on, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, 19, ref on, sizeof(int));
                }

                // Windows 11: paint the caption with the app's background color (COLORREF = 0x00BBGGRR).
                var colorRef = caption.R | (caption.G << 8) | (caption.B << 16);
                DwmSetWindowAttribute(handle, 35, ref colorRef, sizeof(int));
            }
            catch (Exception)
            {
                // Not available on this system; the normal title bar is fine.
            }
        }

        /// <summary>Dark scroll bars for list boxes (Windows 10 1809+); ignored elsewhere.</summary>
        public static void UseDarkScrollBars(IntPtr handle)
        {
            try
            {
                SetWindowTheme(handle, "DarkMode_Explorer", null);
            }
            catch (Exception)
            {
                // Not available on this system.
            }
        }
    }
}
