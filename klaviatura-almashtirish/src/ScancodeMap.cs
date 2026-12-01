using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace KlaviaturaAlmashtirish
{
    /// <summary>One remapping: pressing the physical key <see cref="From"/> sends <see cref="To"/>.</summary>
    public sealed class KeyMapping
    {
        public KeyMapping(ushort from, ushort to)
        {
            From = from;
            To = to;
        }

        public ushort From { get; }
        public ushort To { get; }
    }

    /// <summary>
    /// Reads and writes the Windows "Scancode Map" registry value
    /// (HKLM\SYSTEM\CurrentControlSet\Control\Keyboard Layout).
    ///
    /// Layout: DWORD version (0), DWORD flags (0), DWORD count (mappings + 1),
    /// then one DWORD per mapping (low word = new scan code, high word = physical key),
    /// then a DWORD 0 terminator. All values little-endian.
    /// </summary>
    public static class ScancodeMap
    {
        public const string RegistryKeyPath = @"SYSTEM\CurrentControlSet\Control\Keyboard Layout";
        public const string RegistryValueName = "Scancode Map";

        /// <summary>Returns null when there is nothing to map (the registry value should be removed).</summary>
        public static byte[] Encode(IReadOnlyList<KeyMapping> mappings)
        {
            if (mappings == null || mappings.Count == 0)
            {
                return null;
            }

            var data = new byte[16 + 4 * mappings.Count];
            WriteUInt32(data, 8, (uint)(mappings.Count + 1));

            for (var i = 0; i < mappings.Count; i++)
            {
                var offset = 12 + 4 * i;
                var m = mappings[i];
                data[offset] = (byte)(m.To & 0xFF);
                data[offset + 1] = (byte)(m.To >> 8);
                data[offset + 2] = (byte)(m.From & 0xFF);
                data[offset + 3] = (byte)(m.From >> 8);
            }

            return data;
        }

        public static List<KeyMapping> Decode(byte[] data)
        {
            var result = new List<KeyMapping>();
            if (data == null || data.Length == 0)
            {
                return result;
            }

            if (data.Length < 12)
            {
                throw new FormatException("Qiymat juda qisqa (" + data.Length + " bayt).");
            }

            var count = ReadUInt32(data, 8);
            if (count == 0)
            {
                return result;
            }

            var entries = count - 1;
            if (entries > (uint)((data.Length - 12) / 4))
            {
                throw new FormatException("Yozuvlar soni (" + entries + ") qiymat uzunligiga mos kelmaydi.");
            }

            var seen = new HashSet<ushort>();
            for (var i = 0; i < entries; i++)
            {
                var offset = 12 + 4 * i;
                var to = (ushort)(data[offset] | (data[offset + 1] << 8));
                var from = (ushort)(data[offset + 2] | (data[offset + 3] << 8));
                if (from == 0 || !seen.Add(from))
                {
                    continue;
                }

                result.Add(new KeyMapping(from, to));
            }

            return result;
        }

        /// <summary>
        /// Builds a .reg file that, when double-clicked, applies exactly these mappings
        /// (or removes all mappings when the list is empty).
        /// </summary>
        public static string ToRegFile(IReadOnlyList<KeyMapping> mappings)
        {
            var sb = new StringBuilder();
            sb.Append("Windows Registry Editor Version 5.00\r\n\r\n");
            sb.Append("; Klaviatura Almashtirish profili (").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(")\r\n");

            if (mappings == null || mappings.Count == 0)
            {
                sb.Append("; Almashtirishlar yo'q: klaviatura asl holatida.\r\n");
            }
            else
            {
                foreach (var m in mappings)
                {
                    sb.Append(";   ").Append(KeyCatalog.GetName(m.From)).Append("  =>  ").Append(KeyCatalog.GetName(m.To)).Append("\r\n");
                }
            }

            sb.Append("; Qo'llash uchun: faylni ikki marta bosing, so'ng kompyuterni qayta ishga tushiring.\r\n\r\n");
            sb.Append("[HKEY_LOCAL_MACHINE\\").Append(RegistryKeyPath).Append("]\r\n");
            sb.Append('"').Append(RegistryValueName).Append("\"=");

            var data = Encode(mappings);
            if (data == null)
            {
                sb.Append("-\r\n");
                return sb.ToString();
            }

            sb.Append("hex:");
            const int bytesPerLine = 20;
            for (var i = 0; i < data.Length; i++)
            {
                sb.Append(data[i].ToString("x2"));
                if (i == data.Length - 1)
                {
                    break;
                }

                sb.Append(',');
                if ((i + 1) % bytesPerLine == 0)
                {
                    sb.Append("\\\r\n  ");
                }
            }

            sb.Append("\r\n");
            return sb.ToString();
        }

        /// <summary>Reads the mappings from a .reg file written by <see cref="ToRegFile"/> or by regedit.</summary>
        public static List<KeyMapping> FromRegFile(string text)
        {
            if (text == null)
            {
                throw new FormatException("Fayl bo'sh.");
            }

            // Join continuation lines ("...,\" + newline + indentation).
            var joined = Regex.Replace(text, @"\\[ \t]*\r?\n[ \t]*", string.Empty);

            var match = Regex.Match(
                joined,
                "^[ \\t]*\"Scancode Map\"[ \\t]*=[ \\t]*(?<value>[^\\r\\n]*)",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);

            if (!match.Success)
            {
                throw new FormatException("Faylda \"Scancode Map\" qiymati topilmadi.");
            }

            var value = match.Groups["value"].Value.Trim();
            if (value == "-")
            {
                return new List<KeyMapping>();
            }

            if (!value.StartsWith("hex:", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException("\"Scancode Map\" qiymati hex: formatida emas.");
            }

            var bytes = new List<byte>();
            foreach (var part in value.Substring(4).Split(','))
            {
                var token = part.Trim();
                if (token.Length == 0)
                {
                    continue;
                }

                if (!byte.TryParse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
                {
                    throw new FormatException("Noto'g'ri bayt: \"" + token + "\".");
                }

                bytes.Add(b);
            }

            return Decode(bytes.ToArray());
        }

        private static void WriteUInt32(byte[] data, int offset, uint value)
        {
            data[offset] = (byte)value;
            data[offset + 1] = (byte)(value >> 8);
            data[offset + 2] = (byte)(value >> 16);
            data[offset + 3] = (byte)(value >> 24);
        }

        private static uint ReadUInt32(byte[] data, int offset)
        {
            return (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
        }
    }
}
