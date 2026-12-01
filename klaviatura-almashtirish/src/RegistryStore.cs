using System;
using Microsoft.Win32;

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
