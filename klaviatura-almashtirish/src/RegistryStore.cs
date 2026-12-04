using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace KlaviaturaAlmashtirish
{
    /// <summary>Reads and writes the system-wide "Scancode Map" registry value.</summary>
    public static class RegistryStore
    {
        private static RegistryKey OpenBase()
        {
            var view = Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default;
            return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
        }

        public static byte[] Read()
        {
            using (var root = OpenBase())
            using (var key = root.OpenSubKey(ScancodeMap.RegistryKeyPath, false))
            {
                return key?.GetValue(ScancodeMap.RegistryValueName) as byte[];
            }
        }

        /// <summary>
        /// True when the value was changed after Windows last started for real, i.e. the change is
        /// saved but not active yet. Null when this cannot be told (then nothing is shown).
        /// Fast Startup keeps the old start time, so "Shut down" and power on still counts as pending:
        /// the keyboard driver reads the value only on a real restart.
        /// </summary>
        public static bool? IsRestartPending()
        {
            try
            {
                DateTime changed;
                using (var root = OpenBase())
                using (var key = root.OpenSubKey(ScancodeMap.RegistryKeyPath, false))
                {
                    if (key == null || RegQueryInfoKey(key.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
                            IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out var fileTime) != 0)
                    {
                        return null;
                    }

                    changed = DateTime.FromFileTimeUtc(fileTime);
                }

                // GetTickCount64 includes sleep and hibernation, so this is the last real start.
                var started = DateTime.UtcNow - TimeSpan.FromMilliseconds(GetTickCount64());

                // A few minutes of slack so anything Windows itself does while starting is not counted.
                return changed > started + TimeSpan.FromMinutes(3);
            }
            catch (Exception)
            {
                // Only a hint for the user; never let it stop the program.
                return null;
            }
        }

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegQueryInfoKeyW")]
        private static extern int RegQueryInfoKey(
            SafeRegistryHandle hKey,
            IntPtr lpClass,
            IntPtr lpcchClass,
            IntPtr lpReserved,
            IntPtr lpcSubKeys,
            IntPtr lpcbMaxSubKeyLen,
            IntPtr lpcbMaxClassLen,
            IntPtr lpcValues,
            IntPtr lpcbMaxValueNameLen,
            IntPtr lpcbMaxValueLen,
            IntPtr lpcbSecurityDescriptor,
            out long lpftLastWriteTime);

        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        /// <summary>Writes the value, or deletes it when <paramref name="data"/> is null.</summary>
        public static void Write(byte[] data)
        {
            using (var root = OpenBase())
            using (var key = root.CreateSubKey(ScancodeMap.RegistryKeyPath, true))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Registr bo'limini ochib bo'lmadi.");
                }

                if (data == null)
                {
                    key.DeleteValue(ScancodeMap.RegistryValueName, false);
                }
                else
                {
                    key.SetValue(ScancodeMap.RegistryValueName, data, RegistryValueKind.Binary);
                }
            }
        }
    }
}
