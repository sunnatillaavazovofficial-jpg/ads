using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish
{
    /// <summary>One key drawn on the on-screen keyboard. Position and size are in key units.</summary>
    internal sealed class KeyDef
    {
        public KeyDef(ushort code, string cap, float x, float y, float w = 1f, float h = 1f, string shortLabel = null, Keys vk = Keys.None, bool enabled = true)
        {
            Code = code;
            Cap = cap;
            X = x;
            Y = y;
            W = w;
            H = h;
            Short = shortLabel ?? cap;
            Vk = vk;
            Enabled = enabled;
        }

        /// <summary>Scan code (0xE0xx for extended keys).</summary>
        public ushort Code { get; }

        /// <summary>Text printed on the key.</summary>
        public string Cap { get; }

        /// <summary>Short name used when another key is remapped to this one ("→ Ctrl").</summary>
        public string Short { get; }

        public float X { get; }
        public float Y { get; }
        public float W { get; }
        public float H { get; }

        /// <summary>Virtual key, used only when the low-level keyboard hook is not available.</summary>
        public Keys Vk { get; }

        /// <summary>False for keys Windows cannot remap (Pause).</summary>
        public bool Enabled { get; }
    }

    /// <summary>Full-size (ANSI) keyboard plus a row of media keys.</summary>
    internal static class KeyboardLayout
    {
        public const float Width = 22.5f;
        public const float MainHeight = 6.5f;
        public const float ExtrasLabelY = 6.85f;
        public const float ExtrasY = 7.35f;
        public const float Height = 8.35f;

        /// <summary>Display-only code for Pause/Break (it cannot be remapped).</summary>
        public const ushort PauseCode = 0x0045;

        public static readonly IReadOnlyList<KeyDef> Keys = Build();

        private static readonly Dictionary<ushort, KeyDef> ByCode = Keys.GroupBy(k => k.Code).ToDictionary(g => g.Key, g => g.First());

        public static KeyDef Find(ushort code) => ByCode.TryGetValue(code, out var key) ? key : null;

        /// <summary>Fallback lookup by virtual key (left-hand modifier when Windows does not say which side).</summary>
        public static KeyDef FindByVirtualKey(Keys keyCode)
        {
            switch (keyCode)
            {
                case System.Windows.Forms.Keys.ShiftKey:
                    keyCode = System.Windows.Forms.Keys.LShiftKey;
                    break;
                case System.Windows.Forms.Keys.ControlKey:
                    keyCode = System.Windows.Forms.Keys.LControlKey;
                    break;
                case System.Windows.Forms.Keys.Menu:
                    keyCode = System.Windows.Forms.Keys.LMenu;
                    break;
            }

            return Keys.FirstOrDefault(k => k.Vk == keyCode);
        }

        private static List<KeyDef> Build()
        {
            var k = new List<KeyDef>();

            void Add(ushort code, string cap, float x, float y, float w = 1f, float h = 1f, string shortLabel = null, Keys vk = System.Windows.Forms.Keys.None, bool enabled = true)
                => k.Add(new KeyDef(code, cap, x, y, w, h, shortLabel, vk, enabled));

            // Function row
            Add(0x01, "Esc", 0, 0, vk: System.Windows.Forms.Keys.Escape);
            ushort[] fCodes = { 0x3B, 0x3C, 0x3D, 0x3E, 0x3F, 0x40, 0x41, 0x42, 0x43, 0x44, 0x57, 0x58 };
            float[] fX = { 2, 3, 4, 5, 6.5f, 7.5f, 8.5f, 9.5f, 11, 12, 13, 14 };
            for (var i = 0; i < 12; i++)
            {
                Add(fCodes[i], "F" + (i + 1), fX[i], 0, vk: System.Windows.Forms.Keys.F1 + i);
            }

            Add(0xE037, "PrtSc", 15.25f, 0, vk: System.Windows.Forms.Keys.PrintScreen);
            Add(0x46, "ScrLk", 16.25f, 0, vk: System.Windows.Forms.Keys.Scroll);
            Add(PauseCode, "Pause", 17.25f, 0, vk: System.Windows.Forms.Keys.Pause, enabled: false);

            // Number row
            float y = 1.5f;
            Add(0x29, "`", 0, y, vk: System.Windows.Forms.Keys.Oemtilde);
            string digits = "1234567890";
            for (var i = 0; i < 10; i++)
            {
                Add((ushort)(0x02 + i), digits[i].ToString(), 1 + i, y, vk: digits[i] == '0' ? System.Windows.Forms.Keys.D0 : System.Windows.Forms.Keys.D1 + i);
            }

            Add(0x0C, "-", 11, y, vk: System.Windows.Forms.Keys.OemMinus);
            Add(0x0D, "=", 12, y, vk: System.Windows.Forms.Keys.Oemplus);
            Add(0x0E, "Backspace", 13, y, 2, shortLabel: "Bksp", vk: System.Windows.Forms.Keys.Back);
            Add(0xE052, "Ins", 15.25f, y, vk: System.Windows.Forms.Keys.Insert);
            Add(0xE047, "Home", 16.25f, y, vk: System.Windows.Forms.Keys.Home);
            Add(0xE049, "PgUp", 17.25f, y, vk: System.Windows.Forms.Keys.PageUp);
            Add(0xE045, "Num", 18.5f, y, shortLabel: "NumLk", vk: System.Windows.Forms.Keys.NumLock);
            Add(0xE035, "/", 19.5f, y, shortLabel: "Num /", vk: System.Windows.Forms.Keys.Divide);
            Add(0x37, "*", 20.5f, y, shortLabel: "Num *", vk: System.Windows.Forms.Keys.Multiply);
            Add(0x4A, "-", 21.5f, y, shortLabel: "Num -", vk: System.Windows.Forms.Keys.Subtract);

            // Top letter row
            y = 2.5f;
            Add(0x0F, "Tab", 0, y, 1.5f, vk: System.Windows.Forms.Keys.Tab);
            AddLetters(k, "QWERTYUIOP", new ushort[] { 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19 }, 1.5f, y);
            Add(0x1A, "[", 11.5f, y, vk: System.Windows.Forms.Keys.OemOpenBrackets);
            Add(0x1B, "]", 12.5f, y, vk: System.Windows.Forms.Keys.OemCloseBrackets);
            Add(0x2B, "\\", 13.5f, y, 1.5f, vk: System.Windows.Forms.Keys.OemPipe);
            Add(0xE053, "Del", 15.25f, y, vk: System.Windows.Forms.Keys.Delete);
            Add(0xE04F, "End", 16.25f, y, vk: System.Windows.Forms.Keys.End);
            Add(0xE051, "PgDn", 17.25f, y, vk: System.Windows.Forms.Keys.PageDown);
            Add(0x47, "7", 18.5f, y, shortLabel: "Num 7", vk: System.Windows.Forms.Keys.NumPad7);
            Add(0x48, "8", 19.5f, y, shortLabel: "Num 8", vk: System.Windows.Forms.Keys.NumPad8);
            Add(0x49, "9", 20.5f, y, shortLabel: "Num 9", vk: System.Windows.Forms.Keys.NumPad9);
            Add(0x4E, "+", 21.5f, y, 1, 2, shortLabel: "Num +", vk: System.Windows.Forms.Keys.Add);

            // Home row
            y = 3.5f;
            Add(0x3A, "Caps Lock", 0, y, 1.75f, shortLabel: "Caps", vk: System.Windows.Forms.Keys.CapsLock);
            AddLetters(k, "ASDFGHJKL", new ushort[] { 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26 }, 1.75f, y);
            Add(0x27, ";", 10.75f, y, vk: System.Windows.Forms.Keys.OemSemicolon);
            Add(0x28, "'", 11.75f, y, vk: System.Windows.Forms.Keys.OemQuotes);
            Add(0x1C, "Enter", 12.75f, y, 2.25f, vk: System.Windows.Forms.Keys.Return);
            Add(0x4B, "4", 18.5f, y, shortLabel: "Num 4", vk: System.Windows.Forms.Keys.NumPad4);
            Add(0x4C, "5", 19.5f, y, shortLabel: "Num 5", vk: System.Windows.Forms.Keys.NumPad5);
            Add(0x4D, "6", 20.5f, y, shortLabel: "Num 6", vk: System.Windows.Forms.Keys.NumPad6);

            // Bottom letter row
            y = 4.5f;
            Add(0x2A, "Shift", 0, y, 2.25f, vk: System.Windows.Forms.Keys.LShiftKey);
            AddLetters(k, "ZXCVBNM", new ushort[] { 0x2C, 0x2D, 0x2E, 0x2F, 0x30, 0x31, 0x32 }, 2.25f, y);
            Add(0x33, ",", 9.25f, y, vk: System.Windows.Forms.Keys.Oemcomma);
            Add(0x34, ".", 10.25f, y, vk: System.Windows.Forms.Keys.OemPeriod);
            Add(0x35, "/", 11.25f, y, vk: System.Windows.Forms.Keys.OemQuestion);
            Add(0x36, "Shift", 12.25f, y, 2.75f, vk: System.Windows.Forms.Keys.RShiftKey);
            Add(0xE048, "↑", 16.25f, y, vk: System.Windows.Forms.Keys.Up);
            Add(0x4F, "1", 18.5f, y, shortLabel: "Num 1", vk: System.Windows.Forms.Keys.NumPad1);
            Add(0x50, "2", 19.5f, y, shortLabel: "Num 2", vk: System.Windows.Forms.Keys.NumPad2);
            Add(0x51, "3", 20.5f, y, shortLabel: "Num 3", vk: System.Windows.Forms.Keys.NumPad3);
            Add(0xE01C, "Enter", 21.5f, y, 1, 2, shortLabel: "N.Enter");

            // Space row
            y = 5.5f;
            Add(0x1D, "Ctrl", 0, y, 1.25f, vk: System.Windows.Forms.Keys.LControlKey);
            Add(0xE05B, "Win", 1.25f, y, 1.25f, vk: System.Windows.Forms.Keys.LWin);
            Add(0x38, "Alt", 2.5f, y, 1.25f, vk: System.Windows.Forms.Keys.LMenu);
            Add(0x39, "Probel", 3.75f, y, 6.25f, vk: System.Windows.Forms.Keys.Space);
            Add(0xE038, "Alt", 10f, y, 1.25f, vk: System.Windows.Forms.Keys.RMenu);
            Add(0xE05C, "Win", 11.25f, y, 1.25f, vk: System.Windows.Forms.Keys.RWin);
            Add(0xE05D, "Menu", 12.5f, y, 1.25f, vk: System.Windows.Forms.Keys.Apps);
            Add(0xE01D, "Ctrl", 13.75f, y, 1.25f, vk: System.Windows.Forms.Keys.RControlKey);
            Add(0xE04B, "←", 15.25f, y, vk: System.Windows.Forms.Keys.Left);
            Add(0xE050, "↓", 16.25f, y, vk: System.Windows.Forms.Keys.Down);
            Add(0xE04D, "→", 17.25f, y, vk: System.Windows.Forms.Keys.Right);
            Add(0x52, "0", 18.5f, y, 2, shortLabel: "Num 0", vk: System.Windows.Forms.Keys.NumPad0);
            Add(0x53, ".", 20.5f, y, shortLabel: "Num .", vk: System.Windows.Forms.Keys.Decimal);

            // Media and app keys (many keyboards have them; useful as new jobs for other keys)
            var extras = new (ushort Code, string Cap, Keys Vk)[]
            {
                (0xE020, "Ovozsiz", System.Windows.Forms.Keys.VolumeMute),
                (0xE02E, "Ovoz −", System.Windows.Forms.Keys.VolumeDown),
                (0xE030, "Ovoz +", System.Windows.Forms.Keys.VolumeUp),
                (0xE022, "Play/Pause", System.Windows.Forms.Keys.MediaPlayPause),
                (0xE010, "Oldingi", System.Windows.Forms.Keys.MediaPreviousTrack),
                (0xE019, "Keyingi", System.Windows.Forms.Keys.MediaNextTrack),
                (0xE024, "Stop", System.Windows.Forms.Keys.MediaStop),
                (0xE021, "Kalkulyator", System.Windows.Forms.Keys.LaunchApplication2),
                (0xE06C, "Pochta", System.Windows.Forms.Keys.LaunchMail),
                (0xE032, "Brauzer", System.Windows.Forms.Keys.BrowserHome),
                (0xE06B, "Kompyuter", System.Windows.Forms.Keys.LaunchApplication1),
            };
            for (var i = 0; i < extras.Length; i++)
            {
                Add(extras[i].Code, extras[i].Cap, i * 2.05f, ExtrasY, 2f, vk: extras[i].Vk);
            }

            return k;
        }

        private static void AddLetters(List<KeyDef> list, string letters, ushort[] codes, float x, float y)
        {
            for (var i = 0; i < letters.Length; i++)
            {
                list.Add(new KeyDef(codes[i], letters[i].ToString(), x + i, y, vk: System.Windows.Forms.Keys.A + (letters[i] - 'A')));
            }
        }
    }
}
