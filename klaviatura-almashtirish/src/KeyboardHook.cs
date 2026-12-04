using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static KlaviaturaAlmashtirish.NativeMethods;

namespace KlaviaturaAlmashtirish
{
    /// <summary>
    /// Low-level keyboard hook. While installed, every physical key press is reported with its
    /// scan code and kept away from Windows and other programs, so keys like Win, Alt or Tab can
    /// be picked on the on-screen keyboard instead of opening the Start menu or switching windows.
    /// Install it only while the main window is active.
    /// </summary>
    internal sealed class KeyboardHook : IDisposable
    {
        /// <summary>Reported for Pause/Break, which Windows cannot remap.</summary>
        public const ushort Unsupported = 0xFFFE;

        /// <summary>Reported for keys that reach Windows without a scan code; they cannot be remapped.</summary>
        public const ushort NoScanCode = 0xFFFD;

        private const ushort Ignore = 0xFFFF;

        private readonly LowLevelKeyboardProc proc;
        private readonly HashSet<ushort> swallowed = new HashSet<ushort>();
        private IntPtr handle = IntPtr.Zero;

        public KeyboardHook()
        {
            // Keep the delegate in a field so the garbage collector does not free it while Windows still calls it.
            proc = Callback;
        }

        /// <summary>Raised for each physical key event: scan code, true for down, true for auto-repeat.</summary>
        public event Action<ushort, bool, bool> KeyChanged;

        public bool IsInstalled => handle != IntPtr.Zero;

        public bool Install()
        {
            if (IsInstalled)
            {
                return true;
            }

            try
            {
                handle = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                handle = IntPtr.Zero;
            }

            return IsInstalled;
        }

        public void Uninstall()
        {
            if (IsInstalled)
            {
                try
                {
                    UnhookWindowsHookEx(handle);
                }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
                {
                }

                handle = IntPtr.Zero;
            }

            swallowed.Clear();
        }

        public void Dispose() => Uninstall();

        private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0)
            {
                return CallNextHookEx(handle, nCode, wParam, lParam);
            }

            var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            if ((data.flags & LLKHF_INJECTED) != 0)
            {
                // Keys sent by programs (on-screen keyboards, macros): leave them alone.
                return CallNextHookEx(handle, nCode, wParam, lParam);
            }

            var message = wParam.ToInt32();
            var down = message == WM_KEYDOWN || message == WM_SYSKEYDOWN;
            var up = message == WM_KEYUP || message == WM_SYSKEYUP;
            var code = ToScanCode(data);
            if (code == Ignore || (!down && !up))
            {
                return CallNextHookEx(handle, nCode, wParam, lParam);
            }

            if (up && !swallowed.Remove(code))
            {
                // The key went down before the window became active (for example Alt after Alt+Tab).
                // Windows saw that press, so it must also see the release or the key would stay "held".
                return CallNextHookEx(handle, nCode, wParam, lParam);
            }

            var repeat = down && !swallowed.Add(code);
            KeyChanged?.Invoke(code, down, repeat);
            return (IntPtr)1;
        }

        private static ushort ToScanCode(KBDLLHOOKSTRUCT data)
        {
            var extended = (data.flags & LLKHF_EXTENDED) != 0;
            var scan = data.scanCode;

            if (data.vkCode == VK_UNASSIGNED)
            {
                return Ignore;
            }

            if (extended && scan == 0x2A)
            {
                // Fake Shift that Windows adds around navigation keys; not a real key.
                return Ignore;
            }

            if (data.vkCode == VK_LSHIFT)
            {
                return 0x002A;
            }

            if (data.vkCode == VK_RSHIFT)
            {
                return 0x0036;
            }

            if (data.vkCode == VK_NUMLOCK)
            {
                return 0xE045;
            }

            if (scan > 0xFF)
            {
                // Fake Ctrl that Windows sends together with AltGr on some layouts; not a real key.
                return Ignore;
            }

            if (data.vkCode == VK_PAUSE)
            {
                return Unsupported;
            }

            if (scan == 0)
            {
                return NoScanCode;
            }

            return (ushort)((extended ? 0xE000u : 0u) | scan);
        }
    }
}
