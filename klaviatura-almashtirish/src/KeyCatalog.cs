using System.Collections.Generic;

namespace KlaviaturaAlmashtirish
{
    /// <summary>A keyboard key, identified by its Windows scan code (0xE0xx for extended keys).</summary>
    public sealed class KeyInfo
    {
        public KeyInfo(ushort code, string name)
        {
            Code = code;
            Name = name;
        }

        public ushort Code { get; }
        public string Name { get; }

        public override string ToString() => Name;
    }

    /// <summary>
    /// Names of the keys the user can pick from. Scan codes are physical positions, so letter
    /// names follow the US (QWERTY / Latin) layout regardless of the active input language.
    /// </summary>
    public static class KeyCatalog
    {
        /// <summary>Target code that makes a key do nothing.</summary>
        public const ushort Disabled = 0x0000;

        public const string DisabledName = "[O'chirilgan] — tugma hech narsa qilmasin";

        public static readonly IReadOnlyList<KeyInfo> All;

        private static readonly Dictionary<ushort, string> Names = new Dictionary<ushort, string>();

        static KeyCatalog()
        {
            var list = new List<KeyInfo>();

            void Add(ushort code, string name)
            {
                if (Names.ContainsKey(code))
                {
                    return;
                }

                Names[code] = name;
                list.Add(new KeyInfo(code, name));
            }

            // Letters (QWERTY positions)
            Add(0x1E, "A"); Add(0x30, "B"); Add(0x2E, "C"); Add(0x20, "D"); Add(0x12, "E");
            Add(0x21, "F"); Add(0x22, "G"); Add(0x23, "H"); Add(0x17, "I"); Add(0x24, "J");
            Add(0x25, "K"); Add(0x26, "L"); Add(0x32, "M"); Add(0x31, "N"); Add(0x18, "O");
            Add(0x19, "P"); Add(0x10, "Q"); Add(0x13, "R"); Add(0x1F, "S"); Add(0x14, "T");
            Add(0x16, "U"); Add(0x2F, "V"); Add(0x11, "W"); Add(0x2D, "X"); Add(0x15, "Y");
            Add(0x2C, "Z");

            // Digits on the top row
            Add(0x02, "1"); Add(0x03, "2"); Add(0x04, "3"); Add(0x05, "4"); Add(0x06, "5");
            Add(0x07, "6"); Add(0x08, "7"); Add(0x09, "8"); Add(0x0A, "9"); Add(0x0B, "0");

            // Function keys
            Add(0x3B, "F1"); Add(0x3C, "F2"); Add(0x3D, "F3"); Add(0x3E, "F4");
            Add(0x3F, "F5"); Add(0x40, "F6"); Add(0x41, "F7"); Add(0x42, "F8");
            Add(0x43, "F9"); Add(0x44, "F10"); Add(0x57, "F11"); Add(0x58, "F12");

            // Modifiers
            Add(0x2A, "Chap Shift");
            Add(0x36, "O'ng Shift");
            Add(0x1D, "Chap Ctrl");
            Add(0xE01D, "O'ng Ctrl");
            Add(0x38, "Chap Alt");
            Add(0xE038, "O'ng Alt (AltGr)");
            Add(0xE05B, "Chap Windows");
            Add(0xE05C, "O'ng Windows");
            Add(0xE05D, "Menyu (kontekst menyu) tugmasi");

            // Main special keys
            Add(0x01, "Esc");
            Add(0x0F, "Tab");
            Add(0x3A, "Caps Lock");
            Add(0x0E, "Backspace");
            Add(0x1C, "Enter");
            Add(0x39, "Probel (Space)");
            Add(0xE037, "Print Screen");
            Add(0x46, "Scroll Lock");
            Add(0xE045, "Num Lock");

            // Editing / navigation block
            Add(0xE052, "Insert");
            Add(0xE053, "Delete");
            Add(0xE047, "Home");
            Add(0xE04F, "End");
            Add(0xE049, "Page Up");
            Add(0xE051, "Page Down");
            Add(0xE048, "Strelka: yuqoriga ↑");
            Add(0xE050, "Strelka: pastga ↓");
            Add(0xE04B, "Strelka: chapga ←");
            Add(0xE04D, "Strelka: o'ngga →");

            // Punctuation (US layout labels)
            Add(0x29, "` ~  (Yo harfi tugmasi)");
            Add(0x0C, "- _  (minus)");
            Add(0x0D, "= +  (teng)");
            Add(0x1A, "[ {  (ochiq kvadrat qavs)");
            Add(0x1B, "] }  (yopiq kvadrat qavs)");
            Add(0x2B, "\\ |  (teskari chiziq)");
            Add(0x27, "; :  (nuqtali vergul)");
            Add(0x28, "' \"  (apostrof)");
            Add(0x33, ", <  (vergul)");
            Add(0x34, ". >  (nuqta)");
            Add(0x35, "/ ?  (chiziq)");
            Add(0x56, "\\ |  (qo'shimcha tugma, Shift yonida)");

            // Numeric keypad
            Add(0x52, "Num 0"); Add(0x4F, "Num 1"); Add(0x50, "Num 2"); Add(0x51, "Num 3");
            Add(0x4B, "Num 4"); Add(0x4C, "Num 5"); Add(0x4D, "Num 6"); Add(0x47, "Num 7");
            Add(0x48, "Num 8"); Add(0x49, "Num 9");
            Add(0x53, "Num .  (Num Del)");
            Add(0x4E, "Num +");
            Add(0x4A, "Num -");
            Add(0x37, "Num *");
            Add(0xE035, "Num /");
            Add(0xE01C, "Num Enter");

            // Media and application keys
            Add(0xE020, "Media: ovozni o'chirish (Mute)");
            Add(0xE02E, "Media: ovozni pasaytirish");
            Add(0xE030, "Media: ovozni oshirish");
            Add(0xE022, "Media: Play / Pause");
            Add(0xE024, "Media: Stop");
            Add(0xE010, "Media: oldingi trek");
            Add(0xE019, "Media: keyingi trek");
            Add(0xE06D, "Media: pleyerni ochish");
            Add(0xE021, "Kalkulyator");
            Add(0xE06C, "Pochta (Mail)");
            Add(0xE06B, "Mening kompyuterim (Explorer)");

            // Browser keys
            Add(0xE06A, "Brauzer: orqaga");
            Add(0xE069, "Brauzer: oldinga");
            Add(0xE067, "Brauzer: yangilash");
            Add(0xE068, "Brauzer: to'xtatish");
            Add(0xE065, "Brauzer: qidiruv");
            Add(0xE066, "Brauzer: sevimlilar");
            Add(0xE032, "Brauzer: bosh sahifa");

            // Extra function keys that most keyboards lack (useful as targets for macros/hotkeys)
            Add(0x64, "F13"); Add(0x65, "F14"); Add(0x66, "F15"); Add(0x67, "F16");
            Add(0x68, "F17"); Add(0x69, "F18"); Add(0x6A, "F19"); Add(0x6B, "F20");
            Add(0x6C, "F21"); Add(0x6D, "F22"); Add(0x6E, "F23"); Add(0x76, "F24");

            // Power keys
            Add(0xE05F, "Uyqu rejimi (Sleep)");
            Add(0xE063, "Uyg'onish (Wake)");
            Add(0xE05E, "Kompyuterni o'chirish (Power)");

            All = list;
        }

        public static bool IsKnown(ushort code) => Names.ContainsKey(code);

        public static string GetName(ushort code)
        {
            if (code == Disabled)
            {
                return DisabledName;
            }

            return Names.TryGetValue(code, out var name)
                ? name
                : "Noma'lum tugma (kod " + FormatCode(code) + ")";
        }

        /// <summary>"3A" for normal keys, "E0 5B" for extended keys.</summary>
        public static string FormatCode(ushort code)
        {
            var high = (byte)(code >> 8);
            var low = (byte)(code & 0xFF);
            return high == 0 ? low.ToString("X2") : high.ToString("X2") + " " + low.ToString("X2");
        }
    }
}
